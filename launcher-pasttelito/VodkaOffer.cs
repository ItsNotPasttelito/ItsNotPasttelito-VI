// ItsNotPasttelito VI - offers Vodka, once, to the players it suits: an NVIDIA RTX card with 6 to 16 GB
// who play with larp. Nothing changes until they say yes; "later" asks again in a week, and not at all
// once they have said no or have used Vodka. Going back is one click (Settings > Game engine).
using System;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Pasttelito
{
    public sealed partial class Ui
    {
        const string VodkaAnswer = "VodkaOffer";   // "no", "yes", or when to ask again (UTC)

        bool VodkaWanted()
        {
            if (hw == null || !hw.SuitsVodka || !GameFound || !Engines.Active.IsLarp || s.Has("EngineLast.vodka")) return false;
            string said = s.Get(VodkaAnswer, "");
            if (said.Length == 0) return true;
            DateTime again;
            return DateTime.TryParse(said, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out again) && DateTime.UtcNow >= again;
        }

        /// At start, after everything else that opens by itself; `then` goes on with the rest.
        void OfferVodka(Action then)
        {
            if (!VodkaWanted()) { then(); return; }
            if (VodkaCannotAsk) { vodkaWaits = true; then(); return; }
            AskVodka(then);
        }

        bool vodkaWaits;   // something else was open: asked when it closes (VodkaTurn, every second)
        bool VodkaCannotAsk { get { return WelcomeShown || overlayDialog.IsVisible || overlaySettings.IsVisible || overlaySetup.IsVisible || overlayCompile.IsVisible || !VersionIdle(); } }

        void VodkaTurn()
        {
            if (!vodkaWaits || !w.IsActive || VodkaCannotAsk) return;
            vodkaWaits = false;
            OfferVodka(() => { });
        }

        /// "Later" can be pressed after that many seconds (time to read): the number runs down in a ring that empties.
        /// The other button does not wait.
        static void LaterAfter(Button b, int seconds)
        {
            string text = (string)b.Content;
            System.Windows.Automation.AutomationProperties.SetName(b, text);
            const double size = 24, line = 2;
            double round = Math.PI * (size - line) / line;   // (the dashes are measured in line widths)
            var number = new TextBlock { Text = seconds.ToString(CultureInfo.InvariantCulture), FontSize = 12.5, FontWeight = FontWeights.Bold, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            var ring = new System.Windows.Shapes.Ellipse
            {
                Width = size, Height = size, StrokeThickness = line, StrokeDashArray = new DoubleCollection { round, round },
                Stroke = new LinearGradientBrush(Color.FromRgb(0xFF, 0x4F, 0xA3), Color.FromRgb(0xFF, 0x8A, 0x4C), 45),
                RenderTransformOrigin = new Point(0.5, 0.5), RenderTransform = new RotateTransform(-90),
            };
            var circle = new Grid { Width = size, Height = size, Margin = new Thickness(10, 0, 0, 0) };
            circle.Children.Add(new System.Windows.Shapes.Ellipse { Width = size, Height = size, StrokeThickness = line, Stroke = new SolidColorBrush(Color.FromArgb(0x38, 0xFF, 0xFF, 0xFF)) });
            circle.Children.Add(ring);
            circle.Children.Add(number);
            var both = new StackPanel { Orientation = Orientation.Horizontal };
            both.Children.Add(new TextBlock { Text = text, VerticalAlignment = VerticalAlignment.Center, Opacity = 0.45 });
            both.Children.Add(circle);
            b.Content = both;
            // (Not IsEnabled: the whole button would be dimmed, the ring too.)
            b.IsHitTestVisible = false; b.Focusable = false;
            // One clock for the number, the ring and the button; it starts once the card is on the screen.
            System.Diagnostics.Stopwatch clock = null;
            var tick = new System.Windows.Threading.DispatcherTimer(System.Windows.Threading.DispatcherPriority.Render) { Interval = TimeSpan.FromMilliseconds(33) };
            tick.Tick += (o, e) =>
            {
                double left = seconds - clock.Elapsed.TotalSeconds;
                if (left <= 0) { tick.Stop(); b.MinWidth = b.ActualWidth; b.MinHeight = b.ActualHeight; b.Content = text; b.IsHitTestVisible = true; b.Focusable = true; return; }
                number.Text = ((int)Math.Ceiling(left)).ToString(CultureInfo.InvariantCulture);
                ring.StrokeDashOffset = round * (1 - left / seconds);
            };
            b.Loaded += (o, e) => { if (clock == null) { clock = System.Diagnostics.Stopwatch.StartNew(); tick.Start(); } };
            b.Unloaded += (o, e) => tick.Stop();
        }

        void AskVodka(Action then)
        {
            var card = WelcomeCard(600);
            var panel = new StackPanel();
            panel.Children.Add(new TextBlock { Text = L.T("Tu PC puede ir más fluido con Vodka", "Your PC may run smoother with Vodka"), FontSize = 21, FontWeight = FontWeights.Bold, TextWrapping = TextWrapping.Wrap });
            panel.Children.Add(new TextBlock
            {
                Text = hw.GpuName + " · " + hw.VramGb.ToString("0", CultureInfo.InvariantCulture) + " GB",
                FontSize = 13.5, Foreground = (Brush)w.FindResource("Sub"), Margin = new Thickness(0, 3, 0, 12),
            });
            panel.Children.Add(new TextBlock
            {
                Text = L.T("Vodka es otro motor para abrir el juego. En nuestras pruebas con una RTX 4060 dio entre un 30 % y un 60 % más de FPS que larp 1.3.1 con los mismos ajustes, y en alguna escena casi el doble.",
                           "Vodka is another engine that opens the game. In our tests with an RTX 4060 it gave 30% to 60% more FPS than larp 1.3.1 with the same settings, and almost twice as many in one scene."),
                FontSize = 14.5, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 10),
            });
            foreach (string line in new[] {
                L.T("Tus partidas son las mismas y se guarda una copia antes de jugar.", "Your saves are the same, and a copy is kept before you play."),
                L.T("La primera vez prepara sus shaders: puede tardar unos 20 minutos o más. Después carga rápido.", "The first time it makes its shaders: that may take 20 minutes or more. After that it loads fast."),
                L.T("Vodka añade su programa a un perfil del driver de NVIDIA para reservar más memoria para shaders. Solo afecta a ese programa.",
                    "Vodka adds its program to a profile of the NVIDIA driver to set aside more memory for shaders. It only affects that program."),
                L.T("Puedes cambiar de motor cuando quieras en Ajustes > Motor del juego.", "You can change the engine any time in Settings > Game engine.") })
            {
                var row = new Grid { Margin = new Thickness(0, 0, 0, 5) };
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(16) });
                row.ColumnDefinitions.Add(new ColumnDefinition());
                row.Children.Add(new TextBlock { Text = "•", FontSize = 13.5, Foreground = (Brush)w.FindResource("Sub") });
                var t = new TextBlock { Text = line, TextWrapping = TextWrapping.Wrap, FontSize = 13.5, Foreground = (Brush)w.FindResource("Sub") };
                Grid.SetColumn(t, 1);
                row.Children.Add(t);
                panel.Children.Add(row);
            }
            var state = new TextBlock { FontSize = 13, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 8, 0, 0), Visibility = Visibility.Collapsed };
            panel.Children.Add(state);

            var foot = new Grid { Margin = new Thickness(0, 16, 0, 0) };
            var never = new CheckBox { Content = L.T("No volver a preguntar", "Do not ask again"), VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Left, FontSize = 13, Foreground = (Brush)w.FindResource("Sub") };
            foot.Children.Add(never);
            var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
            Button use = null, later = null;
            bool left = false;
            later = WelcomeButton(L.T("Después", "Later"), "Ghost", () =>
            {
                if (!later.IsHitTestVisible) return;   // (still counting)
                left = true;
                s.Set(VodkaAnswer, never.IsChecked == true ? "no" : DateTime.UtcNow.AddDays(7).ToString("o", CultureInfo.InvariantCulture));
                SaveQuietly();
                CloseWelcome();
                then();
            });
            use = WelcomeButton(L.T("Usar Vodka", "Use Vodka"), "Primary", () =>
            {
                use.IsEnabled = false;
                never.Visibility = Visibility.Collapsed;
                state.Text = L.T("Buscando la última versión en GitHub…", "Looking for the newest version on GitHub…");
                state.Foreground = (Brush)w.FindResource("Sub");
                state.Visibility = Visibility.Visible;
                string variant = Variant;
                Task.Factory.StartNew(() => Engines.Newest(Engines.Catalogue(Engines.Vodka), variant)).ContinueWith(t => w.Dispatcher.BeginInvoke(new Action(() =>
                {
                    if (left) return;
                    LarpVersions.Entry entry = t.IsFaulted ? null : t.Result;
                    // (One is here already: it is used, with or without a connection; newer ones are offered as always.)
                    string here = Engines.Local("vodka").FirstOrDefault();
                    if (entry == null && here == null || !VersionIdle())
                    {
                        use.IsEnabled = true;
                        never.Visibility = Visibility.Visible;
                        state.Foreground = new SolidColorBrush(Orange);
                        state.Text = !VersionIdle() ? L.T("Espera a que termine lo que está en curso y vuelve a intentarlo.", "Wait for what is going on to end and try again.")
                            : L.T("No se pudo consultar GitHub. Comprueba tu conexión y vuelve a intentarlo, o hazlo después.", "GitHub could not be reached. Check your connection and try again, or do it later.");
                        return;
                    }
                    CloseWelcome();
                    agreed = here ?? Engines.IdFor(Engines.Vodka, entry.Tag);
                    if (here != null) UseVersion(here); else InstallEngine(Engines.Vodka, entry);
                })));
            });
            LaterAfter(later, 5);
            buttons.Children.Add(later);
            buttons.Children.Add(use);
            foot.Children.Add(buttons);
            panel.Children.Add(foot);
            card.Child = panel;
            use.Focus();
        }
    }
}
