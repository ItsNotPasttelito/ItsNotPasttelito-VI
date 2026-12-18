// ItsNotPasttelito VI - PLAY with no engine on this PC (none comes with the launcher since 1.0.16): a card to
// choose Vodka or larp, which is then downloaded from its own GitHub page and used; any other engine (a
// repository's link, a folder) goes to Settings > Game engine.
using System;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Pasttelito
{
    public sealed partial class Ui
    {
        /// The version of "vodka" or "larp" already on this PC (used as it is, with no connection needed), or null.
        static string EngineHere(string key)
        {
            try { return (key == "vodka" ? Engines.Local(key) : LarpVersions.Local()).FirstOrDefault(LarpVersions.Installed); }
            catch (Exception) { return null; }
        }

        void AskForEngine()
        {
            bool gone = LarpVersions.Requested != "bundled", suits = hw != null && hw.SuitsVodka, nvidia = hw != null && hw.IsNvidia;
            string chosen = suits ? "vodka" : "larp", hereVodka = EngineHere("vodka"), hereLarp = EngineHere("larp");
            var card = WelcomeCard(600);
            Grid mine = overlayWelcome;   // (this card: an answer that comes when it is gone does nothing)
            var panel = new StackPanel();
            panel.Children.Add(new TextBlock { Text = L.T("Elige un motor para jugar", "Choose an engine to play"), FontSize = 21, FontWeight = FontWeights.Bold, TextWrapping = TextWrapping.Wrap });
            panel.Children.Add(new TextBlock
            {
                Text = (gone ? L.T("La versión que usabas ya no está en este PC. ", "The version you used is no longer on this PC. ") : "")
                     + L.T("El motor es el emulador que abre el juego. Elige uno y el launcher lo descarga de su página oficial de GitHub. Puedes cambiar cuando quieras: tus partidas son las mismas.",
                           "The engine is the emulator that opens the game. Choose one and the launcher downloads it from its official GitHub page. You can change it any time: your saves are the same."),
                FontSize = 14.5, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 8, 0, 14),
            });

            var detail = new TextBlock { FontSize = 13.5, TextWrapping = TextWrapping.Wrap, Foreground = (Brush)w.FindResource("Sub"), Margin = new Thickness(0, 12, 0, 0), MinHeight = 54 };
            var state = new TextBlock { FontSize = 13, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 8, 0, 0), Visibility = Visibility.Collapsed };
            Button use = null, later = null, other = null;
            Action show = () =>
            {
                string here = chosen == "vodka" ? hereVodka : hereLarp;
                detail.Text = (chosen == "vodka"
                    ? L.T("Vodka: un motor aparte, hecho a partir de larp. ", "Vodka: a separate engine, made from larp. ")
                      + (nvidia ? L.T("Añade su programa a un perfil del driver de NVIDIA para reservar más memoria para shaders; solo afecta a ese programa.",
                                      "It adds its program to a profile of the NVIDIA driver to set aside more memory for shaders; it only affects that program.") : "")
                    : L.T("larp: se descarga de larp-more-better. Un solo paquete, para NVIDIA y AMD.", "larp: downloaded from larp-more-better. One package, for NVIDIA and AMD."))
                    + L.T(" La primera vez prepara sus shaders y tarda más en cargar.", " The first time it makes its shaders and takes longer to load.");
                use.Content = here != null ? L.T("Usar ", "Use ") + Engines.Label(here) : L.T("Descargar y usar", "Download and use");
            };

            var picks = new UniformGridPicks();
            foreach (string key in new[] { "vodka", "larp" })
            {
                string id = key, here = key == "vodka" ? hereVodka : hereLarp;
                var content = new StackPanel { MinWidth = 200 };
                content.Children.Add(new TextBlock { Text = key == "vodka" ? "Vodka" : "larp", FontSize = 18, FontWeight = FontWeights.Bold, HorizontalAlignment = HorizontalAlignment.Center });
                content.Children.Add(new TextBlock
                {
                    Text = here != null ? L.T("Ya está en tu PC", "Already on your PC") : key == "vodka" && suits ? L.T("Recomendado para tu PC", "Recommended for your PC") : key == "larp" ? "larp-more-better" : L.T("Se descarga de GitHub", "Downloaded from GitHub"),
                    FontSize = 12, Opacity = 0.85, HorizontalAlignment = HorizontalAlignment.Center,
                });
                var rb = new RadioButton { Content = content, GroupName = "enginePick", IsChecked = id == chosen, Padding = new Thickness(12, 10, 12, 10), HorizontalAlignment = HorizontalAlignment.Stretch };
                System.Windows.Automation.AutomationProperties.SetName(rb, key == "vodka" ? "Vodka" : "larp");
                rb.Style = (Style)w.FindResource("Pill");
                rb.Checked += (o, e) => { chosen = id; state.Visibility = Visibility.Collapsed; show(); };
                picks.Add(rb);
            }
            panel.Children.Add(picks.Panel);
            panel.Children.Add(detail);
            panel.Children.Add(state);

            var foot = new Grid { Margin = new Thickness(0, 16, 0, 0) };
            other = SmallButton(L.T("Otro motor o repositorio…", "Another engine or repository…"), () =>
            {
                CloseWelcome();
                engineView = "custom";
                OpenSettings("larp");
            });
            other.ToolTip = L.T("Pega el enlace de GitHub de otro motor en Ajustes > Motor del juego", "Paste another engine's GitHub link in Settings > Game engine");
            other.HorizontalAlignment = HorizontalAlignment.Left; other.VerticalAlignment = VerticalAlignment.Center;
            foot.Children.Add(other);
            var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
            later = WelcomeButton(L.T("Ahora no", "Not now"), "Ghost", CloseWelcome);
            use = WelcomeButton("", "Primary", () =>
            {
                string key = chosen, here = key == "vodka" ? hereVodka : hereLarp, variant = Variant;
                if (here != null) { CloseWelcome(); agreed = here; UseVersion(here); return; }
                use.IsEnabled = other.IsEnabled = picks.Panel.IsEnabled = false;
                state.Text = L.T("Buscando la versión recomendada en GitHub…", "Looking for the recommended version on GitHub…");
                state.Foreground = (Brush)w.FindResource("Sub");
                state.Visibility = Visibility.Visible;
                Task.Factory.StartNew(() => key == "vodka" ? Engines.Newest(Engines.Catalogue(Engines.Vodka), variant) : LarpVersions.Latest()).ContinueWith(t => w.Dispatcher.BeginInvoke(new Action(() =>
                {
                    Exception x = t.IsFaulted ? t.Exception.GetBaseException() : null;   // (read even when the card is gone)
                    if (overlayWelcome != mine) return;
                    LarpVersions.Entry entry = x != null ? null : t.Result;
                    if (entry == null || !VersionIdle())
                    {
                        use.IsEnabled = other.IsEnabled = picks.Panel.IsEnabled = true;
                        state.Foreground = new SolidColorBrush(Orange);
                        state.Text = x is LarpVersions.Blocked || x is LarpVersions.RateLimited ? x.Message
                            : entry != null ? L.T("Espera a que termine lo que está en curso y vuelve a intentarlo.", "Wait for what is going on to end and try again.")
                            : x != null ? L.T("No se pudo consultar GitHub. Comprueba tu conexión y vuelve a intentarlo.", "GitHub could not be reached. Check your connection and try again.")
                            : L.T("Ese motor no tiene ahora mismo ninguna versión recomendada. Elige el otro.", "That engine has no recommended version right now. Choose the other one.");
                        return;
                    }
                    CloseWelcome();
                    if (key == "vodka") { agreed = Engines.IdFor(Engines.Vodka, entry.Tag); InstallEngine(Engines.Vodka, entry); }
                    else InstallLarp(entry);
                })));
            });
            buttons.Children.Add(later);
            buttons.Children.Add(use);
            foot.Children.Add(buttons);
            panel.Children.Add(foot);
            show();
            card.Child = panel;
            use.Focus();
        }

        /// Two choices side by side, of the same width.
        sealed class UniformGridPicks
        {
            internal readonly System.Windows.Controls.Primitives.UniformGrid Panel = new System.Windows.Controls.Primitives.UniformGrid { Rows = 1 };
            internal void Add(RadioButton b) { b.Margin = new Thickness(Panel.Children.Count == 0 ? 0 : 10, 0, 0, 0); Panel.Children.Add(b); }
        }
    }
}
