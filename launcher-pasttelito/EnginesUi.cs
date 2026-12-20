// ItsNotPasttelito VI - Settings > Game engine: which engine runs the game (larp, Vodka or one of the player's own,
// by its GitHub repository) and, under it, its versions: find, install, use, go back, delete, what is new, automatic
// updates and its shader cache. larp's own page is VersionSettings.cs; the work is Engines' and LarpVersions'.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Pasttelito
{
    public sealed partial class Ui
    {
        /// What the page of an engine shows (kept while the launcher is open).
        sealed class EngineState
        {
            internal List<LarpVersions.Entry> List = new List<LarpVersions.Entry>();
            internal bool Busy, Failed, Asked, ShowAll, Measuring;
            internal string Status = "";
            internal long CacheBytes = -1;   // -1: to measure, -2: could not be read
        }

        readonly Dictionary<string, EngineState> engineStates = new Dictionary<string, EngineState>();
        string engineView = "";       // "larp", "vodka", "custom": the engine shown ("": the one in use)
        string customView = "";       // of the player's engines, the one shown (its key)
        string repoText = "", repoStatus = "";
        bool repoBusy, repoFailed;
        Engine offerEngine;           // the engine in use when its newest version was looked up (OfferEngine)
        LarpVersions.Entry offerEntry;

        EngineState StateOf(Engine e)
        {
            EngineState st;
            if (!engineStates.TryGetValue(e.Key, out st)) engineStates[e.Key] = st = new EngineState();
            return st;
        }

        string EngineView { get { return engineView.Length > 0 ? engineView : Engines.Active.Custom ? "custom" : Engines.Active.Key; } }

        // ---- The page --------------------------------------------------------------------------------------

        void EngineTab()
        {
            Engine active = Engines.Active;
            Note(L.T("El motor es el emulador que abre el juego. Puedes cambiar cuando quieras: tus partidas son las mismas en todos y se guarda una copia antes de jugar con otro.",
                     "The engine is the emulator that opens the game. Change it whenever you want: your saves are the same in all of them, and a copy is kept before you play with another one."), null);
            var picks = new WrapPanel { Margin = new Thickness(0, 8, 0, 2) };
            foreach (string[] p in new[] {
                new[] { "larp", "larp", "larp-more-better", "larp-more-better" },
                new[] { "vodka", "Vodka", "Derivado de larp, se descarga", "Comes from larp, downloaded" },
                new[] { "custom", L.T("Personalizado", "Custom"), "Cualquier repo de GitHub", "Any GitHub repository" } })
            {
                string id = p[0];
                bool on = Game.HasLarp && id == (active.Custom ? "custom" : active.Key);
                var content = new StackPanel { MinWidth = 150 };
                content.Children.Add(new TextBlock { Text = p[1] + (on ? "  ✓" : ""), FontSize = 17, FontWeight = FontWeights.Bold, HorizontalAlignment = HorizontalAlignment.Center });
                content.Children.Add(new TextBlock { Text = on ? L.T("En uso", "In use") + (id == "larp" && !LarpVersions.Earlier(Game.LarpDir) ? " · larp-more-better" : "") : L.T(p[2], p[3]), FontSize = 11.5, Opacity = 0.8, HorizontalAlignment = HorizontalAlignment.Center });
                var rb = new RadioButton { Content = content, GroupName = "engine", IsChecked = id == EngineView, Padding = new Thickness(12, 8, 12, 8) };
                System.Windows.Automation.AutomationProperties.SetName(rb, p[1]);
                rb.Style = (Style)w.FindResource("Pill");
                rb.Checked += (o, e) => { engineView = id; BuildSettingsLater(); };
                picks.Children.Add(rb);
            }
            settingsBody.Children.Add(picks);
            var now = new WrapPanel { Margin = new Thickness(0, 6, 0, 4) };
            now.Children.Add(new TextBlock { Text = Game.HasLarp ? L.T("Juegas con: ", "You play with: ") + Engines.ActiveLabel : L.T("Todavía no hay ningún motor: elige uno y descarga su versión recomendada.", "There is no engine yet: choose one and download its recommended version."), FontSize = 14, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 14, 0) });
            if (!active.IsLarp) now.Children.Add(Act(L.T("Volver a larp", "Back to larp"), BackToLarp, VersionIdle()));
            settingsBody.Children.Add(now);

            if (EngineView == "larp") { SubHeader(L.T("VERSIONES DE LARP (LARP-MORE-BETTER)", "LARP VERSIONS (LARP-MORE-BETTER)"));
                Note(L.T("larp se descarga de larp-more-better, tal como lo publica su autor. Hay un solo paquete para Windows, que sirve para NVIDIA y AMD.",
                         "larp is downloaded from larp-more-better, as its author publishes it. There is one package for Windows, for NVIDIA and AMD."), null);
                VersionSettings(); }
            else if (EngineView == "vodka") EnginePage(Engines.Vodka);
            else CustomPage();
        }

        void BackToLarp()
        {
            string last = s.Get("EngineLast.larp", "bundled");
            if (!LarpVersions.Installed(last) || Engines.IsId(last)) last = LarpVersions.Local().FirstOrDefault(LarpVersions.Installed);
            if (last != null) { UseVersion(last); return; }
            engineView = "larp";   // none on this PC: its page, to download one
            BuildSettingsLater();
        }

        void CustomPage()
        {
            List<Engine> mine = Engines.Custom(s);
            SubHeader(L.T("TUS MOTORES", "YOUR ENGINES"));
            Note(L.T("Pega el enlace de GitHub de un emulador derivado de larp. El launcher comprueba si es compatible y, si no lo es, te dice por qué. Puedes guardar varios, cambiar entre ellos o quitarlos.",
                     "Paste the GitHub link of an emulator that comes from larp. The launcher checks whether it is compatible and, if not, tells you why. You can keep several, switch between them or remove them."), null);
            var g = new Grid { Margin = new Thickness(0, 6, 0, 4) };
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            var box = new TextBox { Text = repoText, FontSize = 14, Padding = new Thickness(10, 8, 10, 8), MaxLength = 300, VerticalContentAlignment = VerticalAlignment.Center, IsEnabled = !repoBusy,
                                    ToolTip = "https://github.com/usuario/proyecto" };
            box.Style = (Style)w.FindResource("Field");
            System.Windows.Automation.AutomationProperties.SetName(box, L.T("Enlace de GitHub del motor", "GitHub link of the engine"));
            box.TextChanged += (o, e) => repoText = box.Text;
            box.KeyDown += (o, e) => { if (e.Key == System.Windows.Input.Key.Enter) { e.Handled = true; CheckRepo(); } };
            g.Children.Add(box);
            Button add = SmallButton(repoBusy ? L.T("Comprobando…", "Checking…") : L.T("Comprobar y añadir", "Check and add"), CheckRepo);
            add.Style = (Style)w.FindResource("Primary");
            add.Padding = new Thickness(18, 8, 18, 8); add.Margin = new Thickness(8, 0, 0, 0); add.IsEnabled = !repoBusy;
            Grid.SetColumn(add, 1);
            g.Children.Add(add);
            settingsBody.Children.Add(g);
            if (repoStatus.Length > 0)
            {
                TextBlock t = Note((repoFailed ? "⚠ " : "") + repoStatus, null);
                if (repoFailed) t.Foreground = new SolidColorBrush(Orange);
            }
            if (mine.Count == 0) return;
            Engine shown = mine.FirstOrDefault(e => e.Key == customView) ?? mine.FirstOrDefault(e => e.Key == Engines.Active.Key) ?? mine[0];
            if (mine.Count > 1)
            {
                var pills = new WrapPanel { Margin = new Thickness(0, 8, 0, 0) };
                foreach (Engine e in mine)
                {
                    string key = e.Key;
                    var rb = new RadioButton { Content = e.Name, ToolTip = e.Repo, GroupName = "customEngine", IsChecked = e == shown, FontSize = 13, Padding = new Thickness(14, 6, 14, 6) };
                    rb.Style = (Style)w.FindResource("Pill");
                    rb.Checked += (o, x) => { customView = key; BuildSettingsLater(); };
                    pills.Children.Add(rb);
                }
                settingsBody.Children.Add(pills);
            }
            EnginePage(shown);
        }

        void CheckRepo()
        {
            if (repoBusy || repoText.Trim().Length == 0) return;
            repoBusy = true; repoFailed = false;
            repoStatus = L.T("Mirando el repositorio en GitHub…", "Looking at the repository on GitHub…");
            BuildSettingsLater();
            string text = repoText, variant = Variant;
            Task.Factory.StartNew(() => Engines.Check(text, s, variant)).ContinueWith(t => w.Dispatcher.BeginInvoke(new Action(() =>
            {
                repoBusy = false;
                Engines.Found f = t.IsFaulted ? new Engines.Found { Error = t.Exception.GetBaseException().Message } : t.Result;
                repoFailed = f.Error != null;
                // (Another question is up: it is not replaced.)
                bool waits = f.Error == null && (overlayDialog.IsVisible || WelcomeShown || !overlaySettings.IsVisible || !VersionIdle());
                repoStatus = f.Error ?? (waits ? L.T("Es compatible. Pulsa otra vez el botón para añadirlo.", "It is compatible. Press the button again to add it.") : "");
                BuildSettingsLater();
                if (f.Error == null && !waits) AskAddRepo(f);
            })));
        }

        void AskAddRepo(Engines.Found f)
        {
            Ask(string.Format(L.T("¿Añadir {0}?", "Add {0}?"), f.Repo),
                (string.IsNullOrEmpty(f.About) ? "" : "«" + f.About + "»\n\n")
                + string.Format(L.T("Última versión: {0} ({1}).", "Latest version: {0} ({1})."), f.Latest, LarpVersions.Size(f.Bytes))
                + L.T("\n\n⚠ Es un programa hecho por otras personas y se ejecuta en tu PC como cualquier otro. Nosotros no lo hemos revisado: añádelo solo si confías en quien lo hace.\n\n" +
                      "Se comprueba del todo al instalarlo. Las actualizaciones automáticas quedan apagadas; puedes encenderlas después.",
                      "\n\n⚠ It is a program made by other people and it runs on your PC like any other. We have not reviewed it: add it only if you trust who makes it.\n\n" +
                      "It is fully checked when you install it. Automatic updates stay off; you can turn them on afterwards."),
                L.T("Añadir", "Add"), L.T("Cancelar", "Cancel"), () =>
                {
                    try
                    {
                        Engine e = Engines.Add(s, f.Repo);
                        customView = e.Key;
                        repoText = ""; repoFailed = false;
                        repoStatus = string.Format(L.T("{0} añadido. Elige abajo la versión que quieres instalar.", "{0} added. Choose below the version to install."), f.Repo);
                        SearchEngine(e, true);
                    }
                    catch (Exception x) { Message(L.T("No se pudo añadir", "It could not be added"), x.Message); }
                    BuildSettingsLater();
                }, null);
        }

        void AskForget(Engine e)
        {
            if (!CanChangeVersion()) return;
            Ask(string.Format(L.T("¿Quitar {0}?", "Remove {0}?"), e.Repo),
                LarpVersions.ArchiveNotice + (ShaderFolder.Changed(e.Key) ?
                    L.T("\nLa caché externa se conserva en ", "\nExternal cache kept at ") + Engines.CacheDir(e.Key) : ""),
                L.T("Quitar", "Remove"), L.T("Cancelar", "Cancel"), () =>
                {
                    if (!CanChangeVersion()) return;
                    string error = Engines.Forget(s, e);
                    if (error != null) Message(e.Name, error);
                    else { engineStates.Remove(e.Key); repoStatus = ""; customView = ""; }
                    BuildSettingsLater();
                }, null);
        }

        // ---- The versions of one engine ----------------------------------------------------------------------

        /// Its releases from GitHub: by hand (or the first time its page opens) for the list; at start, for the offer.
        void SearchEngine(Engine e, bool manual)
        {
            EngineState st = StateOf(e);
            if (st.Busy) return;
            st.Busy = true; st.Asked = true; st.Failed = false;
            if (manual) { st.Status = string.Format(L.T("Buscando versiones en {0}…", "Looking for releases in {0}…"), e.Repo); BuildSettingsLater(); }
            string variant = Variant;
            Task.Factory.StartNew(() => Engines.Catalogue(e)).ContinueWith(t => w.Dispatcher.BeginInvoke(new Action(() =>
            {
                st.Busy = false;
                if (t.IsFaulted)
                {
                    Exception x = t.Exception.GetBaseException();
                    st.Failed = manual;
                    if (x is LarpVersions.Blocked) st.List = new List<LarpVersions.Entry>();   // (none of them can be downloaded)
                    if (!manual) st.Asked = false;   // (its page asks again by itself)
                    if (manual) st.Status = x is LarpVersions.RateLimited || x is LarpVersions.Blocked ? x.Message
                        : string.Format(L.T("No se pudo consultar GitHub ({0}). Comprueba tu conexión y vuelve a intentarlo.\nDetalle: ", "GitHub ({0}) could not be reached. Check your connection and try again.\nDetails: "), e.Repo) + x.Message;
                }
                else
                {
                    st.List = t.Result;
                    st.Failed = st.List.Count == 0;
                    st.Status = st.List.Count == 0 ? string.Format(L.T("{0} no tiene versiones publicadas.", "{0} has no published versions."), e.Repo)
                        : string.Format(L.T("Lista actualizada a las {0:HH:mm}.", "List updated at {0:HH:mm}."), DateTime.Now);
                    if (!manual) { offerEngine = e; offerEntry = Engines.Newest(st.List, variant); }
                }
                BuildSettingsLater();
            })));
        }

        /// At start, with its automatic updates on: a newer stable version of the engine in use is offered once.
        void OfferEngine()
        {
            if (offerEntry == null || !w.IsActive || WelcomeShown || overlayDialog.IsVisible || overlaySetup.IsVisible || overlayCompile.IsVisible || !VersionIdle()) return;
            Engine e = offerEngine;
            LarpVersions.Entry offer = Engines.ToOffer(s, e, offerEntry, Variant);
            offerEntry = null;
            if (offer == null) return;
            Ask(string.Format(L.T("Nueva versión de {0}: {1}", "New version of {0}: {1}"), e.Name, offer.Tag),
                string.Format(L.T("Usas {0}. Se descarga de {1}, se comprueba con su SHA-256 y la que tienes se queda instalada: puedes volver a ella cuando quieras.",
                                  "You use {0}. It is downloaded from {1}, checked against its SHA-256, and the one you have stays installed: you can go back to it any time."), Engines.ActiveLabel, e.Repo)
                + "\n\n" + ShadersOnce,
                L.T("Instalar", "Install"), L.T("Ahora no", "Not now"), () => InstallEngine(e, offer),
                () => { if (dialogCheck.IsChecked == true) { s.Set("EngineSkip." + e.Key, offer.Tag); SaveQuietly(); } });
            dialogCheck.Content = L.T("Omitir esta versión (no volver a avisar de ella)", "Skip this version (do not offer it again)");
            dialogCheck.Visibility = Visibility.Visible;
        }

        /// About the shaders after a change of version, as it is: once at most, and only when the version changes how they are made.
        static string ShadersOnce
        {
            get
            {
                return L.T("Puede que los shaders se preparen otra vez, una sola vez, si esta versión cambió la forma de hacerlos. Si no cambió, se usan los que ya tienes.",
                           "The shaders may be made again, once, if this version changed how they are made. If it did not, the ones you have are used.");
            }
        }

        void EnginePage(Engine e)
        {
            EngineState st = StateOf(e);
            bool idle = VersionIdle();
            SubHeader(string.Format(L.T("VERSIONES DE {0}", "{0} VERSIONS"), e.Name.ToUpperInvariant()));
            if (!e.Custom)
                Note(L.T("Vodka es un proyecto aparte, hecho a partir de larp (skuza-oss/vodka). Puede dar más FPS según tu PC, pero es más nuevo y saca versiones muy seguido: si algo va mal, aquí mismo puedes cambiar a larp.",
                         "Vodka is a separate project made from larp (skuza-oss/vodka). It may give more FPS depending on your PC, but it is newer and releases very often: if something goes wrong, you can change to larp right here."), null);
            if (LarpVersions.Requested != LarpVersions.Active && Engines.KeyOf(LarpVersions.Requested) == e.Key)
                Note(L.T("⚠ La versión elegida ya no está (se borró o se movió su carpeta): elige otra.", "⚠ The chosen version is gone (its folder was deleted or moved): choose another."), null).Foreground = new SolidColorBrush(Orange);

            var actions = new WrapPanel { Margin = new Thickness(0, 6, 0, 0) };
            Button find = SmallButton(st.Busy ? L.T("Buscando…", "Looking…") : L.T("Buscar versiones", "Find releases"), () => SearchEngine(e, true));
            find.IsEnabled = !st.Busy;
            find.Style = (Style)w.FindResource("Primary");
            find.FontSize = 14.5; find.Padding = new Thickness(20, 10, 20, 10); find.Margin = new Thickness(0, 0, 10, 8);
            actions.Children.Add(find);
            string previous = s.Get("LarpPrevious", "");
            if (previous != LarpVersions.Active && Engines.KeyOf(LarpVersions.Active) == e.Key && Engines.KeyOf(previous) == e.Key && LarpVersions.Installed(previous))
                actions.Children.Add(Act(string.Format(L.T("Volver a la anterior ({0})", "Back to the previous one ({0})"), Game.LarpVersionIn(LarpVersions.PathFor(previous))), () => UseVersion(previous), idle));
            actions.Children.Add(Act(L.T("Ver en GitHub", "View on GitHub"), () => OpenUrl(e.Page), true));
            if (e.Custom) actions.Children.Add(Act(L.T("Quitar motor…", "Remove engine…"), () => AskForget(e), idle && Engines.Active.Key != e.Key));
            settingsBody.Children.Add(actions);
            if (st.Status.Length > 0)
            {
                TextBlock status = Note((st.Failed ? "⚠ " : "") + st.Status, null);
                if (st.Failed) status.Foreground = new SolidColorBrush(Orange);
            }
            Switch(string.Format(L.T("Actualizaciones automáticas de {0}", "Automatic {0} updates"), e.Name),
                   L.T("Al abrir el launcher busca su versión estable más nueva y te pregunta antes de instalarla. Solo mientras uses este motor.",
                       "When the launcher opens it looks for its newest stable release and asks before installing it. Only while you use this engine."),
                   Engines.Auto(s, e), v => { s.Set("EngineAuto." + e.Key, v ? "1" : "0"); SaveQuietly(); });

            if (e.Key == "vodka") { UltimateSwitch(); VintageSwitch(); }

            List<string> local = Engines.Local(e.Key);
            SubHeader(L.T("INSTALADAS", "INSTALLED"));
            if (local.Count == 0) Note(L.T("Todavía ninguna. Descarga una de la lista de abajo.", "None yet. Download one from the list below."), null);
            foreach (string id in local)
            {
                string dir = LarpVersions.PathFor(id), label = Engines.Label(id);
                bool active = id == LarpVersions.Active;
                var badges = new List<Border>();
                if (active) badges.Add(Badge(L.T("En uso", "In use"), Green));
                badges.Add(Badge(L.T("Descargada", "Downloaded"), Violet));
                var buttons = new List<Button>();
                if (!active) buttons.Add(Act(L.T("Usar", "Use"), () => UseVersion(id), idle));
                buttons.Add(Act(L.T("Abrir carpeta", "Open folder"), () => OpenFolder(dir), true));
                if (!active) buttons.Add(Act(L.T("Eliminar", "Delete"), () =>
                    Ask(L.T("¿Eliminar esta versión?", "Delete this version?"),
                        label + LarpVersions.ArchiveNotice,
                        L.T("Eliminar", "Delete"), L.T("Cancelar", "Cancel"), () => RemoveVersion(id), null), idle));
                Card(label, badges, dir, buttons, null);
            }

            // What DLSS frame generation needs, when its download was cancelled or failed at the install.
            if (hw != null && hw.IsNvidia && !Streamline.Ready && local.Any(id => Streamline.WantedBy(LarpVersions.PathFor(id))))
            {
                Note(L.T("Falta lo que necesita la generación de frames DLSS de este motor. Se descarga del GitHub de NVIDIA (unos 10 MB); sin ello funciona todo lo demás.",
                         "What this engine's DLSS frame generation needs is missing. It is downloaded from NVIDIA's GitHub (about 10 MB); everything else works without it."), null);
                settingsBody.Children.Add(new WrapPanel { Children = { Act(L.T("Descargar generación de frames", "Download frame generation"), GetStreamline, idle) } });
            }

            EngineReleases(e, st, idle);

            SubHeader(L.T("CACHÉ DE SHADERS", "SHADER CACHE"));
            if (st.CacheBytes == -1) MeasureEngine(e, st);
            Note(st.CacheBytes == -2 ? L.T("No se pudo medir la caché. Puedes borrarla igual.", "The cache could not be measured. You can clear it anyway.")
                 : st.CacheBytes < 0 ? L.T("Midiendo la caché…", "Measuring the cache…")
                 : string.Format(L.T("La de {0} ocupa {1}. Es solo suya: no se mezcla con la de otros motores.", "{0}'s takes {1}. It is its own: not mixed with other engines'."), e.Name, LarpVersions.Size(st.CacheBytes)), null);
            Note(Engines.CacheDir(e.Key), null);
            var cacheRow = new WrapPanel();
            cacheRow.Children.Add(Act(L.T("Borrar caché de shaders", "Clear shader cache"), () => AskClearEngine(e), idle && (st.CacheBytes > 0 || st.CacheBytes == -2)));
            if (e.Key == "vodka") cacheRow.Children.Add(Act(L.T("Usar shaders de otro Vodka…", "Use another Vodka's shaders…"), LookForShaders, idle && Engines.Active.Key == e.Key));
            cacheRow.Children.Add(Act(L.T("Abrir carpeta", "Open folder"), () => OpenShaders(e.Key), ShaderFolder.Changed(e.Key) || System.IO.Directory.Exists(Engines.CacheDir(e.Key))));
            settingsBody.Children.Add(cacheRow);
        }

        /// The add-on the player bought with the Ultimate Edition (Vodka's LARP_OWNED): off by default, asked when turned on.
        void UltimateSwitch()
        {
            CheckBox box = null;
            bool asking = false;
            box = Switch(L.T("Tengo la Ultimate Edition", "I own the Ultimate Edition"),
                         L.T("Solo si la compraste. Le dice a Vodka que tu cuenta tiene la mejora Ultimate, para que el juego te dé su contenido. Se aplica la próxima vez que juegues con Vodka; larp no tiene esta opción.",
                             "Only if you bought it. It tells Vodka that your account has the Ultimate upgrade, so the game gives you its content. It applies the next time you play with Vodka; larp has no such option."),
                         s.Get("VodkaUltimate", "0") == "1", v =>
                         {
                             if (asking) return;
                             if (!v) { s.Set("VodkaUltimate", "0"); SaveQuietly(); return; }
                             // (Off until it is confirmed.)
                             asking = true; box.IsChecked = false; asking = false;
                             AskUltimate(() => { s.Set("VodkaUltimate", "1"); SaveQuietly(); asking = true; box.IsChecked = true; asking = false; });
                         });
        }

        /// The Vintage Vice City Pack, as the Ultimate Edition: off by default, asked when turned on.
        void VintageSwitch()
        {
            CheckBox box = null;
            bool asking = false;
            box = Switch(L.T("Tengo el Vintage Vice City Pack", "I own the Vintage Vice City Pack"),
                         L.T("Solo si lo tienes (el regalo de la reserva). Le dice a Vodka que tu cuenta tiene ese pack, para que el juego te dé su contenido. Se aplica la próxima vez que juegues con Vodka; larp no tiene esta opción.",
                             "Only if you own it (the pre-order bonus). It tells Vodka that your account has that pack, so the game gives you its content. It applies the next time you play with Vodka; larp has no such option."),
                         s.Get("VodkaVintage", "0") == "1", v =>
                         {
                             if (asking) return;
                             if (!v) { s.Set("VodkaVintage", "0"); SaveQuietly(); return; }
                             // (Off until it is confirmed.)
                             asking = true; box.IsChecked = false; asking = false;
                             AskVintage(() => { s.Set("VodkaVintage", "1"); SaveQuietly(); asking = true; box.IsChecked = true; asking = false; });
                         });
        }

        void AskVintage(Action yes)
        {
                             Ask(L.T("¿Tienes el Vintage Vice City Pack?", "Do you own the Vintage Vice City Pack?"),
                                 L.T("Actívalo solo si de verdad tienes el Vintage Vice City Pack de Grand Theft Auto VI en tu cuenta de Xbox (venía al reservar el juego).\n\nVodka no puede comprobarlo: confía en lo que le digas. Si no lo tienes, déjalo apagado.",
                                     "Turn it on only if you really own the Vintage Vice City Pack of Grand Theft Auto VI on your Xbox account (it came with the pre-order).\n\nVodka cannot check it: it trusts what you tell it. If you do not own it, leave it off."),
                                 L.T("Sí, lo tengo", "Yes, I own it"), L.T("No lo tengo", "I do not own it"),
                                 yes, null);
                             dialogNo.Focus();
        }

        void AskUltimate(Action yes)
        {
            Ask(L.T("¿Compraste la Ultimate Edition?", "Did you buy the Ultimate Edition?"),
                L.T("Actívala solo si de verdad compraste la Ultimate Edition de Grand Theft Auto VI (o su mejora) en tu cuenta de Xbox.\n\nVodka no puede comprobar la compra: confía en lo que le digas. Si no la tienes, déjala apagada. Si quieres su contenido, cómprala en la tienda: así apoyas a quienes hicieron el juego.",
                    "Turn it on only if you really bought the Ultimate Edition of Grand Theft Auto VI (or its upgrade) on your Xbox account.\n\nVodka cannot check the purchase: it trusts what you tell it. If you do not own it, leave it off. If you want its content, buy it in the store: that supports the people who made the game."),
                L.T("Sí, la compré", "Yes, I bought it"), L.T("No la tengo", "I do not own it"), yes, null);
            dialogNo.Focus();
        }

        void EngineReleases(Engine e, EngineState st, bool idle)
        {
            if (!st.Asked && !NoPresence && !indexing) SearchEngine(e, true);   // the page opened for the first time: its list comes by itself
            if (st.List.Count == 0) return;
            SubHeader(string.Format(L.T("VERSIONES PUBLICADAS ({0})", "RELEASES ({0})"), e.Repo));
            LarpVersions.Entry newest = Engines.Newest(st.List, Variant);
            var withPackage = st.List.Where(x => Engines.Asset(x, Variant) != null).ToList();
            if (withPackage.Count == 0)
                Note(L.T("Ninguna versión publicada tiene un paquete .zip para Windows que el launcher pueda comprobar.", "No published release has a .zip package for Windows the launcher can check."), null);
            int shown = 0;
            foreach (LarpVersions.Entry row in withPackage)
            {
                if (!st.ShowAll && shown >= 6) break;
                shown++;
                LarpVersions.Entry entry = row;
                string id = Engines.IdFor(e, entry.Tag);
                bool inUse = id == LarpVersions.Active, installed = Engines.Installed(id);
                var badges = new List<Border>();
                if (newest != null && entry.Tag == newest.Tag) badges.Add(Badge(L.T("Más nueva", "Newest"), Green));
                badges.Add(entry.Preview ? Badge("Pre-release", Orange) : Badge(L.T("Estable", "Stable"), Blue));
                // (As larp's: the one played with this launcher, and each stable one newer than it once it has been out 15 minutes.)
                string ver = entry.Tag.TrimStart('v', 'V');
                if (e.Key == "vodka" && (ver == Engines.VodkaTested || NewStableOut(entry, ver, Engines.VodkaTested)))
                    badges.Add(Badge(L.T("Probada con el launcher", "Tested with the launcher"), Violet));
                if (inUse) badges.Add(Badge(L.T("En uso", "In use"), Green));
                else if (installed) badges.Add(Badge(L.T("Instalada", "Installed"), Grey));
                string sub = (entry.Published > DateTime.MinValue ? entry.Published.ToLocalTime().ToString(L.T("d MMM yyyy, HH:mm", "MMM d, yyyy, HH:mm"), new System.Globalization.CultureInfo(L.T("es-ES", "en-US"))) + " · " : "")
                             + string.Format("{0:0} MB", Engines.Asset(entry, Variant).ZipSize / 1048576.0);
                var buttons = new List<Button>();
                buttons.Add(Act(L.T("Novedades", "What's new"), () => { if (string.IsNullOrEmpty(entry.Notes)) OpenUrl(entry.Url); else ShowNotes(entry); }, true));
                if (!inUse) buttons.Add(installed ? Act(L.T("Usar", "Use"), () => UseVersion(id), idle) : Act(L.T("Descargar", "Download"), () => InstallEngine(e, entry), idle));
                Card(e.Name + " " + System.Text.RegularExpressions.Regex.Replace(entry.Tag, "^[vV](?=[0-9])", ""), badges, sub, buttons, null);
            }
            if (withPackage.Count > 6)
                settingsBody.Children.Add(new WrapPanel { Children = { Act(st.ShowAll ? L.T("Ver menos", "Show fewer") : string.Format(L.T("Ver todas ({0})", "Show all ({0})"), withPackage.Count),
                    () => { st.ShowAll = !st.ShowAll; BuildSettingsLater(); }, true) } });
        }

        /// Downloads, checks and installs a version of an engine (and, for NVIDIA cards, what its frame generation needs), then uses it.
        void InstallEngine(Engine e, LarpVersions.Entry entry)
        {
            if (!CanChangeVersion()) return;
            string variant = Variant, id = Engines.IdFor(e, entry.Tag);
            if (Engines.Installed(id)) { UseVersion(id); return; }
            Release asset = Engines.Asset(entry, variant);
            if (asset == null) { Message(e.Name + " " + entry.Tag, L.T("Esta versión no tiene paquete para Windows.", "This release has no package for Windows.")); return; }
            bool nvidia = hw != null && hw.IsNvidia;
            versionBusy = true;
            larpStop = new CancellationTokenSource();
            CancellationTokenSource stop = larpStop;
            ShowProgress(string.Format(L.T("Descargando {0}", "Downloading {0}"), e.Name), string.Format(L.T("Descargando {0} {1}…", "Downloading {0} {1}…"), e.Name, entry.Tag),
                         L.T("Se comprueba con su SHA-256 y se mira que sea compatible antes de instalarlo. Tus partidas, ajustes y el motor que usas no se tocan.",
                             "It is checked against its SHA-256 and looked at for compatibility before it is installed. Your saves, settings and the engine you use are not touched."), asset.ZipSize);
            string extra = null;
            Task.Factory.StartNew(() =>
            {
                Engines.Install(e, entry, variant, stop.Token, n => w.Dispatcher.BeginInvoke(new Action(() =>
                {
                    if (n >= 100) compilePhase.Text = L.T("Comprobando e instalando…", "Checking and installing…");
                    SetProgress(n >= 100 ? 99 : n);
                })));
                if (!nvidia || !Streamline.WantedBy(LarpVersions.PathFor(id))) return;
                w.Dispatcher.BeginInvoke(new Action(() => { compilePhase.Text = L.T("Descargando la generación de frames de NVIDIA…", "Downloading NVIDIA's frame generation…"); SetProgress(0); compileDetail.Text = ""; }));
                try { Streamline.Install(stop.Token, n => w.Dispatcher.BeginInvoke(new Action(() => SetProgress(n >= 100 ? 99 : n)))); }
                catch (Exception x) { extra = x.GetBaseException().Message; }   // the engine works without it
            })
            .ContinueWith(t => w.Dispatcher.BeginInvoke(new Action(() =>
            {
                versionBusy = false;
                larpStop = null;
                HideProgress();
                bool cancelled = stop.IsCancellationRequested;
                stop.Dispose();
                BuildSettingsLater();
                if (t.IsFaulted || cancelled) agreed = "";
                if (t.IsFaulted)
                {
                    if (!cancelled) Message(string.Format(L.T("No se pudo instalar {0} {1}", "{0} {1} could not be installed"), e.Name, entry.Tag),
                                            t.Exception.GetBaseException().Message + L.T("\n\nNo se ha cambiado nada.", "\n\nNothing was changed."));
                    return;
                }
                if (cancelled) return;
                if (extra == null) { UseVersion(id); return; }
                Ask(L.T("Falta la generación de frames de NVIDIA", "NVIDIA's frame generation is missing"),
                    string.Format(L.T("{0} se instaló bien, pero no se pudo descargar de NVIDIA lo que necesita su generación de frames DLSS. Puedes jugar sin ella.\n\nDetalle: ",
                                      "{0} was installed, but what its DLSS frame generation needs could not be downloaded from NVIDIA. You can play without it.\n\nDetails: "), e.Name) + extra,
                    L.T("Usarlo igual", "Use it anyway"), L.T("Ahora no", "Not now"), () => UseVersion(id), () => agreed = "");
            })));
        }

        void GetStreamline()
        {
            if (!CanChangeVersion()) return;
            versionBusy = true;
            larpStop = new CancellationTokenSource();
            CancellationTokenSource stop = larpStop;
            ShowProgress(L.T("Generación de frames de NVIDIA", "NVIDIA's frame generation"), L.T("Descargando del GitHub de NVIDIA…", "Downloading from NVIDIA's GitHub…"),
                         L.T("Cada archivo se comprueba con su SHA-256.", "Each file is checked against its SHA-256."), 0);
            Task.Factory.StartNew(() => Streamline.Install(stop.Token, n => w.Dispatcher.BeginInvoke(new Action(() => SetProgress(n >= 100 ? 99 : n)))))
            .ContinueWith(t => w.Dispatcher.BeginInvoke(new Action(() =>
            {
                versionBusy = false;
                larpStop = null;
                HideProgress();
                bool cancelled = stop.IsCancellationRequested;
                stop.Dispose();
                BuildSettingsLater();
                if (t.IsFaulted && !cancelled) Message(L.T("No se pudo descargar", "It could not be downloaded"), t.Exception.GetBaseException().Message);
                else if (!t.IsFaulted) Message(L.T("Generación de frames lista", "Frame generation ready"), L.T("Actívala dentro del juego con F10.", "Turn it on in the game with F10."));
            })));
        }

        /// Before another engine is used for the first time in a row: what changes and what does not.
        void AskEngine(string id, Action yes)
        {
            Engine e = Engines.ByKey(Engines.KeyOf(id)) ?? Engines.Larp;
            string text = L.T("• Tus partidas son las mismas. Antes de jugar se guarda una copia, que puedes restaurar en Ajustes > Carpetas y ayuda.\n" +
                              "• Cada motor tiene sus propios ajustes de F10 y sus shaders. La primera vez los prepara, así que tarda más en cargar.\n",
                              "• Your saves are the same. A copy is kept before you play, and you can restore it in Settings > Folders and help.\n" +
                              "• Each engine has its own F10 settings and shaders. The first time it makes them, so it takes longer to load.\n");
            if (!e.IsLarp && hw != null && hw.IsNvidia)
                text += L.T("• Los motores como este añaden solos su programa a un perfil del driver de NVIDIA, para reservar más memoria para shaders (evita cierres). Solo afecta a ese programa.\n",
                            "• Engines like this one add their own program to a profile of the NVIDIA driver by themselves, to set aside more memory for shaders (it avoids crashes). It only affects that program.\n");
            text += L.T("• Puedes volver cuando quieras con un clic.", "• You can go back any time with one click.");
            Ask(string.Format(L.T("¿Jugar con {0}?", "Play with {0}?"), Engines.Label(id)), text, L.T("Usar", "Use"), L.T("Cancelar", "Cancel"), yes, null);
        }

        // ---- Its shader cache ------------------------------------------------------------------------------

        /// The game or "make shaders" ended: the sizes shown are measured again.
        void ForgetCacheSizes()
        {
            foreach (EngineState st in engineStates.Values) st.CacheBytes = -1;
            cacheGen++; cacheBytes = -1;
            if (overlaySettings.IsVisible) BuildSettingsLater();
        }

        void MeasureEngine(Engine e, EngineState st)
        {
            if (st.Measuring) return;
            st.Measuring = true;
            string dir = Engines.CacheDir(e.Key);
            Task.Factory.StartNew(() => LarpVersions.ShaderCacheSize(dir)).ContinueWith(t => w.Dispatcher.BeginInvoke(new Action(() =>
            {
                st.Measuring = false;
                st.CacheBytes = dir != Engines.CacheDir(e.Key) ? -1 : t.IsFaulted ? -2 : t.Result;
                BuildSettingsLater();
            })));
        }

        void AskClearEngine(Engine e)
        {
            if (!CanChangeVersion()) return;
            Ask(string.Format(L.T("¿Borrar la caché de shaders de {0}?", "Clear {0}'s shader cache?"), e.Name),
                L.T("Solo la de este motor. Tus partidas y ajustes no se tocan. La próxima vez que juegues con él, los shaders se preparan de nuevo.",
                    "Only this engine's. Your saves and settings are not touched. The next time you play with it, the shaders are made again."),
                L.T("Borrar caché", "Clear cache"), L.T("Cancelar", "Cancel"), () =>
                {
                    if (!CanChangeVersion() || !ShaderReady(e.Key, () => AskClearEngine(e))) return;
                    cacheBusy = true;
                    BuildSettingsLater();
                    Task.Factory.StartNew(() => LarpVersions.ClearShaderCache(Engines.CacheDir(e.Key))).ContinueWith(t => w.Dispatcher.BeginInvoke(new Action(() =>
                    {
                        cacheBusy = false;
                        StateOf(e).CacheBytes = -1;
                        Refresh();
                        BuildSettingsLater();
                        if (t.IsFaulted) Message(L.T("No se pudo borrar la caché", "The cache could not be cleared"), t.Exception.GetBaseException().Message);
                        else Message(L.T("Caché de shaders borrada", "Shader cache cleared"), string.Format(L.T("Liberado: {0}.", "Freed: {0}."), LarpVersions.Size(t.Result.Freed)));
                    })));
                }, null);
        }
    }
}
