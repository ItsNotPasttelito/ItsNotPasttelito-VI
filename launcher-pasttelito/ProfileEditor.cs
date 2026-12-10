// ItsNotPasttelito VI - the profile editor: name and photo (only one of the launcher's own photos, by the
// user's choice: no files of the player's are read; none chosen: the initials), with a live preview. The same card for the first start after the update (after
// the patch notes: "set up your profile", which can be skipped), for a new profile and for editing one.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Ellipse = System.Windows.Shapes.Ellipse;

namespace Pasttelito
{
    public sealed partial class Ui
    {
        const string AvatarPrefix = "Pasttelito.avatar.";

        /// The default photos inside the launcher, in order.
        static List<string> DefaultAvatars()
        {
            try { return Assembly.GetExecutingAssembly().GetManifestResourceNames().Where(n => n.StartsWith(AvatarPrefix, StringComparison.Ordinal)).OrderBy(n => n, StringComparer.Ordinal).ToList(); }
            catch (Exception) { return new List<string>(); }
        }

        static ImageSource ResourceImage(string name, int width)
        {
            try
            {
                using (Stream st = Assembly.GetExecutingAssembly().GetManifestResourceStream(name))
                {
                    if (st == null) return null;
                    var img = new BitmapImage();
                    img.BeginInit();
                    img.CacheOption = BitmapCacheOption.OnLoad;
                    img.DecodePixelWidth = width;
                    img.StreamSource = st;
                    img.EndInit();
                    img.Freeze();
                    return img;
                }
            }
            catch (Exception) { return null; }
        }

        /// `firstRun`: after the update's notes (Skip keeps everything as it is). `p` null: a new profile.
        void ShowProfileEditor(PlayerProfile p, bool firstRun)
        {
            bool isNew = p == null;
            // (Nothing about profiles changes with the game open or a version being installed; the first-run one shows before any.)
            if (!firstRun && !CanSwitchProfile()) return;
            PlayerProfile target = p;   // (set once a new profile is made, so a second try does not make another)
            var card = WelcomeCard(640);
            var panel = new StackPanel();
            panel.Children.Add(new TextBlock
            {
                Text = firstRun ? L.T("Configura tu perfil", "Set up your profile") : isNew ? L.T("Nuevo perfil", "New profile") : L.T("Editar perfil", "Edit profile"),
                FontSize = 24, FontWeight = FontWeights.Bold
            });
            panel.Children.Add(new TextBlock
            {
                Text = firstRun
                    ? L.T("Novedad: ahora puede haber hasta 5 perfiles, cada uno con sus partidas, sus copias y sus mod menus. " + (HasSaves() ? "Tu partida y tus ajustes ya están en este perfil; solo falta ponerle tu nombre y una foto." : "Ponle tu nombre y una foto a tu perfil."),
                          "New: there can now be up to 5 profiles, each with its own saves, backups and mod menus. " + (HasSaves() ? "Your save and settings are already in this profile; it just needs your name and a photo." : "Give your profile your name and a photo."))
                    : isNew ? L.T("Empieza sin partidas (el juego comienza desde el principio) y con los mod menus apagados.", "It starts with no saves (the game begins from the start) and with the mod menus off.")
                    : L.T("Cambia el nombre o la foto. Sus partidas no cambian.", "Change the name or the photo. Its saves do not change."),
                FontSize = 13.5, Foreground = (Brush)w.FindResource("Sub"), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 6, 0, 18)
            });

            string color = p != null ? p.Color : "#70569C";
            // The choice: "res:<name>" (one of the launcher's photos), "" (none: the initials) or null (keep the current one).
            string choice = null;
            ImageSource current = p != null ? AvatarImage(p) : null;

            var top = new Grid();
            top.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            top.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            var preview = new ContentControl { Width = 104, Height = 104, Margin = new Thickness(0, 0, 22, 0), VerticalAlignment = VerticalAlignment.Top };
            top.Children.Add(preview);
            var right = new StackPanel();
            right.Children.Add(new TextBlock { Text = L.T("Nombre", "Name"), FontSize = 12.5, FontWeight = FontWeights.SemiBold, Foreground = (Brush)w.FindResource("Sub"), Margin = new Thickness(0, 0, 0, 6) });
            var name = new TextBox
            {
                Text = p != null ? p.Name : "", MaxLength = 40, FontSize = 16, Padding = new Thickness(12, 9, 12, 9), Foreground = Brushes.White, CaretBrush = Brushes.White,
                Background = new SolidColorBrush(Color.FromRgb(0x15, 0x0E, 0x26)), BorderBrush = (Brush)w.FindResource("Line")
            };
            right.Children.Add(name);
            var error = new TextBlock { FontSize = 12.5, Foreground = new SolidColorBrush(Color.FromRgb(0xF2, 0xA6, 0x3B)), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 6, 0, 0), Visibility = Visibility.Collapsed };
            right.Children.Add(error);
            Grid.SetColumn(right, 1);
            top.Children.Add(right);
            panel.Children.Add(top);

            Action redraw = () =>
            {
                ImageSource img = choice == null ? current : choice == "" ? null
                                : ResourceImage(choice.Substring(4), 256);
                string shown = name.Text.Trim().Length > 0 ? name.Text.Trim() : "?";
                preview.Content = Avatar(shown, color, img, 104);
            };
            name.TextChanged += (o, e) => { redraw(); error.Visibility = Visibility.Collapsed; };

            panel.Children.Add(new TextBlock { Text = L.T("Foto", "Photo"), FontSize = 12.5, FontWeight = FontWeights.SemiBold, Foreground = (Brush)w.FindResource("Sub"), Margin = new Thickness(0, 20, 0, 8) });
            var photos = new WrapPanel();
            var tiles = new List<Border>();
            Action<Border> select = null;
            select = chosen => { foreach (Border t in tiles) t.BorderBrush = t == chosen ? (Brush)w.FindResource("Accent") : Brushes.Transparent; };
            Func<FrameworkElement, string, string, Border> tile = (content, value, tip) =>
            {
                var b = new Border { Child = content, Width = 62, Height = 62, CornerRadius = new CornerRadius(31), BorderThickness = new Thickness(3), BorderBrush = Brushes.Transparent,
                                     Margin = new Thickness(0, 0, 8, 8), Cursor = Cursors.Hand, ToolTip = tip, Padding = new Thickness(2) };
                b.MouseLeftButtonUp += (o, e) =>
                {
                    // The chosen one again: none (the initials).
                    if (choice == value) { choice = ""; select(null); }
                    else { choice = value; select(b); }
                    redraw();
                };
                tiles.Add(b);
                photos.Children.Add(b);
                return b;
            };
            foreach (string res in DefaultAvatars())
            {
                ImageSource img = ResourceImage(res, 128);
                if (img != null) tile(new Ellipse { Fill = new ImageBrush(img) { Stretch = Stretch.UniformToFill } }, "res:" + res, null);
            }
            panel.Children.Add(photos);
            panel.Children.Add(new TextBlock { Text = L.T("Elige una foto (púlsala otra vez para quitarla). Sin foto, el perfil muestra tus iniciales.", "Pick a photo (click it again to remove it). With none, the profile shows your initials."),
                                               FontSize = 12, Foreground = (Brush)w.FindResource("Muted"), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 2, 0, 0) });

            var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 22, 0, 0) };
            buttons.Children.Add(WelcomeButton(firstRun ? L.T("Ahora no", "Not now") : L.T("Cancelar", "Cancel"), "Ghost", () =>
            {
                CloseWelcome();
                if (firstRun) { s.Set("ProfileSetupDone", "1"); SaveQuietly(); FirstRun(); }
            }));
            Button save = WelcomeButton(firstRun ? L.T("Guardar y continuar", "Save and continue") : isNew ? L.T("Crear perfil", "Create profile") : L.T("Guardar", "Save"), "Primary", () => { });
            save.Click += (o, e) =>
            {
                string error1 = SaveProfileEditor(ref target, name.Text, choice);
                if (error1 != null) { error.Text = error1; error.Visibility = Visibility.Visible; return; }
                CloseWelcome();
                if (firstRun) { s.Set("ProfileSetupDone", "1"); SaveQuietly(); }
                AfterProfileChange();
                if (firstRun) FirstRun();
            };
            buttons.Children.Add(save);
            panel.Children.Add(buttons);
            name.KeyDown += (o, e) => { if (e.Key == Key.Enter) { e.Handled = true; save.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent)); } };
            card.Child = panel;
            redraw();
            name.Focus();
            name.SelectAll();
        }

        bool HasSaves()
        {
            try { return Directory.Exists(s.DataDir) && Directory.EnumerateFiles(s.DataDir, "*", SearchOption.AllDirectories).Any(f => f.IndexOf("\\saves\\", StringComparison.OrdinalIgnoreCase) >= 0); }
            catch (Exception) { return false; }
        }

        /// Makes or changes the profile; null when it went well, else what to tell.
        string SaveProfileEditor(ref PlayerProfile p, string name, string choice)
        {
            try
            {
                int id;
                if (p == null)
                {
                    var before = ProfileList().Select(x => x.Id).ToList();
                    Profiles.Add(s, name);
                    PlayerProfile made = ProfileList().FirstOrDefault(x => !before.Contains(x.Id));
                    if (made == null) return L.T("No se pudo crear el perfil.", "The profile could not be made.");
                    id = made.Id;
                    p = made;
                }
                else
                {
                    id = p.Id;
                    if (name.Trim() != p.Name) Profiles.Rename(id, name);
                }
                if (choice == null) return null;
                if (choice == "") { Profiles.Photo(id, ""); return null; }
                // A default photo: out of the exe into a temporary file for Photo, which copies and resizes it.
                string tmp = Path.Combine(Path.GetTempPath(), "pasttelito-avatar-" + Guid.NewGuid().ToString("N") + ".img");
                try
                {
                    using (Stream st = Assembly.GetExecutingAssembly().GetManifestResourceStream(choice.Substring(4)))
                    using (var output = File.Create(tmp))
                    {
                        if (st == null) return L.T("Esa foto no está en el launcher.", "That photo is not in the launcher.");
                        st.CopyTo(output);
                    }
                    Profiles.Photo(id, tmp);
                }
                finally { try { File.Delete(tmp); } catch (Exception) { } }
                return null;
            }
            catch (Exception e) { return e.Message; }
        }
    }
}
