// ItsNotPasttelito VI - the mods of Settings > Mods that others make and the launcher installs for the player: from the newest release on
// each one's own GitHub page, unmodified, checked against GitHub's SHA-256 and installed as any added mod (UserMods.cs).
// "Check for updates" looks at these and at Kerosene, ViceX and Homestead, the ones that are on.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Pasttelito
{
    internal sealed class CatalogMod
    {
        internal string Id, Name, Repo, Main, Asset, Extra, Credit, Es, En, InfoEs, InfoEn;
        /// Its author only tried it with Vodka.
        internal bool VodkaOnly;
        internal string Page { get { return "https://github.com/" + Repo; } }
        internal string Text { get { return L.T(Es, En); } }
        internal string Info { get { return L.T(InfoEs, InfoEn).Replace("{key}", Id == "persistentcars" ? CarsKey(Game.ModsDir) ?? "End" : ""); } }

        /// The key of Persistent Cars' menu in its own file, as the launcher names keys (null: it is not there).
        internal static string CarsKey(string mods)
        {
            try
            {
                string file = Path.Combine(mods, @"PersistentCars\PersistentCars.ini");
                if (!File.Exists(file) || !File.Exists(Path.Combine(mods, "PersistentCars.asi"))) return null;
                string key = File.ReadAllLines(file).Where(l => Regex.IsMatch(l, @"^\s*menu\s*=", RegexOptions.IgnoreCase)).Select(l => l.Split('=')[1].Trim()).LastOrDefault() ?? "F2";
                return key.Length > 1 && char.IsLetter(key[1]) ? char.ToUpperInvariant(key[0]) + key.Substring(1).ToLowerInvariant() : key.ToUpperInvariant();
            }
            catch (Exception) { return null; }
        }

        internal sealed class Offer
        {
            internal string Version;
            internal Release Package, Extra;
            internal string Sha { get { return Package.Sha256 + (Extra == null ? "" : Extra.Sha256); } }
        }

        /// The newest release (test builds left out) that has its file.
        internal Offer Latest(bool now)
        {
            string body = LarpVersions.Get("https://api.github.com/repos/" + Repo + "/releases?per_page=12", now ? TimeSpan.FromMinutes(1) : TimeSpan.FromHours(6), TimeSpan.Zero);
            if (body == null) throw new IOException(L.T("Su página ya no está: ", "Its page is gone: ") + Page);
            return Select((object[])new JavaScriptSerializer { MaxJsonLength = 16000000 }.DeserializeObject(body));
        }

        internal Offer Select(object[] rows)
        {
            foreach (var row in rows.Cast<Dictionary<string, object>>().Where(r => !object.Equals(r["draft"], true) && !object.Equals(r["prerelease"], true))
                     .OrderByDescending(r => Updater.Str(r, "published_at"), StringComparer.Ordinal))
            {
                string tag = Updater.Str(row, "tag_name"), prefix = Page + "/releases/download/" + Uri.EscapeDataString(tag) + "/";
                var assets = ((object[])row["assets"]).Cast<Dictionary<string, object>>().Select(Updater.ReadAsset)
                    .Where(a => a.ZipUrl.Equals(prefix + a.ZipName, StringComparison.OrdinalIgnoreCase) && a.ZipSize > 0 && a.ZipSize <= 400L << 20 && Regex.IsMatch(a.Sha256, "^[a-f0-9]{64}$")).ToList();
                Release package = assets.FirstOrDefault(a => Regex.IsMatch(a.ZipName, Asset)), extra = Extra == null ? null : assets.FirstOrDefault(a => a.ZipName == Extra);
                if (package == null || Extra != null && extra == null) continue;
                Match m = Regex.Match(package.ZipName, @"\d+(?:\.\d+)+(?:-beta)?");
                if (!m.Success) m = Regex.Match(tag, @"\d+(?:\.\d+)+(?:-beta)?");
                return new Offer { Version = m.Success ? m.Value : tag, Package = package, Extra = extra };
            }
            throw new InvalidDataException(L.T("No hay un paquete oficial con SHA-256.", "No official package with SHA-256 found."));
        }

        // ---- What is installed: UserMods' receipt, and beside it which release it came from --------------------

        string Stamp(string mods) { return Path.Combine(mods, ".pasttelito-mod-" + Id + ".txt"); }

        internal UserMods.Item In(List<UserMods.Item> items) { return items.FirstOrDefault(i => i.Name.Equals(Main, StringComparison.OrdinalIgnoreCase)); }

        /// Version, the package's SHA-256 and its main file's; null when it was added by hand or its file is another since.
        string[] Read(string mods, UserMods.Item item)
        {
            try
            {
                string f = Stamp(mods);
                if (item == null || item.Owned == null || !File.Exists(f) || new FileInfo(f).Length > 1024) return null;
                string[] lines = File.ReadAllLines(f);
                return lines.Length >= 3 && item.Owned.Matches(item.Key, ViceX.Current(mods, item.Key)) && lines[2] == item.Owned.Expected(item.Key) ? lines : null;
            }
            catch (Exception) { return null; }
        }

        internal string Version(string mods, UserMods.Item item) { string[] r = Read(mods, item); return r == null ? "" : r[0]; }

        /// Only what this list installed (a package of the player's may bring other things with it), and never an earlier version
        /// (without connection GitHub's last known answer is used).
        internal bool Newer(Offer offer, string mods, UserMods.Item item)
        {
            string[] r = offer == null ? null : Read(mods, item);
            return r != null && r[1] != offer.Sha && Engines.Compare(offer.Version, r[0]) >= 0;
        }

        internal void Install(Offer offer, CancellationToken stop, Action<int> progress)
        {
            string mods = Game.ModsDir, stage = LarpVersions.Stage(), off = Path.Combine(mods, OwnUpdater);
            try
            {
                string main = Path.Combine(stage, offer.Package.ZipName);
                LarpVersions.Fetch(offer.Package, main, stop, progress, true);
                if (offer.Extra != null) LarpVersions.Fetch(offer.Extra, Path.Combine(stage, offer.Extra.ZipName), stop, n => { }, true);
                if (main.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
                    using (var zip = System.IO.Compression.ZipFile.OpenRead(main))
                        if (!zip.Entries.Any(e => e.Name.Equals(Main, StringComparison.OrdinalIgnoreCase)))
                            throw new InvalidDataException(string.Format(L.T("{0} ya no trae {1}.", "{0} no longer has {1}."), offer.Package.ZipName, Main));
                UserMods.Add(main, stop);
                UserMods.Item item = In(UserMods.List(mods));
                if (item == null || item.Owned == null) throw new InvalidDataException(offer.Package.ZipName + ": " + Main);
                AppLog.Write("Mod: " + Name + " " + offer.Version + " installed");
                // (Its own menu key, F2, also opens Kerosene's Spooner: another one, unless the player already has that file.)
                if (Id == "persistentcars")
                    try
                    {
                        string keys = Path.Combine(mods, @"PersistentCars\PersistentCars.ini");
                        if (!File.Exists(keys)) { Directory.CreateDirectory(Path.GetDirectoryName(keys)); File.WriteAllText(keys, "; F1 to F12, HOME, END, a letter...\r\nmenu = END\r\n"); }
                    }
                    catch (Exception e) { AppLog.Write("Mod: " + Name + ": " + e.Message); }
                // (From here on it is installed: without its note it only says "added by you", and is not offered updates.)
                try
                {
                    string stamp = Stamp(mods);
                    bool ours = File.Exists(stamp) && File.ReadAllText(stamp).EndsWith("\n" + OwnUpdater);
                    if (Id == "vicepatch" && !File.Exists(off)) { File.WriteAllText(off, ""); ours = true; }
                    File.WriteAllText(stamp, string.Join("\n", new[] { offer.Version, offer.Sha, item.Owned.Expected(item.Key) }) + (ours ? "\n" + OwnUpdater : ""));
                }
                catch (Exception e) { AppLog.Write("Mod: " + Name + ": " + e.Message); }
            }
            finally { LarpVersions.Clean(stage); }
        }

        internal void Remove(UserMods.Item item)
        {
            string mods = Game.ModsDir;
            UserMods.Change(item.Key, null);
            string stamp = Stamp(mods), off = Path.Combine(mods, OwnUpdater);
            if (!File.Exists(stamp)) return;
            if (File.ReadAllText(stamp).EndsWith("\n" + OwnUpdater) && File.Exists(off) && new FileInfo(off).Length == 0) File.Delete(off);
            File.Delete(stamp);
        }

        /// Vice Patch updates itself from inside the game; its author's switch for that (docs/UPDATING.md: an empty file) leaves it to the launcher,
        /// so that what is installed is always what was checked. (In the note's last line when the launcher made that file.)
        const string OwnUpdater = "hexabyss-update.off";
    }

    internal static class ModCatalog
    {
        internal static readonly CatalogMod[] All = {
            new CatalogMod { Id = "vicepatch", Name = "Vice Patch", Repo = "HexAbyss/vice-patch", Main = "VicePatch.dll", Asset = @"^VicePatch\.zip$", Credit = "HexAbyss · MIT", VodkaOnly = true,
                Es = "Arreglos para jugar mejor: quita el puntero al usar mando y añade Mods y Salir al menú de pausa.", En = "Fixes to play better: hides the pointer on a pad and adds Mods and Exit to the pause menu.",
                InfoEs = "Sus actualizaciones las lleva el launcher, no el juego. Si algo falla, pruébalo solo, sin otros mods.", InfoEn = "The launcher handles its updates, not the game. If something fails, try it alone, without other mods." },
            new CatalogMod { Id = "radiowheel", Name = "Radio Wheel", Repo = "qub3d2/gta6-radio-wheel", Main = "RadioWheel.asi", Asset = @"^RadioWheel-v[\d.]+\.zip$", Credit = "qub3d2 · MIT", VodkaOnly = true,
                Es = "Rueda para elegir la radio en el coche, como en GTA V.", En = "A wheel to pick the car's radio station, as in GTA V.",
                InfoEs = "Mantén la tecla o el botón de la radio y apunta a una emisora. Sus más de 30 ajustes están en Kerosene.", InfoEn = "Hold the radio key or button and point at a station. Its 30+ settings are in Kerosene." },
            new CatalogMod { Id = "persistentcars", Name = "Persistent Cars", Repo = "affifuddin-hazam/persistent-cars", Main = "PersistentCars.asi", Asset = @"^PersistentCars-v[\d.]+\.zip$", Credit = "affifuddin-hazam · GPL-3.0",
                Es = "Guarda hasta 12 coches o motos en tu casa y siguen ahí al volver a entrar.", En = "Keeps up to 12 cars or bikes at your safehouse, still there when you come back.",
                InfoEs = "La tecla {key} abre su menú: súbete a un coche y elige \"Keep this car\". La pintura aún no se guarda. Descarga de 84 MB.", InfoEn = "The {key} key opens its menu: sit in a car and choose \"Keep this car\". Paint is not kept yet. An 84 MB download." },
            new CatalogMod { Id = "vehiclecare", Name = "Vehicle Care", Repo = "StuartVoid/vehicle-care", Main = "vehicle-care.asi", Asset = @"^vehicle-care\.asi$", Extra = "vehicle-care.ini", Credit = "StuartVoid · GPL-3.0",
                Es = "Tus coches conservan sus daños y su gasolina al guardarlos, pedirlos o cargar la partida.", En = "Your cars keep their damage and fuel between garages, deliveries and saves.",
                InfoEs = "Funciona solo, sin menú. Las abolladuras no se conservan al cargar una partida.", InfoEn = "It works by itself, with no menu. Dents are not kept when you load a save." },
            new CatalogMod { Id = "hiddenmap", Name = "Hidden Map Blips", Repo = "wuruoye/GTA6-Mods", Main = "HiddenMapBlips.asi", Asset = @"^HiddenMapBlips-v[\w.-]+\.zip$", Credit = "wuruoye · MIT",
                Es = "Muestra en el mapa unos 350 sitios secretos: armas, coches únicos, murales, naufragios y pistas.", En = "Shows some 350 secret places on the map: weapons, unique cars, murals, shipwrecks and clues.",
                InfoEs = "Funciona solo, sin menú. Cada marca desaparece cuando encuentras lo que señala. ¡Cuidado, desvela secretos!", InfoEn = "It works by itself, with no menu. Each mark goes when you find what it points at. Beware of spoilers!" },
            new CatalogMod { Id = "wheelbridge", Name = "Wheel Bridge", Repo = "maruyamajin/wheel-bridge", Main = "WheelBridge.asi", Asset = @"^WheelBridge-[\d.]+(-beta)?\.zip$", Credit = "maruyamajin · GPL-3.0", VodkaOnly = true,
                Es = "Para jugar con volante: fuerza en el volante, pedales, embrague y cambio manual.", En = "To play with a racing wheel: force feedback, pedals, clutch and manual gearbox.",
                InfoEs = "Solo si tienes un volante. Está en beta y necesita SDL3 (Ajustes > Componentes). La tecla \\ abre su menú para configurarlo.", InfoEn = "Only if you have a wheel. It is in beta and needs SDL3 (Settings > Components). The \\ key opens its menu to set it up." },
            new CatalogMod { Id = "leonidavoices", Name = "Leonida Voices", Repo = "ssyst3mfr/leonida-voices", Main = "LeonidaVoices.asi", Asset = @"^LeonidaVoices-v[\d.]+\.zip$", Credit = "ssyst3mfr · GPL-3.0", VodkaOnly = true,
                Es = "Habla con los personajes por el micrófono: te responden con voz y hacen lo que acuerdan. Usa IA.", En = "Talk to characters with your microphone: they answer aloud and do what they agree to. Uses AI.",
                InfoEs = "Pulsa F3 en el juego y pega tu clave gratuita de Gemini o Groq (su página explica cómo sacarla); sin clave no funciona. Mantén B para hablar o pulsa T para escribir. Lo que dices se envía a esos servicios. Entiende inglés, francés y turco, no español. Las voces en tu PC (opcionales, NVIDIA, unos 10 GB) se instalan aparte siguiendo su página.",
                InfoEn = "Press F3 in the game and paste your free Gemini or Groq key (its page says how to get it); it does not work without one. Hold B to talk or press T to type. What you say is sent to those services. It understands English, French and Turkish. Voices on your PC (optional, NVIDIA, about 10 GB) are installed separately as its page says." }
        };

        internal static bool Has(UserMods.Item item) { return All.Any(m => m.Main.Equals(item.Name, StringComparison.OrdinalIgnoreCase)); }

        internal static List<UserMods.Item> Items(string mods)
        {
            try { return UserMods.List(mods); }
            catch (Exception) { return new List<UserMods.Item>(); }
        }
    }

    internal sealed class ModUpdate
    {
        internal string Name, From, To;
        internal Action<CancellationToken, Action<int>> Install;

        /// The newer ones of the mods that are on. `failed` gets the names whose page could not be read. `all`: Kerosene, ViceX and
        /// Homestead too (PLAY looks at those by itself).
        internal static List<ModUpdate> Find(Settings s, string dir, int profile, bool all, List<string> failed)
        {
            string mods = Path.Combine(dir, "mods");
            var found = new ModUpdate[ModCatalog.All.Length + 3];
            var work = new List<Action>();
            Action<string, int, Func<ModUpdate>> look = (name, at, f) => work.Add(() =>
            {
                try { found[at] = f(); }
                catch (Exception e) { AppLog.Write("Mod: " + name + ": " + e.Message); lock (failed) failed.Add(name); }
            });
            if (all && s.ModMenu && Game.HasModMenu) look("Kerosene", 0, () =>
            {
                var o = Kerosene.Latest();
                if (o == null || !Kerosene.Newer(o, mods, true)) return null;
                // (A newer ViceHook comes with the launcher's own package, once it is out.)
                if (Kerosene.NeedsHook(o, mods))
                {
                    var pack = MenuUpdate.Check(mods);
                    if (pack == null) { lock (failed) failed.Add(L.T("Kerosene (su versión nueva espera un ViceHook más nuevo)", "Kerosene (its new version waits for a newer ViceHook)")); return null; }
                    return new ModUpdate { Name = "Kerosene + ViceHook", From = Kerosene.Describe(mods), To = pack.Tag, Install = (stop, p) => MenuUpdate.Install(pack, dir, stop, p) };
                }
                return new ModUpdate { Name = "Kerosene", From = Kerosene.Describe(mods), To = o.Tag, Install = (stop, p) => Kerosene.Install(o, dir, stop, p) };
            });
            if (all && ViceX.On(s)) look("ViceX", 1, () =>
            {
                var o = ViceX.Latest();
                return !ViceX.Newer(o, mods) ? null : new ModUpdate { Name = "ViceX", From = ViceX.InstalledTag(mods), To = o.Tag, Install = (stop, p) => ViceX.Install(o, dir, stop, p) };
            });
            if (all && Homestead.On(s)) look("Homestead", 2, () =>
            {
                using (var limit = new CancellationTokenSource(15000))
                {
                    Release o = Homestead.Latest(limit.Token);
                    return o.Tag == Homestead.Tag(mods) ? null : new ModUpdate { Name = "Homestead", From = Homestead.Tag(mods), To = o.Tag, Install = (stop, p) => Homestead.Install(s, dir, profile, o, stop, p) };
                }
            });
            List<UserMods.Item> items;
            try { items = UserMods.List(mods); }
            catch (Exception e) { AppLog.Write("Mod: " + e.Message); lock (failed) failed.Add(e.Message); items = new List<UserMods.Item>(); }
            for (int i = 0; i < ModCatalog.All.Length; i++)
            {
                CatalogMod m = ModCatalog.All[i];
                UserMods.Item item = m.In(items);
                if (item == null || !item.On || item.Owned == null) continue;
                look(m.Name, i + 3, () =>
                {
                    var o = m.Latest(all);
                    return !m.Newer(o, mods, item) ? null : new ModUpdate { Name = m.Name, From = m.Version(mods, item), To = o.Version, Install = (stop, p) => m.Install(o, stop, p) };
                });
            }
            Task.WaitAll(work.Select(a => Task.Factory.StartNew(a, TaskCreationOptions.LongRunning)).ToArray());
            return found.Where(u => u != null).ToList();
        }

        internal static string Names(List<ModUpdate> list)
        {
            return string.Join("\n", list.Select(u => "• " + u.Name + ": " + (u.From.Length > 0 ? u.From.TrimStart('v') : L.T("versión desconocida", "unknown version")) + "  →  " + u.To.TrimStart('v')));
        }
    }

    public sealed partial class Ui
    {
        /// Runs the installs, one after another, on the progress screen. `done` gets the errors ("" when none), unless it was cancelled.
        async void RunModInstalls(string title, List<ModUpdate> list, Action<string> done)
        {
            if (!ModsIdle()) { BuildSettingsLater(); return; }
            var errors = new List<string>();
            bool cancelled;
            Visibility settings = overlaySettings.Visibility;
            using (var stop = new CancellationTokenSource())
            {
                userModsInstalling = versionBusy = true;
                larpStop = stop;
                try
                {
                    ShowProgress(title, list[0].Name, L.T("Se comprueba el SHA-256 de cada archivo. Tus ajustes se conservan.", "Each file is checked against its SHA-256. Your settings are kept."), 0);
                    for (int i = 0; i < list.Count && !stop.IsCancellationRequested; i++)
                    {
                        ModUpdate one = list[i];
                        int at = i, last = -1;
                        compilePhase.Text = string.Format(L.T("Instalando {0}…", "Installing {0}…"), (one.Name + " " + one.To.TrimStart('v')).Trim());
                        try
                        {
                            await Task.Run(() => one.Install(stop.Token, n =>
                            {
                                int all = Math.Min(99, (at * 100 + Math.Max(0, Math.Min(100, n))) / list.Count);
                                if (all == last) return;
                                last = all;
                                w.Dispatcher.BeginInvoke(new Action(() => { if (larpStop == stop) SetProgress(all); }));
                            }));
                        }
                        catch (Exception e) { if (!stop.IsCancellationRequested) { errors.Add(one.Name + ": " + e.Message); AppLog.Write("Mod: " + one.Name + ": " + e.Message); } }
                    }
                }
                finally
                {
                    cancelled = stop.IsCancellationRequested;
                    larpStop = null;
                    userModsInstalling = versionBusy = false;
                    HideProgress();
                    overlaySettings.Visibility = settings;
                }
            }
            if (userModsClosing) { w.Close(); return; }
            ShowSummary();
            BuildSettingsLater();
            if (!cancelled) done(string.Join("\n", errors));
        }

        bool modsChecking;

        /// The button on top of Settings > Mods.
        async void CheckAllMods()
        {
            if (modsChecking || !ModsIdle() || !ViceX.Writable) return;
            string dir = Game.LarpDir;
            int profile = Profiles.Active;
            var failed = new List<string>();
            List<ModUpdate> list = new List<ModUpdate>();
            modsChecking = versionBusy = true;
            BuildSettings();
            try { list = await Task.Run(() => ModUpdate.Find(s, dir, profile, true, failed)); }
            catch (Exception e) { failed.Add(e.Message); }
            finally { modsChecking = versionBusy = false; }
            BuildSettingsLater();
            while (overlayDialog.IsVisible) await Task.Delay(300);   // (another question is up: it is answered first)
            if (!w.IsVisible || overlaySettings.Visibility != Visibility.Visible || profile != Profiles.Active || !Game.SamePath(dir, Game.LarpDir)) return;
            string bad = failed.Count == 0 ? "" : L.T("\n\nNo se pudo comprobar: ", "\n\nCould not be checked: ") + string.Join(", ", failed);
            if (list.Count == 0)
            {
                Message("Mods", (failed.Count == 0 ? L.T("Todos los mods que tienes activados están al día.", "Every mod you have on is up to date.")
                                                   : L.T("No se encontraron actualizaciones en los demás mods activados.", "No updates found for the other mods that are on.")) + bad);
                return;
            }
            Ask(list.Count == 1 ? L.T("Hay una actualización", "There is an update") : string.Format(L.T("Hay {0} actualizaciones", "There are {0} updates"), list.Count),
                ModUpdate.Names(list) + FromTheirPages + bad, L.T("Actualizar", "Update"), L.T("Ahora no", "Not now"),
                () => RunModInstalls(L.T("Actualizando mods", "Updating mods"), list, errors =>
                    Message("Mods", errors.Length == 0 ? L.T("Mods actualizados.", "Mods updated.") : NotUpdated + errors)), null);
        }

        static string FromTheirPages
        {
            get { return L.T("\n\nSe descargan de sus páginas oficiales y se conservan tus ajustes.", "\n\nThey are downloaded from their official pages and your settings are kept."); }
        }
        static string NotUpdated { get { return L.T("No se pudo actualizar (siguen como estaban):\n", "Could not be updated (they stay as they were):\n"); } }

        /// PLAY: twice a day at most, the mods of the list that are on (Kerosene, ViceX and Homestead have their own look, after this one).
        async void CheckCatalogAndPlay()
        {
            DateTime last;
            string key = "ModsLooked." + Engines.Active.Key, known = s.Get(key, "");
            if (known.StartsWith(LarpVersions.Active + "|")) known = known.Substring(LarpVersions.Active.Length + 1); else known = "";
            if (s.Get("ModMenuAutoUpdates", "1") == "0" || !ViceX.Writable || !VersionIdle() ||
                !ModCatalog.Items(Game.ModsDir).Any(i => i.On && i.Owned != null && ModCatalog.Has(i)) ||
                DateTime.TryParse(known, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.RoundtripKind, out last) && Math.Abs((DateTime.UtcNow - last).TotalHours) < 12)
            { CheckHomesteadAndPlay(); return; }
            string dir = Game.LarpDir;
            int profile = Profiles.Active;
            var list = new List<ModUpdate>();
            var failed = new List<string>();
            bool done = false;
            versionBusy = true;
            try
            {
                Task<List<ModUpdate>> look = Task.Run(() => ModUpdate.Find(s, dir, profile, false, failed));
                if (await Task.WhenAny(look, Task.Delay(5000)) == look && !look.IsFaulted) { list = look.Result; done = failed.Count == 0; }
                else { Task late = look.ContinueWith(t => { if (t.IsFaulted) t.Exception.Handle(e => true); }); }
            }
            catch (Exception) { }
            finally { versionBusy = false; }
            if (!w.IsVisible || !VersionIdle() || profile != Profiles.Active || !Game.SamePath(dir, Game.LarpDir)) return;
            if (done) { s.Set(key, LarpVersions.Active + "|" + DateTime.UtcNow.ToString("o")); SaveQuietly(); }
            if (list.Count == 0) { CheckHomesteadAndPlay(); return; }
            Ask(L.T("Hay mods para actualizar", "Some mods can be updated"), ModUpdate.Names(list) + FromTheirPages,
                L.T("Actualizar y jugar", "Update and play"), L.T("Jugar sin actualizar", "Play without updating"),
                () => RunModInstalls(L.T("Actualizando mods", "Updating mods"), list, errors =>
                {
                    if (errors.Length == 0) CheckHomesteadAndPlay();
                    else Ask("Mods", NotUpdated + errors, L.T("Jugar igual", "Play anyway"), L.T("Cancelar", "Cancel"), CheckHomesteadAndPlay, null);
                }), CheckHomesteadAndPlay);
        }

        void InstallCatalogMod(CatalogMod m)
        {
            if (!ModsIdle()) { BuildSettingsLater(); return; }
            Ask(string.Format(L.T("¿Activar {0}?", "Turn on {0}?"), m.Name),
                m.Text + "\n\n" + m.Info + "\n\n" + string.Format(L.T("Es un programa de otra persona ({0}). Se descarga de su página oficial en GitHub y se comprueba su SHA-256.", "It is someone else's program ({0}). It is downloaded from its official GitHub page and its SHA-256 is checked."), m.Credit),
                L.T("Descargar y activar", "Download and turn on"), L.T("Cancelar", "Cancel"),
                () => RunModInstalls(L.T("Instalando mod", "Installing mod"), new List<ModUpdate> { new ModUpdate { Name = m.Name, From = "", To = "", Install = (stop, p) =>
                    {
                        // (Cancelled at once, also while GitHub is being asked.)
                        Task<CatalogMod.Offer> ask = Task.Run(() => m.Latest(true));
                        Task.WaitAny(new Task[] { ask }, stop);
                        m.Install(ask.GetAwaiter().GetResult(), stop, p);
                    } } },
                    errors => { if (errors.Length > 0) Message(L.T("No se pudo instalar", "It could not be installed"), errors); }),
                BuildSettingsLater);
        }

        void CatalogCards(bool can)
        {
            string mods = Game.ModsDir;
            List<UserMods.Item> items;
            try { items = ViceX.Writable ? UserMods.List(mods) : new List<UserMods.Item>(); }
            catch (Exception e) { Note(e.Message, null); return; }
            foreach (CatalogMod one in ModCatalog.All)
            {
                CatalogMod m = one;
                UserMods.Item item = m.In(items);
                bool on = item != null && item.On;
                string version = m.Version(mods, item);
                CheckBox sw = Toggle(on, value =>
                {
                    if (item == null) { if (value) InstallCatalogMod(m); else BuildSettingsLater(); }
                    else UserModAction(() => UserMods.Change(item.Key, value));
                });
                sw.IsEnabled = can;
                StackPanel body = MenuCard(m.Name, new[] {
                        on ? Badge(L.T("Activado", "On"), Green) : Badge(L.T("Apagado", "Off"), Color.FromRgb(0xB9, 0xA6, 0xE8)),
                        item == null ? Badge(L.T("Sin instalar", "Not installed"), Orange)
                            : Badge(version.Length > 0 ? "v" + version : item.Owned == null ? L.T("Puesto a mano", "Put by hand") : L.T("Agregado por ti", "Added by you"), Color.FromRgb(0x5B, 0xB8, 0xFF)) },
                    m.Text, null, sw);
                if (item != null && item.Owned == null && on && !(s.ModMenu && Game.HasModMenu) && !ViceX.On(s) && !Homestead.On(s) && !UserMods.Active(mods))
                    Muted(body, L.T("Lo pusiste tú en la carpeta. Se carga cuando Kerosene, ViceX, Homestead u otro mod agregado está activado.",
                                    "You put it in the folder yourself. It loads when Kerosene, ViceX, Homestead or another added mod is on."));
                if (item != null && version.Length == 0)
                    Muted(body, item.Owned == null ? L.T("Lo pusiste tú: el launcher no lo actualiza.", "You put it there: the launcher does not update it.")
                                                   : L.T("Lo agregaste o cambiaste tú: para que el launcher lo actualice, pulsa Quitar y vuelve a activarlo.", "You added or changed it: for the launcher to update it, press Remove and turn it on again."));
                if (m.VodkaOnly && Engines.Active != Engines.Vodka && Game.HasLarp)
                    Muted(body, string.Format(L.T("Hecho para Vodka. Con {0} puede no funcionar.", "Made for Vodka. With {0} it may not work."), Engines.Active.Name));
                var links = new WrapPanel { Margin = new Thickness(0, 8, 0, 0) };
                Button credit = Act(m.Credit + " ↗", () => OpenLink(m.Page), true);
                credit.Margin = new Thickness(0);
                links.Children.Add(credit);
                var details = new StackPanel { Visibility = Visibility.Collapsed };
                Muted(details, m.Info);
                Button more = null;
                more = Act(L.T("Más info", "More info"), () =>
                {
                    bool show = details.Visibility != Visibility.Visible;
                    details.Visibility = show ? Visibility.Visible : Visibility.Collapsed;
                    more.Content = show ? L.T("Menos info", "Less info") : L.T("Más info", "More info");
                }, true);
                more.Margin = new Thickness(8, 0, 0, 0);
                links.Children.Add(more);
                if (item != null && item.Owned != null)
                {
                    Button remove = Act(L.T("Quitar", "Remove"), () => Ask(string.Format(L.T("¿Quitar {0}?", "Remove {0}?"), m.Name),
                        L.T("Se conservan sus ajustes por si lo vuelves a instalar.", "Its settings are kept in case you install it again."),
                        L.T("Quitar", "Remove"), L.T("Cancelar", "Cancel"), () => UserModAction(() => m.Remove(item)), null), can);
                    remove.Margin = new Thickness(8, 0, 0, 0);
                    links.Children.Add(remove);
                }
                body.Children.Add(links);
                body.Children.Add(details);
            }
        }
    }
}
