// ItsNotPasttelito VI - the first time it opens: pick the language (once, also for those coming
// from v1), then what this version brings (once per version; "Done" waits until it is read to the
// end), then the desktop shortcut offer.
using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Pasttelito
{
    public sealed partial class Ui
    {
        Grid overlayWelcome;

        bool WelcomeShown { get { return overlayWelcome != null && overlayWelcome.Visibility == Visibility.Visible; } }

        void FirstRun()
        {
            if (WelcomeShown) return;
            if (!s.Has(Migration.OldBlobsFlag) && !Migration.Busy && System.Threading.Interlocked.Exchange(ref Migration.OldBlobsTried, 1) == 0)
            {
                // In the background (tens of thousands of files); the flag once it is done.
                System.Windows.Threading.Dispatcher ui = w.Dispatcher;
                System.Threading.Tasks.Task.Run(() =>
                {
                    if (Migration.DeleteOldBlobs())
                        ui.BeginInvoke(new Action(() => { s.Set(Migration.OldBlobsFlag, "1"); SaveQuietly(); }));
                });
            }
            if (!s.Has("LanguageChosen")) AskLanguage();
            else if (s.Get("NotesSeen", "") != BuildInfo.Version) ShowNotes();
            // Profiles (new in 1.0.11): once, right after the notes; it can be skipped.
            else if (Profiles.Active != 0 && s.Get("ProfileSetupDone", "") != "1" && CurrentProfile() != null) ShowProfileEditor(CurrentProfile(), true);
            else if (!OfferShaderImport(() => OfferVodka(OfferShortcut))) OfferVodka(OfferShortcut);
        }

        void CloseWelcome()
        {
            if (overlayWelcome == null) return;
            ((Panel)overlayWelcome.Parent).Children.Remove(overlayWelcome);
            overlayWelcome = null;
        }

        /// A card over everything (dialogs too), on the darkened window.
        Border WelcomeCard(double width)
        {
            CloseWelcome();
            var card = new Border
            {
                Width = width, VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center,
                CornerRadius = new CornerRadius(18), Padding = new Thickness(30, 26, 30, 26),
                Background = new SolidColorBrush(Color.FromRgb(0x1F, 0x15, 0x38)),
                BorderBrush = (Brush)w.FindResource("Line"), BorderThickness = new Thickness(1),
            };
            overlayWelcome = new Grid { Background = new SolidColorBrush(Color.FromArgb(0xE6, 0x0B, 0x07, 0x14)) };
            overlayWelcome.Children.Add(card);
            // (The keyboard stays in the card: what is behind it is not for now.)
            System.Windows.Input.KeyboardNavigation.SetTabNavigation(overlayWelcome, System.Windows.Input.KeyboardNavigationMode.Cycle);
            System.Windows.Input.KeyboardNavigation.SetControlTabNavigation(overlayWelcome, System.Windows.Input.KeyboardNavigationMode.Cycle);
            System.Windows.Input.KeyboardNavigation.SetDirectionalNavigation(overlayWelcome, System.Windows.Input.KeyboardNavigationMode.Contained);
            Panel.SetZIndex(overlayWelcome, 30);
            ((Panel)overlayDialog.Parent).Children.Add(overlayWelcome);
            return card;
        }

        Button WelcomeButton(string text, string style, Action click)
        {
            var b = new Button { Content = text, Style = (Style)w.FindResource(style), FontSize = 14.5, Padding = new Thickness(22, 9, 22, 9), Margin = new Thickness(10, 0, 0, 0) };
            b.Click += (o, e) => click();
            return b;
        }

        void AskLanguage()
        {
            var card = WelcomeCard(460);
            var panel = new StackPanel();
            panel.Children.Add(new TextBlock { Text = "Choose your language", FontSize = 20, FontWeight = FontWeights.Bold });
            panel.Children.Add(new TextBlock { Text = "Elige tu idioma", FontSize = 15, Foreground = (Brush)w.FindResource("Sub"), Margin = new Thickness(0, 4, 0, 0) });
            panel.Children.Add(new TextBlock
            {
                Text = "You can change it later in Settings.  ·  Puedes cambiarlo después en Ajustes.",
                Style = (Style)w.FindResource("Note"), FontSize = 12.5, Foreground = (Brush)w.FindResource("Muted"), Margin = new Thickness(0, 12, 0, 0),
            });
            var row = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 22, 0, 0) };
            var es = WelcomeButton("Español", "Ghost", () => ChooseLanguage("es"));
            var en = WelcomeButton("English", "Primary", () => ChooseLanguage("en"));
            row.Children.Add(es);
            row.Children.Add(en);
            panel.Children.Add(row);
            card.Child = panel;
            en.Focus();
        }

        void ChooseLanguage(string language)
        {
            s.Language = language;
            L.Init(language);
            s.Set("LanguageChosen", "1");
            SaveQuietly();
            Texts();
            Refresh();
            CloseWelcome();
            FirstRun();
        }

        ScrollViewer notesScroll;

        void ShowNotes()
        {
            var card = WelcomeCard(600);
            var panel = new StackPanel();
            panel.Children.Add(new TextBlock { Text = "ItsNotPasttelito VI v" + BuildInfo.Version, FontSize = 21, FontWeight = FontWeights.Bold });
            panel.Children.Add(new TextBlock
            {
                Text = L.T("Notas del parche", "Patch notes"), FontSize = 13.5, Foreground = (Brush)w.FindResource("Sub"), Margin = new Thickness(0, 2, 0, 12),
            });

            var body = new StackPanel { Margin = new Thickness(0, 0, 14, 0) };
            foreach (var section in L.T("es", "en") == "es" ? PatchNotes.Es : PatchNotes.En)
            {
                var head = new TextBlock { Text = section[0] };
                head.Style = (Style)w.FindResource("H2");
                head.Margin = new Thickness(0, body.Children.Count == 0 ? 0 : 16, 0, 6);
                body.Children.Add(head);
                for (int i = 1; i < section.Length; i++)
                {
                    var line = new Grid { Margin = new Thickness(0, 0, 0, 6) };
                    line.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(16) });
                    line.ColumnDefinitions.Add(new ColumnDefinition());
                    line.Children.Add(new TextBlock { Text = "•", FontSize = 13.5, Foreground = (Brush)w.FindResource("Sub") });
                    // (A line that starts with "**" stands out.)
                    bool strong = section[i].StartsWith("**", StringComparison.Ordinal);
                    var t = new TextBlock { Text = strong ? section[i].Substring(2) : section[i], TextWrapping = TextWrapping.Wrap, FontSize = 13.5 };
                    if (strong) t.FontWeight = FontWeights.Bold;
                    else t.Foreground = (Brush)w.FindResource("Sub");
                    Grid.SetColumn(t, 1);
                    line.Children.Add(t);
                    body.Children.Add(line);
                }
            }
            var links = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 8, 0, 4) };
            if (BuildInfo.Repo.Length > 0)
                links.Children.Add(SmallButton(L.T("Dar estrella en GitHub", "Star on GitHub"), () => OpenLink("https://github.com/" + BuildInfo.Repo)));
            links.Children.Add(SmallButton(L.T("Abrir Discord", "Open Discord"), () => OpenLink(DiscordInvite)));
            body.Children.Add(links);

            notesScroll = new ScrollViewer { Content = body, MaxHeight = 330, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
            panel.Children.Add(notesScroll);

            var hint = new TextBlock
            {
                Text = L.T("Desliza hasta el final para continuar", "Scroll to the end to continue"),
                FontSize = 12.5, Foreground = (Brush)w.FindResource("Muted"), VerticalAlignment = VerticalAlignment.Center,
            };
            var done = WelcomeButton(L.T("Listo", "Done"), "Primary", () =>
            {
                s.Set("NotesSeen", BuildInfo.Version);
                SaveQuietly();
                CloseWelcome();
                FirstRun();
            });
            done.IsEnabled = false;
            Action check = () =>
            {
                if (done.IsEnabled || notesScroll.ExtentHeight <= 0) return;
                if (notesScroll.VerticalOffset >= notesScroll.ScrollableHeight - 2)
                {
                    done.IsEnabled = true;
                    hint.Visibility = Visibility.Hidden;
                }
            };
            notesScroll.ScrollChanged += (o, e) => check();
            var row = new Grid { Margin = new Thickness(0, 18, 0, 0) };
            row.Children.Add(hint);
            done.HorizontalAlignment = HorizontalAlignment.Right;
            row.Children.Add(done);
            panel.Children.Add(row);
            card.Child = panel;
            notesScroll.Focus();
        }
    }
}
