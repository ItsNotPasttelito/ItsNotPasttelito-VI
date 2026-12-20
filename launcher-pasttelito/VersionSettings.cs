// ItsNotPasttelito VI - Settings > larp versions: the version in use, larp's releases (larp-more-better/larp-more-better) to
// download, the installed ones (the included one of 1.0.15 and earlier, downloaded, custom folders), going back, and the shader cache.
// The work itself (catalogue, install, choosing, deleting, the cache) is LarpVersions'; the console's
// --lv commands (Program.cs) call the same.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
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
        List<LarpVersions.Entry> catalogue = new List<LarpVersions.Entry>();
        LarpVersions.Entry latestLarp;
        bool catalogueBusy, manualPending, autoPrompt, versionBusy, cacheBusy, catalogueFailed;
        string catalogueStatus = "";
        long cacheBytes = -1;        // the shader cache's size, -1: not measured yet
        bool showAllReleases;
        CancellationTokenSource larpStop; // a larp or mod menu download in the progress screen

        string Variant { get { return LarpVersions.VariantFor(s, hw); } }

        bool VersionIdle()
        {
            return !running && !compiling && !updating && !versionBusy && !cacheBusy && !Migration.Busy && !Game.AnyGameRunning();
        }

        /// The releases of larp: the newest stable one only (at start, for the automatic offer), or all (by hand).
        void SearchLarp(bool manual)
        {
            if (catalogueBusy) { manualPending |= manual; return; }
            catalogueBusy = true;
            catalogueFailed = false;
            if (manual) { catalogueStatus = L.T("Buscando versiones en larp-more-better/larp-more-better…", "Looking for releases in larp-more-better/larp-more-better…"); BuildSettingsLater(); }
            string variant = Variant;
            Task.Factory.StartNew(() =>
            {
                LarpVersions.Entry latest = null;
                // By hand the list matters more than the recommended one: a failed "latest" does not stop it.
                try { latest = LarpVersions.Latest(manual); }
                catch (Exception) { if (!manual) throw; }
                var list = manual ? LarpVersions.Catalogue(variant) : null;
                return Tuple.Create(latest, list);
            }).ContinueWith(t => w.Dispatcher.BeginInvoke(new Action(() =>
            {
                catalogueBusy = false;
                if (t.IsFaulted)
                {
                    if (manual) SearchDone(null, t.Exception.GetBaseException());
                }
                else
                {
                    latestLarp = t.Result.Item1;
                    if (manual) SearchDone(t.Result.Item2, null);
                    autoPrompt = !manual;
                }
                if (manualPending && !manual) { manualPending = false; SearchLarp(true); }
                else { manualPending = false; BuildSettingsLater(); }
            })));
        }

        /// The message under the buttons after a search by hand: never nothing (the list, what was not checked, or why it failed).
        void SearchDone(List<LarpVersions.Entry> list, Exception error)
        {
            if (error != null)
            {
                catalogueFailed = true;
                if (error is LarpVersions.Blocked) { catalogue = new List<LarpVersions.Entry>(); latestLarp = null; }   // (none of them can be downloaded)
                catalogueStatus = error is LarpVersions.RateLimited || error is LarpVersions.Blocked ? error.Message
                    : L.T("No se pudo consultar GitHub (larp-more-better/larp-more-better). Comprueba tu conexión a internet y vuelve a intentarlo.\nDetalle: ",
                          "GitHub (larp-more-better/larp-more-better) could not be reached. Check your internet connection and try again.\nDetails: ") + error.Message;
                return;
            }
            catalogue = list ?? new List<LarpVersions.Entry>();
            catalogueSummary = LarpVersions.Last;
            var sum = catalogueSummary;
            bool limited = sum.LimitedUntil != DateTime.MinValue;
            if (catalogue.Count == 0)
            {
                catalogueFailed = true;
                catalogueStatus = L.T("larp-more-better/larp-more-better no tiene ahora mismo ninguna versión de larp publicada.", "larp-more-better/larp-more-better has no larp release published right now.");
                return;
            }
            catalogueFailed = limited;
            catalogueStatus = limited
                ? string.Format(L.T("GitHub permite 60 consultas por hora sin cuenta y ya se han usado: se muestra lo último guardado. Vuelve a buscar después de las {0:HH:mm} para ponerlo al día.",
                                    "GitHub allows 60 queries an hour without an account and they are used up: what was last kept is shown. Search again after {0:HH:mm} to bring it up to date."), sum.LimitedUntil)
                : string.Format(L.T("Lista actualizada a las {0:HH:mm}.", "List updated at {0:HH:mm}."), sum.At);
            if (sum.ListEmpty)
                catalogueStatus += L.T(" GitHub no muestra ahora la lista de releases de larp, así que se han buscado por sus etiquetas de versión.",
                                       " GitHub does not show larp's list of releases right now, so they were looked up by their version tags.");
            if (sum.Pending > 0)
                catalogueStatus += string.Format(L.T(" Faltan {0} versiones antiguas por consultar: vuelve a pulsar Buscar versiones para verlas.",
                                                     " {0} older releases are still to be looked up: press Find releases again to see them."), sum.Pending);
        }

        LarpVersions.Summary catalogueSummary = new LarpVersions.Summary();

        static void OpenUrl(string url)
        {
            try { Process.Start(url); } catch (Exception) { }
        }

        /// At start, with automatic updates on: a newer stable larp than the one in use, not skipped, is offered once.
        void OfferLarp()
        {
            if (!autoPrompt || !w.IsActive || WelcomeShown || overlayDialog.IsVisible || overlaySetup.IsVisible ||
                overlayCompile.IsVisible || !VersionIdle()) return;
            autoPrompt = false;
            LarpVersions.Entry offer = LarpVersions.ToOffer(s, latestLarp, Variant);
            if (offer == null) return;
            bool sameVersion = offer.Tag.TrimStart('v', 'V') == Game.LarpVersion;
            bool included = LarpVersions.IsBundledRelease(offer, Variant);
            bool earlier = LarpVersions.Earlier(Game.LarpDir);
            Ask(string.Format(sameVersion ? L.T("larp {0} para tu gráfica (recomendado)", "larp {0} for your card (recommended)")
                                          : L.T("Nuevo larp {0} (recomendado)", "New larp {0} (recommended)"), offer.Tag),
                string.Format((sameVersion ? string.Format(L.T("Usas el paquete de larp para {0}, pero tu gráfica es {1}: larp publica uno hecho para ella. ", "You use larp's package for {0}, but your card is {1}: larp publishes one made for it. "),
                                                           LarpVersions.ActiveVariant == "amd" ? "AMD" : "NVIDIA", Variant == "amd" ? "AMD" : "NVIDIA") : "")
                            + (sameVersion ? "" : earlier ? L.T("larp se descarga ahora de otro proyecto, larp-more-better, que empieza su propia numeración. El que usas ({0}) ya no recibe versiones nuevas. ", "larp now comes from another project, larp-more-better, which has its own numbering. The one you use ({0}) gets no more versions. ")
                                : L.T("Hay una versión estable más nueva de larp que la que usas ({0}). ", "There is a stable larp newer than the one you use ({0}). "))
                            + (included
                                ? L.T("Ya viene incluida con el launcher: no se descarga nada, solo se cambia a ella. La que usas se queda instalada: puedes volver a ella cuando quieras.",
                                      "It comes with the launcher: nothing is downloaded, it is only switched to. The one you use stays installed: you can go back to it any time.")
                                : L.T("Se descarga de larp-more-better/larp-more-better, se comprueba con su SHA-256 y la que tienes se queda instalada: puedes volver a ella cuando quieras.",
                                      "It is downloaded from larp-more-better/larp-more-better, checked against its SHA-256, and the one you have stays installed: you can go back to it any time."))
                            + "\n\n" + ShadersOnce + L.T(" Tus partidas y ajustes no se tocan.", " Your saves and settings are not touched."),
                              Game.LarpVersion),
                included ? L.T("Usar", "Use") : L.T("Instalar", "Install"), L.T("Ahora no", "Not now"),
                () => InstallLarp(offer),
                () => { if (dialogCheck.IsChecked == true) { LarpVersions.Skip(s, offer.Tag); SaveQuietly(); } });
            dialogCheck.Content = L.T("Omitir esta versión (no volver a avisar de ella)", "Skip this version (do not offer it again)");
            dialogCheck.Visibility = Visibility.Visible;
        }

        bool CanChangeVersion()
        {
            if (VersionIdle()) return true;
            Message(L.T("Ahora no se puede", "Not right now"),
                    L.T("Espera a que se cierren el juego y la compilación de shaders, y a que termine la descarga o actualización en curso.",
                        "Wait for the game and the shader making to close, and for the download or update going on to end."));
            return false;
        }

        /// The progress screen (the one of the launcher's update), for a download that can be cancelled.
        void ShowProgress(string title, string phase, string note, long bytes)
        {
            if (overlaySettings.Visibility == Visibility.Visible) SaveQuietly();   // (as when it is closed: what was changed there is kept)
            overlaySettings.Visibility = Visibility.Collapsed;
            overlayCompile.Visibility = Visibility.Visible;
            compileTitle.Text = title;
            compilePhase.Text = phase;
            compileNote.Text = note;
            compileBar.Value = 0; compilePercent.Text = "0 %";
            compileDetail.Text = bytes > 0 ? string.Format("{0:0.0} MB", bytes / 1048576.0) : "";
            btnCompileCancel.IsEnabled = true;
            btnCompileLog.Visibility = Visibility.Collapsed;
        }

        void HideProgress()
        {
            overlayCompile.Visibility = Visibility.Collapsed;
            btnCompileLog.Visibility = Visibility.Visible;
            btnCompileCancel.IsEnabled = true;
            Texts();
        }

        void SetProgress(int percent)
        {
            compileBar.Value = Math.Max(0, Math.Min(100, percent)) * 10;
            compilePercent.Text = Math.Max(0, Math.Min(100, percent)) + " %";
        }

        /// Downloads, checks and installs a release, then uses it.
        void InstallLarp(LarpVersions.Entry entry)
        {
            if (!CanChangeVersion()) return;
            string variant = Variant, id = LarpVersions.IdFor(entry, variant);
            if (LarpVersions.Installed(id)) { UseVersion(id); return; }
            // The one that comes with the launcher: no download.
            if (LarpVersions.IsBundledRelease(entry, variant)) { UseVersion("bundled"); return; }
            Release asset = entry.Asset(variant);
            if (asset == null)
            {
                Message("larp " + entry.Tag, L.T("Esta versión no tiene paquete para tu gráfica.", "This release has no package for your card."));
                return;
            }
            versionBusy = true;
            larpStop = new CancellationTokenSource();
            CancellationTokenSource stop = larpStop;
            ShowProgress(L.T("Descargando larp", "Downloading larp"), string.Format(L.T("Descargando larp {0}…", "Downloading larp {0}…"), entry.Tag),
                         L.T("Se comprueba con su SHA-256 antes de instalarlo. Tus partidas, ajustes y la versión que usas no se tocan.",
                             "It is checked against its SHA-256 before it is installed. Your saves, settings and the version you use are not touched."),
                         asset.ZipSize);
            Task.Factory.StartNew(() => LarpVersions.Install(entry, variant, stop.Token,
                n => w.Dispatcher.BeginInvoke(new Action(() =>
                {
                    if (n >= 100) compilePhase.Text = L.T("Comprobando e instalando…", "Checking and installing…");
                    SetProgress(n >= 100 ? 99 : n);
                }))))
                .ContinueWith(t => w.Dispatcher.BeginInvoke(new Action(() =>
                {
                    versionBusy = false;
                    larpStop = null;
                    HideProgress();
                    bool cancelled = stop.IsCancellationRequested;
                    stop.Dispose();
                    if (t.IsFaulted && !cancelled)
                        Message(L.T("No se pudo instalar larp ", "larp could not be installed: ") + entry.Tag,
                                t.Exception.GetBaseException().Message + L.T("\n\nNo se ha cambiado nada.", "\n\nNothing was changed."));
                    else if (!t.IsFaulted && !cancelled) UseVersion(id);
                    BuildSettingsLater();
                })));
        }

        void UseVersion(string id)
        {
            if (!CanChangeVersion()) return;
            if (Engines.KeyOf(id) != Engines.KeyOf(LarpVersions.Active) && LarpVersions.Installed(id) && agreed != id) AskEngine(id, () => UseNow(id));
            else UseNow(id);
        }

        string agreed = "";   // the version the player already said yes to (Vodka's offer): not asked twice

        void UseNow(string id)
        {
            agreed = "";
            if (!CanChangeVersion()) return;
            string error = LarpVersions.Use(s, id);
            if (error != null) { Message("larp", error); return; }
            if (Engines.Active.Key == "vodka" && s.Get(VodkaAnswer, "") != "yes") { s.Set(VodkaAnswer, "yes"); SaveQuietly(); }   // (not offered again)
            shaderImportTried.Clear();
            cacheGen++; cacheBytes = -1;   // (another version may have a cache of its own)
            LarpOptions.Warm();
            Refresh();
            BuildSettingsLater();
            engineView = "";
            Message(string.Format(L.T("Ahora usas {0}", "You now use {0}"), Engines.ActiveLabel),
                    (ShaderFolder.ActiveKey != "larp" && !Directory.Exists(Path.Combine(s.CacheDir, "pipelines"))
                        ? L.T("La primera vez que juegues se preparan sus shaders: puede tardar unos 20 minutos o más. Después carga rápido.",
                              "The first time you play its shaders are made: that may take 20 minutes or more. After that it loads fast.")
                        : ShadersOnce) + L.T(" Tus partidas son las mismas.", " Your saves are the same."),
                    () => { if (ShaderFolder.ActiveKey != "larp") OfferShaderImport(() => { }); });
        }

        void AddCustom()
        {
            if (!CanChangeVersion()) return;
            Ask(L.T("Añadir versión personalizada", "Add a custom version"),
                L.T("Elige la carpeta de larp que sacaste al descomprimir su .zip (la que lo tiene todo dentro: bin, mods, README…). También vale la carpeta que la contiene o su carpeta bin.\n\n" +
                    "Si lo prefieres, elige directamente su archivo larp.exe.\n\nEl launcher la usa donde está, sin copiarla ni cambiarla.",
                    "Choose the larp folder you got when you unzipped its .zip (the one with everything inside: bin, mods, README…). The folder holding it or its bin folder work too.\n\n" +
                    "If you prefer, choose its larp.exe file directly.\n\nThe launcher uses it where it is, without copying or changing it."),
                L.T("Elegir carpeta…", "Choose folder…"), L.T("Cancelar", "Cancel"), () => PickCustom(false), null);
            var extra = DialogExtra();
            Button exe = SmallButton(L.T("Elegir el archivo larp.exe…", "Choose the larp.exe file…"), () => { CloseDialog(false); PickCustom(true); });
            exe.HorizontalAlignment = HorizontalAlignment.Left;
            exe.Padding = new Thickness(14, 6, 14, 6);
            extra.Children.Add(exe);
        }

        static string Downloads
        {
            get
            {
                string d = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
                return Directory.Exists(d) ? d : Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
            }
        }

        /// Windows' large picker: a folder (IFileOpenDialog, FolderPicker.cs) or larp.exe; then LarpVersions.AddCustom checks it.
        void PickCustom(bool file)
        {
            if (!CanChangeVersion()) return;
            string start = s.Get("LarpCustomPicked", "");
            if (!Directory.Exists(start)) start = Downloads;
            string chosen;
            try
            {
                if (file)
                {
                    var d = new Microsoft.Win32.OpenFileDialog
                    {
                        Title = L.T("Elige larp.exe", "Choose larp.exe"), Filter = "larp (larp.exe)|larp.exe", CheckFileExists = true,
                        InitialDirectory = start, Multiselect = false, DereferenceLinks = true
                    };
                    chosen = d.ShowDialog(w) == true ? d.FileName : null;
                }
                else chosen = FolderPicker.Pick(new System.Windows.Interop.WindowInteropHelper(w).Handle,
                                                L.T("Elige la carpeta de larp", "Choose the larp folder"), L.T("Elegir carpeta", "Choose folder"), start);
            }
            catch (Exception e)
            {
                Message(L.T("No se pudo abrir el selector", "The picker could not be opened"), e.Message);
                return;
            }
            if (chosen == null) return;
            try
            {
                string parent = File.Exists(chosen) ? Path.GetDirectoryName(chosen) : chosen;
                if (!string.IsNullOrEmpty(parent)) { s.Set("LarpCustomPicked", Path.GetDirectoryName(parent) ?? parent); }
            }
            catch (Exception) { }
            var before = new HashSet<string>(LarpVersions.Local());
            string error = LarpVersions.AddCustom(s, chosen);
            if (error != null) Message(file ? L.T("Archivo no válido", "Not a valid file") : L.T("Carpeta no válida", "Not a valid folder"), error);
            else Message(L.T("Versión personalizada añadida", "Custom version added"),
                         string.Format(L.T("larp {0} está en la lista de instaladas. Pulsa Usar en su tarjeta para jugar con ella.", "larp {0} is in the installed list. Press Use on its card to play with it."),
                                       VersionOf(LarpVersions.Local().FirstOrDefault(x => !before.Contains(x)))));
            BuildSettingsLater();
        }

        static string VersionOf(string id)
        {
            string v = id == null ? "" : Game.LarpVersionIn(LarpVersions.PathFor(id));
            return v.Length > 0 ? v : L.T("(versión desconocida)", "(unknown version)");
        }

        bool removingCache;
        async void RemoveVersion(string id)
        {
            if (!CanChangeVersion()) return;
            string error;
            if (id.StartsWith("custom:") && ShaderFolder.KeyOf(id) != "larp")
            {
                removingCache = versionBusy = true;
                ShowProgress(L.T("Quitando versión", "Removing version"), L.T("Archivando shaders…", "Archiving shaders…"), LarpVersions.PathFor(id), 0);
                btnCompileCancel.IsEnabled = false;
                compileBar.IsIndeterminate = true;
                compilePercent.Text = "";
                try { error = await LarpVersions.RemoveAsync(s, id, true); }
                catch (Exception e) { error = e.Message; }
                finally
                {
                    removingCache = versionBusy = false;
                    compileBar.IsIndeterminate = false;
                    HideProgress();
                    overlaySettings.Visibility = Visibility.Visible;
                }
                ForgetCacheSizes();
            }
            else error = LarpVersions.Remove(s, id);
            if (error != null) Message("larp", error);
            BuildSettingsLater();
        }

        static void OpenFolder(string dir)
        {
            try { if (Directory.Exists(dir)) Process.Start("explorer.exe", "\"" + dir + "\""); }
            catch (Exception) { }
        }

        bool measuring;
        int cacheGen;    // a clear makes earlier measures stale

        void MeasureCache()
        {
            if (cacheBusy || measuring) return;
            measuring = true;
            int gen = cacheGen;
            string dir = Engines.CacheDir(ShaderFolder.LarpKey);
            Task.Factory.StartNew(() => LarpVersions.ShaderCacheSize(dir)).ContinueWith(t => w.Dispatcher.BeginInvoke(new Action(() =>
            {
                measuring = false;
                if (gen != cacheGen) { BuildSettingsLater(); return; }   // (another folder, or another content, by now: measured again)
                long v = t.IsFaulted ? -2 : t.Result;   // -2: could not be measured
                if (v != cacheBytes) { cacheBytes = v; BuildSettingsLater(); }
            })));
        }

        void AskClearCache()
        {
            if (!CanChangeVersion()) return;
            Ask(L.T("¿Borrar la caché de shaders?", "Clear the shader cache?"),
                L.T("Se borran los shaders traducidos y los compilados de la versión de larp que usas y de las que comparten su caché.\n\n" +
                    "• Se conserva la lista de lo que usa el juego: con Compilar shaders se rehace todo antes de jugar.\n" +
                    "• Tus partidas y ajustes no se tocan.\n" +
                    "• La próxima vez los shaders se vuelven a compilar (puede tardar entre 10 y 30 min).\n\n" +
                    "Úsalo para liberar espacio o si los gráficos van mal después de cambiar de versión.",
                    "The translated and the made shaders of the larp version you use, and of those that share its cache, are deleted.\n\n" +
                    "• The list of what the game uses is kept: Make shaders makes everything again before you play.\n" +
                    "• Your saves and settings are not touched.\n" +
                    "• Next time the shaders are made again (it can take 10 to 30 min).\n\n" +
                    "Use it to free space, or if the graphics look wrong after changing versions."),
                L.T("Borrar caché", "Clear cache"), L.T("Cancelar", "Cancel"), ClearCache, null);
        }

        void ClearCache()
        {
            if (!CanChangeVersion() || !ShaderReady(ShaderFolder.LarpKey, AskClearCache)) return;
            cacheBusy = true;
            cacheGen++;
            BuildSettingsLater();
            string dir = Engines.CacheDir(ShaderFolder.LarpKey);
            Task.Factory.StartNew(() => LarpVersions.ClearShaderCache(dir)).ContinueWith(t => w.Dispatcher.BeginInvoke(new Action(() =>
            {
                cacheBusy = false;
                cacheGen++;
                cacheBytes = -1;
                Refresh();
                BuildSettingsLater();
                if (t.IsFaulted) Message(L.T("No se pudo borrar la caché", "The cache could not be cleared"), t.Exception.GetBaseException().Message);
                else
                {
                    var r = t.Result;
                    Message(L.T("Caché de shaders borrada", "Shader cache cleared"),
                            string.Format(L.T("Liberado: {0}.", "Freed: {0}."), LarpVersions.Size(r.Freed))
                            + (r.Failed > 0 ? string.Format(L.T("\n{0} archivos no se pudieron borrar (en uso): se quedan.", "\n{0} files could not be deleted (in use): they stay."), r.Failed) : "")
                            + L.T("\n\nPulsa Compilar shaders antes de jugar para tenerlos listos.", "\n\nPress Make shaders before you play to have them ready."));
                }
            })));
        }

        // ---- The section --------------------------------------------------------------------------------

        /// A stable release (not a test build) newer than `tested` (larp: LarpVersions.Tested; Vodka: Engines.VodkaTested), out for 15 minutes or more.
        static bool NewStableOut(LarpVersions.Entry e, string ver, string tested)
        {
            if (e == null || e.Preview || e.TagOnly || e.Published == DateTime.MinValue) return false;
            if (DateTime.UtcNow - e.Published < TimeSpan.FromMinutes(15)) return false;
            System.Version a, b;
            return System.Version.TryParse(ver ?? "", out a) && System.Version.TryParse(tested ?? "", out b) && a > b;
        }

        Border Badge(string text, Color color)
        {
            return new Border
            {
                CornerRadius = new CornerRadius(8), Padding = new Thickness(7, 1, 7, 2), Margin = new Thickness(0, 0, 6, 0),
                Background = new SolidColorBrush(Color.FromArgb(0x33, color.R, color.G, color.B)),
                BorderBrush = new SolidColorBrush(color), BorderThickness = new Thickness(1), VerticalAlignment = VerticalAlignment.Center,
                Child = new TextBlock { Text = text, FontSize = 11, FontWeight = FontWeights.SemiBold, Foreground = new SolidColorBrush(color),
                                        FontFamily = new FontFamily("Segoe UI, Segoe Fluent Icons, Segoe MDL2 Assets") }
            };
        }

        /// The package's platform: "Windows · NVIDIA" (green), "Windows · AMD" (red), or "Windows" alone.
        /// The card a version's package is for ("both": larp-more-better's only one).
        static string CardOf(string id)
        {
            return id == "bundled" ? "nvidia" : !id.StartsWith("dl:") ? "" : !LarpVersions.Earlier(LarpVersions.PathFor(id)) ? "both" : id.EndsWith("-amd") ? "amd" : "nvidia";
        }

        Border Platform(string variant)
        {
            if (variant == "nvidia") return Badge("  Windows · NVIDIA", Color.FromRgb(0x8E, 0xD1, 0x2B));
            if (variant == "amd") return Badge("  Windows · AMD", Color.FromRgb(0xFF, 0x6B, 0x6B));
            if (variant == "both") return Badge("  Windows · NVIDIA / AMD", Color.FromRgb(0x8E, 0xD1, 0x2B));
            return Badge("  Windows", Grey);
        }

        static readonly Color Green = Color.FromRgb(0x5E, 0xD6, 0x8A), Orange = Color.FromRgb(0xF2, 0xA6, 0x3B),
                              Blue = Color.FromRgb(0x6F, 0xB6, 0xFF), Violet = Color.FromRgb(0xC8, 0x9B, 0xFF), Grey = Color.FromRgb(0xA0, 0x96, 0xB8);

        /// A version's card: title and badges, a line under it, buttons on the right.
        Border Card(string title, IEnumerable<Border> badges, string sub, IEnumerable<Button> buttons, Panel into)
        {
            var g = new Grid();
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            var left = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 10, 0) };
            var top = new WrapPanel();
            top.Children.Add(new TextBlock { Text = title, FontSize = 15, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 10, 2), VerticalAlignment = VerticalAlignment.Center });
            foreach (Border b in badges) top.Children.Add(b);
            left.Children.Add(top);
            if (!string.IsNullOrEmpty(sub))
            {
                var t = new TextBlock { Text = sub, TextTrimming = TextTrimming.CharacterEllipsis, ToolTip = sub, Margin = new Thickness(0, 2, 0, 0) };
                t.Style = (Style)w.FindResource("Note");
                t.TextWrapping = TextWrapping.NoWrap;
                left.Children.Add(t);
            }
            g.Children.Add(left);
            var right = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            foreach (Button b in buttons) { b.Margin = new Thickness(6, 0, 0, 0); right.Children.Add(b); }
            Grid.SetColumn(right, 1);
            g.Children.Add(right);
            var card = new Border
            {
                Child = g, CornerRadius = new CornerRadius(10), Padding = new Thickness(14, 10, 12, 10), Margin = new Thickness(0, 0, 0, 8),
                Background = new SolidColorBrush(Color.FromArgb(0x22, 0xFF, 0xFF, 0xFF)), BorderThickness = new Thickness(1),
                BorderBrush = (Brush)w.FindResource("Line")
            };
            (into ?? settingsBody).Children.Add(card);
            return card;
        }

        Button Act(string text, Action click, bool enabled)
        {
            Button b = SmallButton(text, click);
            b.Padding = new Thickness(12, 5, 12, 5);
            b.IsEnabled = enabled;
            return b;
        }

        TextBlock SubHeader(string text)
        {
            var t = new TextBlock { Text = text, Margin = new Thickness(0, 10, 0, 6) };
            t.Style = (Style)w.FindResource("Label");
            settingsBody.Children.Add(t);
            return t;
        }

        bool larpAsked;

        void VersionSettings()
        {
            bool idle = VersionIdle();
            // Nothing to play with yet: its releases are looked up without asking for it.
            if (!Game.HasLarp && !larpAsked && !indexing && catalogue.Count == 0) { larpAsked = true; SearchLarp(true); }
            Note(L.T("Puedes instalar las versiones nuevas de larp sin esperar a una actualización del launcher, volver a una anterior o usar una tuya. Cada carpeta que añadas tendrá sus propios shaders. Tus partidas y ajustes se conservan.",
                     "You can install larp's new releases without waiting for a launcher update, go back to an earlier one, or use your own. Each folder you add will have its own shaders. Your saves and settings are kept."), null);
            if (LarpVersions.Requested != LarpVersions.Active)
                Note(L.T("⚠ La versión elegida ya no está (se borró o se movió su carpeta): elige otra.",
                         "⚠ The chosen version is gone (its folder was deleted or moved): choose another."), null).Foreground = new SolidColorBrush(Orange);

            // First what is done most: look for releases, add one of your own.
            var actions = new WrapPanel { Margin = new Thickness(0, 6, 0, 0) };
            // The two main actions of the page, a little bigger than the cards' buttons; finding releases in the accent.
            Button find = SmallButton(catalogueBusy ? L.T("Buscando…", "Looking…") : L.T("Buscar versiones", "Find releases"), () => SearchLarp(true));
            find.IsEnabled = !catalogueBusy;
            find.Style = (Style)w.FindResource("Primary");
            Button addOwn = SmallButton(L.T("Añadir versión personalizada…", "Add a custom version…"), AddCustom);
            addOwn.IsEnabled = idle;
            foreach (Button b in new[] { find, addOwn }) { b.FontSize = 14.5; b.Padding = new Thickness(20, 10, 20, 10); b.Margin = new Thickness(0, 0, 10, 8); }
            actions.Children.Add(find);
            actions.Children.Add(addOwn);
            string previous = s.Get("LarpPrevious", "");
            if (previous != LarpVersions.Active && Engines.Active.IsLarp && !Engines.IsId(previous) && LarpVersions.Installed(previous))
                actions.Children.Add(Act(string.Format(L.T("Volver a la anterior ({0})", "Back to the previous one ({0})"), Game.LarpVersionIn(LarpVersions.PathFor(previous))),
                                         () => UseVersion(previous), idle));
            settingsBody.Children.Add(actions);
            Note(L.T("Versión personalizada: un larp que ya tengas descargado (por ejemplo una versión de prueba o una modificada). Descomprime su .zip y elige la carpeta que sale (la que lo tiene todo dentro). El launcher la usa en su sitio, sin copiarla ni cambiarla.",
                     "Custom version: a larp you already downloaded (a test build or a modified one, for example). Unzip it and choose the folder that comes out (the one with everything inside). The launcher uses it where it is, without copying or changing it."), null);
            if (catalogueStatus.Length > 0)
            {
                TextBlock status = Note((catalogueFailed ? "⚠ " : "") + catalogueStatus, null);
                if (catalogueFailed) status.Foreground = new SolidColorBrush(Orange);
            }

            Switch(L.T("Actualizaciones automáticas de larp", "Automatic larp updates"),
                   L.T("Al abrir el launcher busca la versión estable recomendada y te pregunta antes de instalarla. Nunca instala pre-releases.",
                       "When the launcher opens it looks for the recommended stable release and asks before installing it. It never installs pre-releases."),
                   s.Get("LarpAutoUpdates", "1") != "0", v => { s.Set("LarpAutoUpdates", v ? "1" : "0"); SaveQuietly(); });
            Choice(L.T("Paquete para la gráfica", "Package for the card"), "larpVariant", new[] {
                new[] { "auto", "Automático (" + (Variant == "amd" ? "AMD" : Variant == "nvidia" ? "NVIDIA" : "?") + ")", "Automatic (" + (Variant == "amd" ? "AMD" : Variant == "nvidia" ? "NVIDIA" : "?") + ")" },
                new[] { "nvidia", "NVIDIA", "NVIDIA" }, new[] { "amd", "AMD", "AMD" } }, LarpVersions.VariantChoice(s),
                v => { s.Set("LarpVariant", v); SaveQuietly(); BuildSettingsLater(); }).Children.OfType<RadioButton>().ToList()
                .ForEach(rb => { rb.FontSize = 13; rb.Padding = new Thickness(12, 5, 12, 5); });
            Note(string.Format(L.T("Automático detecta tu gráfica ({0}). Cuenta para los motores con un paquete por gráfica; larp-more-better solo tiene uno.",
                                   "Automatic detects your card ({0}). It counts for engines with a package for each card; larp-more-better has only one."), hw.GpuName), null);


            // Installed.
            SubHeader(L.T("INSTALADAS", "INSTALLED"));
            string tested = LarpVersions.Tested;
            if (!LarpVersions.Local().Any()) Note(L.T("Ninguna todavía. Descarga una de la lista de abajo.", "None yet. Download one from the list below."), null);
            foreach (string id in LarpVersions.Local().ToList())
            {
                string dir = LarpVersions.PathFor(id), ver = Game.LarpVersionIn(dir);
                bool active = id == LarpVersions.Active, there = LarpVersions.HasExe(dir);
                var badges = new List<Border>();
                if (active) badges.Add(Badge(L.T("En uso", "In use"), Green));
                badges.Add(id == "bundled" ? Badge(L.T("Incluida", "Included"), Blue)
                         : id.StartsWith("dl:") ? Badge(L.T("Descargada", "Downloaded"), Violet) : Badge(L.T("Personalizada", "Custom"), Orange));
                badges.Add(Platform(CardOf(id)));
                if (!there) badges.Add(Badge(L.T("No encontrada", "Not found"), Orange));
                var buttons = new List<Button>();
                if (!active && there) buttons.Add(Act(L.T("Usar", "Use"), () => UseVersion(id), idle));
                if (there) buttons.Add(Act(L.T("Abrir carpeta", "Open folder"), () => OpenFolder(dir), true));
                if (!active && id != "bundled")
                {
                    bool custom = id.StartsWith("custom:");
                    string label = "larp " + (ver.Length > 0 ? ver : "") + (custom ? " (" + dir + ")" : "");
                    string key = ShaderFolder.KeyOf(id);
                    if (custom && key != "larp")
                        label += ShaderFolder.Changed(key)
                            ? L.T("\nSe conservan los shaders en ", "\nShaders are kept at ") + Engines.CacheDir(key)
                            : L.T("\nSi tiene shaders, se guardan en ", "\nAny shaders are archived in ") + LarpVersions.ArchiveRoot;
                    buttons.Add(Act(custom ? L.T("Quitar", "Remove") : L.T("Eliminar", "Delete"), () =>
                        Ask(custom ? L.T("¿Quitar de la lista?", "Remove from the list?") : L.T("¿Eliminar esta versión?", "Delete this version?"),
                            custom ? label + L.T("\n\nSe quita de la lista. Tu carpeta no se borra.", "\n\nRemoved from the list. Your folder is kept.")
                                   : label + LarpVersions.ArchiveNotice,
                            custom ? L.T("Quitar", "Remove") : L.T("Eliminar", "Delete"), L.T("Cancelar", "Cancel"), () => RemoveVersion(id), null), idle));
                }
                Card(ver.Length > 0 ? "larp " + ver : L.T("larp (versión desconocida)", "larp (unknown version)"), badges, dir, buttons, null);
            }

            // larp's releases (after "Find releases").
            // With a package for the card; the version tags with nothing to download after them, as such.
            var forCard = catalogue.Where(e => e.Asset(Variant) != null || (e.TagOnly && LarpVersions.Relevant(e.Tag, Variant))).ToList();
            if (catalogue.Count > 0)
            {
                SubHeader(L.T("VERSIONES PUBLICADAS (larp-more-better/larp-more-better)", "RELEASES (larp-more-better/larp-more-better)"));
                Note(string.Format(L.T("Se muestran solo las de Windows. Las pre-releases son de prueba: pueden tener fallos y nunca se instalan solas.",
                                       "Only the Windows ones are shown. Pre-releases are test builds: they may have bugs and are never installed by themselves."),
                                   Variant == "amd" ? "AMD" : "NVIDIA"), null);
                // Only when everything was looked up: not for GitHub's limit or the versions still to look up.
                if (!forCard.Any(e => e.Asset(Variant) != null) && catalogueSummary.Pending == 0 && catalogueSummary.LimitedUntil == DateTime.MinValue)
                    Note(string.Format(L.T("Ninguna versión publicada tiene paquete de larp para {0}.", "No published release has a larp package for {0}."), Variant == "amd" ? "AMD" : "NVIDIA"), null);
                int shown = 0;
                foreach (var e in forCard)
                {
                    if (!showAllReleases && shown >= 8) break;
                    shown++;
                    string ver = e.Tag.TrimStart('v', 'V');
                    if (e.TagOnly)
                    {
                        // A version's tag without a published package (GitHub only offers its source code, not larp built).
                        var tagBadges = new List<Border> { Badge(L.T("No disponible", "Not available"), Grey) };
                        string tagSub = L.T("Esta versión no tiene paquete de larp para descargar (en GitHub solo está su código fuente).",
                                            "This version has no larp package to download (GitHub only has its source code).");
                        string tagName = e.Tag;
                        var tagButtons = new List<Button> { Act(L.T("Ver en GitHub", "View on GitHub"), () => OpenUrl("https://github.com/larp-more-better/larp-more-better/tree/" + Uri.EscapeDataString(tagName)), true) };
                        Card("larp " + ver, tagBadges, tagSub, tagButtons, null).Opacity = 0.75;
                        continue;
                    }
                    var badges = new List<Border>();
                    bool recommended = latestLarp != null && e.Tag == latestLarp.Tag && !e.Preview;
                    if (recommended) badges.Add(Badge(L.T("Recomendada", "Recommended"), Green));
                    badges.Add(e.Preview ? Badge("Pre-release", Orange) : Badge(L.T("Estable", "Stable"), Blue));
                    badges.Add(Platform(e.Asset("amd") == e.Asset("nvidia") ? "both" : Variant));   // (one package: larp-more-better's)
                    // The tested one, and (by the owner's decision, until the automatic check exists) each stable
                    // release newer than it, once it has been out 15 minutes.
                    if (ver == tested || NewStableOut(e, ver, tested)) badges.Add(Badge(L.T("Probada con el launcher", "Tested with the launcher"), Violet));
                    // The same version AND the same package (the included one is the NVIDIA package).
                    string id = LarpVersions.IdFor(e, Variant);
                    bool bundledOne = LarpVersions.IsBundledRelease(e, Variant);
                    bool inUse = id == LarpVersions.Active || (bundledOne && LarpVersions.Active == "bundled");
                    if (inUse) badges.Add(Badge(L.T("En uso", "In use"), Green));
                    bool installed = LarpVersions.Installed(id) || bundledOne;
                    if (installed && !inUse) badges.Add(Badge(L.T("Instalada", "Installed"), Grey));
                    Release asset = e.Asset(Variant);
                    string sub = (e.Published > DateTime.MinValue ? e.Published.ToLocalTime().ToString(L.T("d MMM yyyy", "MMM d, yyyy"), new System.Globalization.CultureInfo(L.T("es-ES", "en-US"))) + " · " : "")
                               + (asset == null ? L.T("No disponible para tu gráfica", "Not available for your card")
                                  : asset.ZipSize > 0 ? string.Format("{0:0} MB", asset.ZipSize / 1048576.0) : L.T("Paquete disponible", "Package available"))
                               + (e.Preview ? L.T(" · versión de prueba: puede tener fallos", " · test build: it may have bugs") : "");
                    var buttons = new List<Button>();
                    if (!inUse)
                    {
                        if (LarpVersions.Installed(id)) buttons.Add(Act(L.T("Usar", "Use"), () => UseVersion(id), idle));
                        else if (bundledOne) buttons.Add(Act(L.T("Usar", "Use"), () => UseVersion("bundled"), idle));
                        else if (asset != null) buttons.Add(Act(L.T("Descargar", "Download"), () => InstallLarp(e), idle));
                    }
                    var notesOf = e;
                    // Listed from its tag (no notes here): its page on GitHub.
                    buttons.Insert(0, Act(L.T("Novedades", "What's new"), () => { if (string.IsNullOrEmpty(notesOf.Notes)) OpenUrl(notesOf.Url); else ShowNotes(notesOf); }, true));
                    Card("larp " + ver, badges, sub, buttons, null);
                }
                if (forCard.Count > 8)
                    settingsBody.Children.Add(new WrapPanel { Children = { Act(showAllReleases ? L.T("Ver menos", "Show fewer") : string.Format(L.T("Ver todas ({0})", "Show all ({0})"), forCard.Count),
                        () => { showAllReleases = !showAllReleases; BuildSettingsLater(); }, true) } });
            }

            // The shader cache.
            SubHeader(L.T("CACHÉ DE SHADERS", "SHADER CACHE"));
            if (cacheBytes < 0) MeasureCache();
            Note(Engines.CacheDir(ShaderFolder.LarpKey), null);
            var cacheRow = new WrapPanel();
            Note(cacheBusy ? L.T("Borrando la caché…", "Clearing the cache…")
                 : cacheBytes == -2 ? L.T("No se pudo medir la caché.", "The cache could not be measured.")
                 : cacheBytes < 0 ? L.T("Midiendo la caché…", "Measuring the cache…")
                 : string.Format(L.T("Ocupa {0} (la versión que usas y las que comparten su caché). Borrarla libera espacio; se vuelve a compilar al jugar o con Compilar shaders.",
                                     "It takes {0} (the version you use and those that share its cache). Clearing it frees space; it is made again when you play or with Make shaders."), LarpVersions.Size(cacheBytes)), null);
            cacheRow.Children.Add(Act(L.T("Borrar caché de shaders", "Clear shader cache"), AskClearCache, idle && cacheBytes > 0));
            cacheRow.Children.Add(Act(L.T("Abrir carpeta", "Open folder"), () => OpenShaders(ShaderFolder.LarpKey), true));
            settingsBody.Children.Add(cacheRow);
        }
    }
}
