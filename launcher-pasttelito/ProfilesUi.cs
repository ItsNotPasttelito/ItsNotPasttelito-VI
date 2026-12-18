// ItsNotPasttelito VI - profiles, the window's side: the profile chip in the title bar, the "who is playing"
// picker, the Profiles page of the settings, the name dialog and the avatars (photo, or the profile's colour
// with its initials). What a profile is and where its files go: Profiles.cs.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using Ellipse = System.Windows.Shapes.Ellipse;

namespace Pasttelito
{
    public sealed partial class Ui
    {
        Border profileChip;
        Grid profilePicker;
        StackPanel profilePickerList;
        TextBox dialogInput;

        // ---- set up once, beside the window's other parts ----

        void InitProfilesUi()
        {
            // The chip: left of the update badge and the window buttons.
            var settingsButton = w.FindName("BtnSettings") as FrameworkElement;
            var right = settingsButton == null ? null : settingsButton.Parent as Panel;
            if (right != null)
            {
                profileChip = new Border { CornerRadius = new CornerRadius(15), Padding = new Thickness(4, 3, 12, 3), Margin = new Thickness(0, 9, 10, 9),
                                           Background = new SolidColorBrush(Color.FromArgb(0x30, 0xFF, 0xFF, 0xFF)), Cursor = Cursors.Hand, VerticalAlignment = VerticalAlignment.Center,
                                           ToolTip = L.T("Cambiar de perfil", "Switch profile") };
                // The press handled here: the chip sits in the title bar, whose press drags the window (DragMove keeps
                // the mouse), so the release never came to the chip and a real click did nothing. Opened on the
                // release (opened on the press, that same release fell on the picker's background and closed it).
                profileChip.MouseLeftButtonDown += (o, e) => e.Handled = true;
                profileChip.MouseLeftButtonUp += (o, e) => { e.Handled = true; ShowProfilePicker(); };
                profileChip.MouseEnter += (o, e) => profileChip.Background = new SolidColorBrush(Color.FromArgb(0x50, 0xFF, 0xFF, 0xFF));
                profileChip.MouseLeave += (o, e) => profileChip.Background = new SolidColorBrush(Color.FromArgb(0x30, 0xFF, 0xFF, 0xFF));
                right.Children.Insert(0, profileChip);
            }
            // The picker: an overlay under the dialogs (so a question asked from it shows on top).
            var root = overlayDialog.Parent as Panel;
            if (root != null)
            {
                profilePicker = new Grid { Visibility = Visibility.Collapsed, Background = new SolidColorBrush(Color.FromArgb(0xE6, 0x0B, 0x07, 0x14)) };
                profilePicker.MouseLeftButtonUp += (o, e) => { if (e.OriginalSource == profilePicker) HideProfilePicker(); };
                var card = new Border { CornerRadius = new CornerRadius(20), Padding = new Thickness(34, 28, 34, 26), HorizontalAlignment = HorizontalAlignment.Center,
                                        VerticalAlignment = VerticalAlignment.Center, Background = new SolidColorBrush(Color.FromRgb(0x1F, 0x15, 0x38)),
                                        BorderBrush = (Brush)w.FindResource("Line"), BorderThickness = new Thickness(1),
                                        Effect = new DropShadowEffect { BlurRadius = 40, ShadowDepth = 0, Opacity = 0.6, Color = Colors.Black } };
                profilePickerList = new StackPanel();
                card.Child = profilePickerList;
                profilePicker.Children.Add(card);
                root.Children.Insert(root.Children.IndexOf(overlayDialog), profilePicker);
            }
            // The name box in the dialog, under its text; hidden unless a name is asked for.
            var check = dialogCheck.Parent as Panel;
            if (check != null)
            {
                dialogInput = new TextBox { Visibility = Visibility.Collapsed, Margin = new Thickness(0, 16, 0, 0), FontSize = 15, Padding = new Thickness(10, 8, 10, 8),
                                            MaxLength = 40, Foreground = Brushes.White, CaretBrush = Brushes.White,
                                            Background = new SolidColorBrush(Color.FromRgb(0x15, 0x0E, 0x26)), BorderBrush = (Brush)w.FindResource("Line") };
                dialogInput.KeyDown += (o, e) => { if (e.Key == Key.Enter) { e.Handled = true; dialogYes.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent)); } };
                check.Children.Insert(check.Children.IndexOf(dialogCheck), dialogInput);
            }
            w.PreviewKeyDown += (o, e) =>
            {
                if (e.Key == Key.Escape && profilePicker != null && profilePicker.Visibility == Visibility.Visible && overlayDialog.Visibility != Visibility.Visible)
                { HideProfilePicker(); e.Handled = true; }
            };
            ShowProfileChip();
        }

        PlayerProfile CurrentProfile()
        {
            try { return Profiles.Active == 0 ? null : Profiles.Read(Profiles.Active); }
            catch (Exception) { return null; }
        }

        List<PlayerProfile> ProfileList()
        {
            try { return Profiles.All(); }
            catch (Exception) { return new List<PlayerProfile>(); }
        }

        void ShowProfileChip()
        {
            if (profileChip == null) return;
            PlayerProfile p = CurrentProfile();
            profileChip.Visibility = p == null ? Visibility.Collapsed : Visibility.Visible;
            if (p == null) return;
            var row = new StackPanel { Orientation = Orientation.Horizontal };
            row.Children.Add(Avatar(p, 24));
            row.Children.Add(new TextBlock { Text = p.Name, FontSize = 13, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center,
                                             Margin = new Thickness(8, 0, 0, 0), MaxWidth = 160, TextTrimming = TextTrimming.CharacterEllipsis });
            profileChip.Child = row;
        }

        // ---- avatars ----

        /// The profile's photo in a circle, or its colour with its initials.
        FrameworkElement Avatar(PlayerProfile p, double size)
        {
            return Avatar(p.Name, p.Color, AvatarImage(p), size);
        }

        FrameworkElement Avatar(string name, string color, ImageSource photo, double size)
        {
            var g = new Grid { Width = size, Height = size, VerticalAlignment = VerticalAlignment.Center };
            if (photo != null)
                g.Children.Add(new Ellipse { Fill = new ImageBrush(photo) { Stretch = Stretch.UniformToFill } });
            else
            {
                Color c;
                try { c = (Color)ColorConverter.ConvertFromString(color); } catch (Exception) { c = Color.FromRgb(0x70, 0x56, 0x9C); }
                g.Children.Add(new Ellipse { Fill = new LinearGradientBrush(Lighter(c), c, 45) });
                g.Children.Add(new TextBlock { Text = Initials(name), Foreground = Brushes.White, FontWeight = FontWeights.Bold, FontSize = Math.Max(9, size * 0.4),
                                               HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center });
            }
            g.Children.Add(new Ellipse { Stroke = new SolidColorBrush(Color.FromArgb(0x40, 0xFF, 0xFF, 0xFF)), StrokeThickness = size >= 48 ? 2 : 1 });
            return g;
        }

        static Color Lighter(Color c)
        {
            return Color.FromRgb((byte)Math.Min(255, c.R + 50), (byte)Math.Min(255, c.G + 50), (byte)Math.Min(255, c.B + 50));
        }

        /// The photo, read whole into memory (the file stays free to be replaced or deleted).
        static ImageSource AvatarImage(PlayerProfile p)
        {
            if (string.IsNullOrEmpty(p.Avatar)) return null;
            try
            {
                string file = Path.Combine(p.Dir, "avatar.png");
                if (!File.Exists(file)) return null;
                var img = new BitmapImage();
                img.BeginInit();
                img.CacheOption = BitmapCacheOption.OnLoad;
                img.CreateOptions = BitmapCreateOptions.IgnoreImageCache;
                img.DecodePixelWidth = 256;
                img.UriSource = new Uri(file);
                img.EndInit();
                img.Freeze();
                return img;
            }
            catch (Exception) { return null; }
        }

        /// One or two letters (whole characters, emojis too): the first of the first two words.
        static string Initials(string name)
        {
            var words = (name ?? "").Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
            string a = words.Length > 0 ? FirstElement(words[0]) : "";
            string b = words.Length > 1 ? FirstElement(words[1]) : "";
            string r = (a + b).ToUpper(CultureInfo.CurrentCulture);
            return r.Length == 0 ? "?" : r;
        }

        static string FirstElement(string word)
        {
            var e = StringInfo.GetTextElementEnumerator(word);
            return e.MoveNext() ? (string)e.Current : "";
        }

        string ProfileTime(PlayerProfile p)
        {
            string raw = p.Id == Profiles.Active ? s.Get("PlayedSeconds", "0") : Profiles.ValueOf(s, p.Id, "PlayedSeconds", "0");
            long secs = (long)ParseSeconds(raw);
            if (secs < 60) return L.T("Aún sin jugar", "Not played yet");
            long h = secs / 3600, m = secs % 3600 / 60;
            return (h > 0 ? h + " h " : "") + m + " min" + L.T(" jugados", " played");
        }

        bool CanSwitchProfile()
        {
            if (running || compiling || Game.AnyGameRunning())
            {
                Message(L.T("Cierra el juego primero", "Close the game first"), L.T("Los perfiles se cambian, se crean y se eliminan con el juego cerrado.", "Profiles are switched, made and deleted with the game closed."));
                return false;
            }
            if (!VersionIdle()) return false;
            return true;
        }

        // ---- the picker ----

        void ShowProfilePicker()
        {
            if (profilePicker == null) return;
            BuildProfilePicker();
            profilePicker.Visibility = Visibility.Visible;
        }

        void HideProfilePicker()
        {
            if (profilePicker != null) profilePicker.Visibility = Visibility.Collapsed;
        }

        void BuildProfilePicker()
        {
            profilePickerList.Children.Clear();
            profilePickerList.Children.Add(new TextBlock { Text = L.T("¿Quién juega?", "Who's playing?"), FontSize = 26, FontWeight = FontWeights.Bold, HorizontalAlignment = HorizontalAlignment.Center });
            profilePickerList.Children.Add(new TextBlock { Text = L.T("Cada perfil tiene sus partidas, sus copias y sus mod menus.", "Each profile has its own saves, backups and mod menus."),
                                                          Foreground = (Brush)w.FindResource("Sub"), FontSize = 13, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 6, 0, 22) });
            var tiles = new WrapPanel { HorizontalAlignment = HorizontalAlignment.Center, MaxWidth = 760 };
            List<PlayerProfile> all = ProfileList();
            foreach (PlayerProfile p in all) tiles.Children.Add(ProfileTile(p));
            if (all.Count < 5 && Profiles.Active != 0) tiles.Children.Add(AddTile());
            profilePickerList.Children.Add(tiles);
            var foot = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 18, 0, 0) };
            foot.Children.Add(SmallButton(L.T("Gestionar perfiles", "Manage profiles"), () => { HideProfilePicker(); OpenSettings("profiles"); }));
            foot.Children.Add(SmallButton(L.T("Cerrar", "Close"), HideProfilePicker));
            profilePickerList.Children.Add(foot);
        }

        FrameworkElement ProfileTile(PlayerProfile p)
        {
            bool current = p.Id == Profiles.Active;
            var stack = new StackPanel { Width = 128 };
            var av = Avatar(p, 84);
            av.Margin = new Thickness(0, 4, 0, 10);
            av.HorizontalAlignment = HorizontalAlignment.Center;
            stack.Children.Add(av);
            stack.Children.Add(new TextBlock { Text = p.Name, FontSize = 14.5, FontWeight = FontWeights.SemiBold, HorizontalAlignment = HorizontalAlignment.Center,
                                               TextTrimming = TextTrimming.CharacterEllipsis, MaxWidth = 120, ToolTip = p.Name });
            stack.Children.Add(new TextBlock { Text = current ? L.T("En uso", "In use") : ProfileTime(p), FontSize = 11.5, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 3, 0, 0),
                                               Foreground = current ? new SolidColorBrush(Color.FromRgb(0x5E, 0xD6, 0x8A)) : (Brush)w.FindResource("Muted") });
            var tile = new Border { Child = stack, CornerRadius = new CornerRadius(16), Padding = new Thickness(10, 14, 10, 14), Margin = new Thickness(6),
                                    Cursor = Cursors.Hand, BorderThickness = new Thickness(current ? 2 : 1),
                                    BorderBrush = current ? (Brush)w.FindResource("Accent") : (Brush)w.FindResource("Line"),
                                    Background = new SolidColorBrush(Color.FromArgb(current ? (byte)0x30 : (byte)0x18, 0xFF, 0xFF, 0xFF)) };
            tile.MouseEnter += (o, e) => tile.Background = new SolidColorBrush(Color.FromArgb(0x40, 0xFF, 0xFF, 0xFF));
            tile.MouseLeave += (o, e) => tile.Background = new SolidColorBrush(Color.FromArgb(current ? (byte)0x30 : (byte)0x18, 0xFF, 0xFF, 0xFF));
            tile.MouseLeftButtonUp += (o, e) => { if (current) HideProfilePicker(); else UseProfile(p.Id, true); };
            return tile;
        }

        FrameworkElement AddTile()
        {
            var stack = new StackPanel { Width = 128 };
            var plus = new Grid { Width = 84, Height = 84, Margin = new Thickness(0, 4, 0, 10), HorizontalAlignment = HorizontalAlignment.Center };
            plus.Children.Add(new Ellipse { Stroke = (Brush)w.FindResource("Line"), StrokeThickness = 2, StrokeDashArray = new DoubleCollection { 3, 3 } });
            plus.Children.Add(new TextBlock { Text = "+", FontSize = 36, Foreground = (Brush)w.FindResource("Sub"), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, -4, 0, 0) });
            stack.Children.Add(plus);
            stack.Children.Add(new TextBlock { Text = L.T("Añadir perfil", "Add profile"), FontSize = 14, HorizontalAlignment = HorizontalAlignment.Center, Foreground = (Brush)w.FindResource("Sub") });
            var tile = new Border { Child = stack, CornerRadius = new CornerRadius(16), Padding = new Thickness(10, 14, 10, 14), Margin = new Thickness(6), Cursor = Cursors.Hand,
                                    Background = Brushes.Transparent };
            tile.MouseEnter += (o, e) => tile.Background = new SolidColorBrush(Color.FromArgb(0x20, 0xFF, 0xFF, 0xFF));
            tile.MouseLeave += (o, e) => tile.Background = Brushes.Transparent;
            tile.MouseLeftButtonUp += (o, e) => AddProfile();
            return tile;
        }

        // ---- actions ----

        void UseProfile(int id, bool fromPicker)
        {
            if (!CanSwitchProfile()) return;
            try { Profiles.Use(s, id); }
            catch (Exception e) { Message(L.T("No se pudo cambiar de perfil", "The profile could not be changed"), e.Message); return; }
            HideProfilePicker();
            AfterProfileChange();
        }

        /// Everything that shows the profile's things again: chip, front page, settings if open.
        void AfterProfileChange()
        {
            ShowProfileChip();
            try { Refresh(); } catch (Exception) { }
            ShowSummary();
            if (overlaySettings.Visibility == Visibility.Visible) BuildSettingsLater();
            if (profilePicker != null && profilePicker.Visibility == Visibility.Visible) BuildProfilePicker();
        }

        void AddProfile()
        {
            if (ProfileList().Count >= 5) { Message(L.T("Ya tienes 5 perfiles", "You already have 5 profiles"), L.T("Elimina uno para crear otro.", "Delete one to make another.")); return; }
            HideProfilePicker();
            ShowProfileEditor(null, false);
        }

        void RenameProfile(PlayerProfile p)
        {
            if (!CanSwitchProfile()) return;
            AskText(L.T("Cambiar nombre", "Rename"), L.T("Hasta 24 caracteres.", "Up to 24 characters."), p.Name, L.T("Guardar", "Save"), name =>
            {
                try { Profiles.Rename(p.Id, name); }
                catch (Exception e) { Message(L.T("No se pudo cambiar el nombre", "The name could not be changed"), e.Message); return; }
                ShowProfileChip();
                BuildSettingsLater();
            });
        }

        void DeleteProfile(PlayerProfile p)
        {
            if (ProfileList().Count <= 1) { Message(L.T("No se puede eliminar", "It cannot be deleted"), L.T("Siempre tiene que quedar al menos un perfil.", "There must always be at least one profile.")); return; }
            // Always (not only the one in use): nothing about profiles changes with the game open or a version installing.
            if (!CanSwitchProfile()) return;
            bool hasSaves = Profiles.HasSaves(p.Id);
            bool keep = hasSaves;   // the safe choice, chosen from the start
            bool settled = false;   // the answer taken (the handlers below are gone from then on)
            RoutedEventHandler toggle = null;
            DependencyPropertyChangedEventHandler gone = null;
            Action detach = () =>
            {
                dialogCheck.Checked -= toggle; dialogCheck.Unchecked -= toggle;
                overlayDialog.IsVisibleChanged -= gone;
            };
            Ask(string.Format(L.T("Vas a eliminar el perfil «{0}»", "You are about to delete the profile \"{0}\""), p.Name),
                hasSaves
                    ? L.T("Sus partidas guardadas se perderán si no las guardas antes. También se eliminan sus copias de seguridad, su foto y sus ajustes del mod menu (van a la Papelera de reciclaje).\n\n¿Qué hacemos con sus partidas?",
                          "Its saves will be lost unless you keep them first. Its backups, photo and mod menu settings are deleted too (they go to the Recycle Bin).\n\nWhat about its saves?")
                    : L.T("Este perfil no tiene partidas guardadas. Se eliminan su foto, sus copias y sus ajustes del mod menu (van a la Papelera de reciclaje).",
                          "This profile has no saves. Its photo, backups and mod menu settings are deleted (they go to the Recycle Bin)."),
                L.T("Eliminar perfil", "Delete profile"), L.T("Cancelar", "Cancel"), () =>
                {
                    bool keepIt = keep, sure = dialogCheck.IsChecked == true;
                    settled = true; detach();
                    if (hasSaves && !keepIt && !sure) return;   // (Enter cannot skip the box)
                    if (!CanSwitchProfile()) return;
                    if (!hasSaves && Profiles.HasSaves(p.Id)) { DeleteProfile(p); return; }   // (an import cut short, its saves back just now: asked again, with them)
                    string zip;
                    try
                    {
                        if (keepIt) zip = Profiles.DeleteKeepingSaves(s, p.Id);
                        else { Profiles.Delete(s, p.Id); zip = ""; }
                    }
                    catch (Exception e)
                    {
                        Message(L.T("No se pudo eliminar el perfil", "The profile could not be deleted"),
                                e.Message + (keepIt ? L.T("\n\nEl perfil y sus partidas siguen como estaban.", "\n\nThe profile and its saves are as they were.") : ""));
                        AfterProfileChange();
                        return;
                    }
                    AfterProfileChange();
                    if (zip.Length > 0)
                        Ask(L.T("Perfil eliminado", "Profile deleted"),
                            string.Format(L.T("Las partidas de «{0}» están guardadas en:\n{1}\n\nPara jugarlas en otro perfil: Ajustes > Carpetas y ayuda > Importar partida.",
                                              "The saves of \"{0}\" are kept in:\n{1}\n\nTo play them in another profile: Settings > Folders and help > Import save."), p.Name, zip),
                            L.T("Mostrar el archivo", "Show the file"), L.T("Cerrar", "Close"), () =>
                            {
                                try { Process.Start(new ProcessStartInfo(Environment.ExpandEnvironmentVariables(@"%SystemRoot%\explorer.exe"), "/select,\"" + zip + "\"") { UseShellExecute = false }); }
                                catch (Exception) { }
                            }, null);
                }, () => { settled = true; detach(); });
            dialogEscNothing = true;   // Esc: nothing deleted
            // The handlers go when the dialog closes (any way), so later questions are not tied to this one.
            gone = (o, e) =>
            {
                if (overlayDialog.Visibility == Visibility.Visible || settled) return;
                detach();
            };
            overlayDialog.IsVisibleChanged += gone;
            dialogNo.Focus();
            if (!hasSaves) return;

            // The two choices, as cards: keep its saves (a zip) or delete them too (only with the box ticked).
            StackPanel extra = DialogExtra();
            Border keepCard = ChoiceCard(L.T("Guardar sus partidas antes (recomendado)", "Keep its saves first (recommended)"),
                                         L.T("Se guardan en un archivo .zip en la carpeta «partidas-de-perfiles-eliminados» del launcher. Puedes importarlas después en cualquier perfil.",
                                             "They are kept in a .zip in the launcher's \"partidas-de-perfiles-eliminados\" folder. You can import them later into any profile."), false);
            Border dropCard = ChoiceCard(L.T("Borrar también sus partidas", "Delete its saves too"),
                                         L.T("Sus partidas y sus copias van a la Papelera de reciclaje. Si la vacías, no se pueden recuperar.",
                                             "Its saves and backups go to the Recycle Bin. Once it is emptied they cannot be recovered."), true);
            dropCard.Margin = new Thickness(0, 8, 0, 0);
            extra.Children.Add(keepCard);
            extra.Children.Add(dropCard);
            dialogCheck.Content = L.T("Entiendo que sus partidas se borran", "I understand its saves are deleted");
            Action show = () =>
            {
                MarkChoice(keepCard, keep);
                MarkChoice(dropCard, !keep);
                dialogCheck.Visibility = keep ? Visibility.Collapsed : Visibility.Visible;
                if (keep) dialogCheck.IsChecked = false;
                dialogYes.Content = keep ? L.T("Guardar partidas y eliminar", "Keep saves and delete") : L.T("Eliminar perfil y partidas", "Delete profile and saves");
                dialogYes.IsEnabled = keep || dialogCheck.IsChecked == true;
            };
            keepCard.MouseLeftButtonUp += (o, e) => { keep = true; show(); };
            dropCard.MouseLeftButtonUp += (o, e) => { keep = false; show(); };
            toggle = (o, e) => { if (!settled) dialogYes.IsEnabled = keep || dialogCheck.IsChecked == true; };
            dialogCheck.Checked += toggle;
            dialogCheck.Unchecked += toggle;
            show();
            // (the picture of the second choice for the tests: --snapshot ... profile-delete-all)
            snapshotPickDelete = () => { keep = false; show(); };
        }

        Action snapshotPickDelete;

        /// A choice of the delete dialog: a radio dot, a title and what it means; `danger` in red.
        Border ChoiceCard(string title, string text, bool danger)
        {
            var g = new Grid();
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            var dot = new Grid { Width = 18, Height = 18, Margin = new Thickness(0, 1, 12, 0), VerticalAlignment = VerticalAlignment.Top };
            dot.Children.Add(new Ellipse { StrokeThickness = 2, Stroke = (Brush)w.FindResource("Sub") });
            dot.Children.Add(new Ellipse { Width = 8, Height = 8, Fill = Brushes.White, Visibility = Visibility.Collapsed });
            g.Children.Add(dot);
            var words = new StackPanel();
            words.Children.Add(new TextBlock { Text = title, FontSize = 14.5, FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap,
                                               Foreground = danger ? new SolidColorBrush(Color.FromRgb(0xFF, 0x8A, 0x80)) : Brushes.White });
            words.Children.Add(new TextBlock { Text = text, FontSize = 12.5, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 3, 0, 0), Foreground = (Brush)w.FindResource("Sub") });
            Grid.SetColumn(words, 1);
            g.Children.Add(words);
            var card = new Border { Child = g, CornerRadius = new CornerRadius(12), Padding = new Thickness(14, 12, 14, 12), Cursor = Cursors.Hand, Tag = danger };
            return card;
        }

        void MarkChoice(Border card, bool on)
        {
            bool danger = card.Tag is bool && (bool)card.Tag;
            Color edge = danger ? Color.FromRgb(0xFF, 0x8A, 0x80) : Color.FromRgb(0x5E, 0xD6, 0x8A);
            card.BorderThickness = new Thickness(on ? 2 : 1);
            card.BorderBrush = on ? new SolidColorBrush(edge) : (Brush)w.FindResource("Line");
            card.Background = new SolidColorBrush(on ? Color.FromArgb(0x26, edge.R, edge.G, edge.B) : Color.FromArgb(0x10, 0xFF, 0xFF, 0xFF));
            var dot = (Grid)((Grid)card.Child).Children[0];
            ((Ellipse)dot.Children[0]).Stroke = on ? new SolidColorBrush(edge) : (Brush)w.FindResource("Sub");
            dot.Children[1].Visibility = on ? Visibility.Visible : Visibility.Collapsed;
            ((Ellipse)dot.Children[1]).Fill = new SolidColorBrush(edge);
        }

        /// The dialog with a text box; `done` gets the text when the main button is pressed.
        void AskText(string title, string text, string value, string ok, Action<string> done)
        {
            // (the text is read when the button is pressed: the box keeps it after the dialog hides)
            Ask(title, text, ok, L.T("Cancelar", "Cancel"), () => done(dialogInput == null ? "" : dialogInput.Text), null);
            if (dialogInput == null) return;
            dialogInput.Text = value ?? "";
            dialogInput.Visibility = Visibility.Visible;
            dialogInput.SelectAll();
            dialogInput.Focus();
            DependencyPropertyChangedEventHandler gone = null;
            gone = (o, e) =>
            {
                if (overlayDialog.Visibility == Visibility.Visible) return;
                dialogInput.Visibility = Visibility.Collapsed;
                overlayDialog.IsVisibleChanged -= gone;
            };
            overlayDialog.IsVisibleChanged += gone;
        }

        // ---- the Profiles page of the settings ----

        void ProfilesTab()
        {
            Header(L.T("Perfiles", "Profiles"));
            Note(L.T("Hasta 5 perfiles en este PC. Cada uno tiene sus propias partidas y copias de seguridad, su tiempo jugado y sus mod menus activados o no (por ejemplo, uno para la historia normal y otro con mods). Los ajustes de imagen, las versiones y los shaders son comunes a todos.",
                     "Up to 5 profiles on this PC. Each has its own saves and backups, play time and its mod menus on or off (for example, one for the plain story and one with mods). Picture settings, versions and shaders are shared by all."), null);
            if (Profiles.Active == 0)
            {
                Note(L.T("Los perfiles no están disponibles ahora: ", "Profiles are not available right now: ") + Profiles.Notice, null).Foreground = new SolidColorBrush(Color.FromRgb(0xF2, 0xA6, 0x3B));
                return;
            }
            List<PlayerProfile> all = ProfileList();
            foreach (PlayerProfile p in all)
            {
                PlayerProfile profile = p;
                bool current = p.Id == Profiles.Active;
                var g = new Grid();
                g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                var av = Avatar(p, 54);
                av.Margin = new Thickness(0, 0, 16, 0);
                g.Children.Add(av);
                var info = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
                var top = new WrapPanel();
                top.Children.Add(new TextBlock { Text = p.Name, FontSize = 16, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 0, 10, 0), VerticalAlignment = VerticalAlignment.Center });
                if (current) top.Children.Add(Badge(L.T("En uso", "In use"), Color.FromRgb(0x5E, 0xD6, 0x8A)));
                string mods = ProfileMods(p);
                if (mods.Length > 0) { var b = Badge(mods, Color.FromRgb(0xF2, 0xA6, 0x3B)); b.Margin = new Thickness(6, 0, 0, 0); top.Children.Add(b); }
                info.Children.Add(top);
                var sub = new TextBlock { Text = ProfileTime(p), Margin = new Thickness(0, 3, 0, 0) };
                sub.Style = (Style)w.FindResource("Note");
                info.Children.Add(sub);
                var buttons = new WrapPanel { Margin = new Thickness(0, 8, 0, 0) };
                if (!current) buttons.Children.Add(Act(L.T("Usar este perfil", "Use this profile"), () => UseProfile(profile.Id, false), true));
                buttons.Children.Add(Act(L.T("Cambiar nombre", "Rename"), () => RenameProfile(profile), true));
                buttons.Children.Add(Act(string.IsNullOrEmpty(p.Avatar) ? L.T("Poner foto", "Add photo") : L.T("Cambiar foto", "Change photo"), () => ShowProfileEditor(profile, false), true));
                if (all.Count > 1) buttons.Children.Add(Act(L.T("Eliminar", "Delete"), () => DeleteProfile(profile), true));
                foreach (Button b in buttons.Children.OfType<Button>()) b.Margin = new Thickness(0, 0, 8, 0);
                info.Children.Add(buttons);
                Grid.SetColumn(info, 1);
                g.Children.Add(info);
                var story = new Border { Margin = new Thickness(14, 0, 8, 0), VerticalAlignment = VerticalAlignment.Center };
                Grid.SetColumn(story, 2);
                g.Children.Add(story);
                ProfileStory(p, story, sub);
                settingsBody.Children.Add(new Border
                {
                    Child = g, CornerRadius = new CornerRadius(12), Padding = new Thickness(16, 14, 16, 14), Margin = new Thickness(0, 4, 0, 10),
                    Background = new SolidColorBrush(Color.FromArgb(current ? (byte)0x2C : (byte)0x1C, 0xFF, 0xFF, 0xFF)), BorderThickness = new Thickness(current ? 2 : 1),
                    BorderBrush = current ? (Brush)w.FindResource("Accent") : (Brush)w.FindResource("Line")
                });
            }
            var add = new WrapPanel { Margin = new Thickness(0, 4, 0, 0) };
            Button addButton = SmallButton(all.Count < 5 ? L.T("+ Añadir perfil", "+ Add profile") : L.T("Máximo 5 perfiles", "5 profiles at most"), AddProfile);
            addButton.Style = (Style)w.FindResource("Primary");
            addButton.FontSize = 14; addButton.Padding = new Thickness(20, 9, 20, 9);
            addButton.IsEnabled = all.Count < 5;
            add.Children.Add(addButton);
            settingsBody.Children.Add(add);
            Note(L.T("El perfil se cambia con el juego cerrado, desde aquí o desde tu nombre arriba a la derecha. Para pasar una partida de un perfil a otro: Exportar partida en uno e Importar partida en el otro (Carpetas y ayuda).",
                     "The profile is changed with the game closed, here or from your name at the top right. To move a save between profiles: Export save in one and Import save in the other (Folders and help)."), null);
        }

        /// How far that profile's story is: the ring at its right and the mission in its line. Its saves are only read.
        void ProfileStory(PlayerProfile p, Border ring, TextBlock line)
        {
            string data = System.IO.Path.Combine(Profiles.DirectoryFor(p.Id), "data"), time = line.Text;
            Action<Story> show = st =>
            {
                if (st == null) { line.Text = time + "  ·  " + L.T("Sin partida", "No save"); return; }
                line.Text = time + (st.Mission.Length > 0 ? "  ·  " + L.T("Historia: ", "Story: ") + st.Mission : "");
                ring.Child = StoryRing(st, 34, 9);
                ring.ToolTip = StoryTip(st);
            };
            if (NoPresence) { show(Story.Of(data)); return; }
            System.Threading.Tasks.Task.Run(() => Story.Of(data)).ContinueWith(t => w.Dispatcher.BeginInvoke(new Action(() => show(t.IsFaulted ? null : t.Result))));
        }

        string ProfileMods(PlayerProfile p)
        {
            bool current = p.Id == Profiles.Active;
            bool k = (current ? s.Get("ModMenu", "0") : Profiles.ValueOf(s, p.Id, "ModMenu", "0")) == "1";
            bool v = (current ? s.Get("ViceX", "0") : Profiles.ValueOf(s, p.Id, "ViceX", "0")) == "1" && ViceX.Installed(Game.ModsDir);
            bool h = (current ? s.Get("Homestead", "0") : Profiles.ValueOf(s, p.Id, "Homestead", "0")) == "1";
            string menus = k && v ? "Kerosene + ViceX" : k ? "Kerosene" : v ? "ViceX" : "";
            return h ? (menus.Length > 0 ? menus + " + " : "") + "Homestead" : menus;
        }

        /// "For the profile X" over the mod menu switches (they are per profile; the keys are not).
        void ProfileModNote()
        {
            PlayerProfile p = CurrentProfile();
            if (p == null) return;
            var row = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 2, 0, 8) };
            row.Children.Add(Avatar(p, 22));
            var t = new TextBlock { Text = string.Format(L.T("Para el perfil {0}. Las teclas son las mismas en todos los perfiles.", "For the profile {0}. The keys are the same in every profile."), p.Name),
                                    Margin = new Thickness(8, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.Wrap };
            t.Style = (Style)w.FindResource("Note");
            row.Children.Add(t);
            settingsBody.Children.Add(row);
        }
    }
}
