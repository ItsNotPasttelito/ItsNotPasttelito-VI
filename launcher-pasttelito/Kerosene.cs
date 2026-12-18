// ItsNotPasttelito VI - Kerosene straight from its official releases (github.com/ACDevkit/Kerosene), like ViceX:
// the newest "vX.Y.Z[-tag]" release with Kerosene-<v>-larp.zip, checked against the SHA-256 GitHub gives for it.
// From that zip only mods\Kerosene.asi (to mods\plugins\Kerosene.asi) and mods\Kerosene\ (its data, to
// mods\plugins\Kerosene\, the player's files kept) are used: never its ViceHook.dll nor bin\xinput1_4.dll (ours
// loads plugins from mods\plugins, where larp does not look). Before it goes in: its imports from ViceHook.dll must
// all be in our ViceHook.dll, and the menu in use is kept in mods\plugins\.kerosene-anterior to go back.
// Then the keys are written out (menu_key etc.), so Kerosene's own automatic keys for larp (F5 menu, F8) never apply.
// The first start after an update is watched (ViceHook.log): if Kerosene does not load or the game closes at once,
// the previous menu comes back by itself and the player is told why.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Pasttelito
{
    internal static class Kerosene
    {
        const string Api = "https://api.github.com/repos/ACDevkit/Kerosene/releases?per_page=20";
        const string DownloadPrefix = "https://github.com/ACDevkit/Kerosene/releases/download/";
        internal const string Page = "https://github.com/ACDevkit/Kerosene";
        internal const string OfficialStamp = "kerosene-official.txt";     // in mods: the official tag installed ("" / none: built by us)
        const string PendingFile = ".kerosene-pending";                     // in mods: tag, then "armed" once played with it
        const string FailedFile = ".kerosene-failed";                       // in mods: a tag that failed (not offered again by itself)
        const string PrevDir = @"plugins\.kerosene-anterior";              // the menu before the last update (ViceHook reads only plugins\*.asi)
        static readonly string[] PlayerFiles = { "settings.ini", "state.ini", "outfits.ini", "bookmarks.txt", "locations_fixes.txt" };
        /// Kerosene's hotkeys (its settings.ini) and the ones the launcher writes: off larp's F5-F10 and off F2 (which
        /// Kerosene keeps for GIMZZY's larp build).
        internal static readonly string[] HotkeyIni = { "menu_key", "clean_key", "ghost_key", "noclip_key", "first_person_key" };
        internal static readonly string[] Defaults = { "F4", "F3", "F1", "F11", "F12" };
        static readonly string[] Spare = { "F4", "F3", "F1", "F11", "F12", "Page Up", "Page Down", "Delete", "Pause", "Scroll Lock", "End", "Home" };
        static readonly string[] Names = { "F1", "F2", "F3", "F4", "F5", "F6", "F7", "F8", "F9", "F10", "F11", "F12", "Home", "End", "Page Up", "Page Down",
                                           "Delete", "Num *", "Num /", "Num -", "Num +", "Scroll Lock", "Pause" };
        /// Our own builds (modmenu-version.txt, kerosene=<commit>) and the version each is.
        static readonly Dictionary<string, string> OurBuilds = new Dictionary<string, string>
        {
            { "ceb9154eab26385e9837bc8ff809ce5fcecc3049", "v0.10.0-alpha" },
            { "238c00f", "v0.8.1-alpha" },
        };
        /// Seconds: closed (or crashed) sooner than this after the first start with a new Kerosene = it failed.
        internal const int EarlySeconds = 120;
        /// The last automatic return, for the report.
        internal static string LastFailure = "";

        internal sealed class Offer { internal string Tag; internal Version Version; internal Release Zip; }

        static string Read(string f) { try { return File.Exists(f) && new FileInfo(f).Length < 4096 ? File.ReadAllText(f).Trim() : ""; } catch (Exception) { return ""; } }
        internal static string OfficialTag(string mods) { return Read(Path.Combine(mods, OfficialStamp)); }
        internal static string Prev(string mods) { return Path.Combine(mods, PrevDir); }
        internal static bool HasPrevious(string mods) { return File.Exists(Path.Combine(Prev(mods), "Kerosene.asi")); }
        internal static string PreviousTag(string mods) { return Read(Path.Combine(Prev(mods), "tag.txt")); }
        internal static string Pending(string mods) { string p = Read(Path.Combine(mods, PendingFile)); return p.Split('\n')[0].Trim(); }

        /// The installed menu's version ("v0.10.1-alpha"), official or ours; "" when unknown.
        internal static string InstalledTag(string mods)
        {
            string tag = OfficialTag(mods);
            if (tag.Length > 0) return tag;
            Match m = Regex.Match(MenuUpdate.Installed(mods), "kerosene=([a-f0-9]{40})");
            if (!m.Success) return "";
            foreach (var kv in OurBuilds) if (m.Groups[1].Value.StartsWith(kv.Key)) return kv.Value;
            return "";
        }
        /// For the card: "0.10.1-alpha (oficial)" / "0.10.0-alpha (compilado por nosotros)".
        internal static string Describe(string mods)
        {
            string tag = InstalledTag(mods), official = OfficialTag(mods);
            if (tag.Length == 0) return L.T("versión desconocida", "unknown version");
            return tag.TrimStart('v') + (official.Length > 0 ? L.T(" (oficial)", " (official)") : L.T(" (compilado por nosotros)", " (built by us)"));
        }

        static Version Numbers(string tag)
        {
            Match m = Regex.Match(tag ?? "", @"^v(\d+\.\d+\.\d+)");
            Version v;
            return m.Success && Version.TryParse(m.Groups[1].Value, out v) ? v : null;
        }

        // Only let a bundle replace an official install on a clear version increase.
        internal static bool KeepOfficial(string mods, string package)
        {
            string tag = OfficialTag(mods);
            if (tag.Length == 0) return false;
            Version have = Numbers(tag), bundled = Numbers(OfficialTag(package));
            return have == null || bundled == null || have >= bundled;
        }

        /// The newest official Kerosene for larp: a "v1.2.3[-alpha]" release, not draft nor pre-release, with
        /// Kerosene-<1.2.3[-alpha]>-larp.zip and its SHA-256 (GitHub's digest).
        /// (`now` false, at PLAY: what was found in the last 20 minutes will do.)
        static Offer lastFound;
        static DateTime lastLook = DateTime.MinValue;
        internal static Offer Latest(bool now = true)
        {
            if (!now && DateTime.UtcNow - lastLook < TimeSpan.FromMinutes(20)) return lastFound;
            lastLook = DateTime.UtcNow;   // (before: a refusal counts too)
            object[] rows;
            using (var c = Updater.Client())
                rows = (object[])new JavaScriptSerializer { MaxJsonLength = 16000000 }.DeserializeObject(c.DownloadString(Api));
            Offer best = null;
            foreach (Dictionary<string, object> row in rows)
            {
                string tag = Updater.Str(row, "tag_name");
                if (!Regex.IsMatch(tag, @"^v\d+\.\d+\.\d+(-[a-z0-9.]+)?$") || object.Equals(row["prerelease"], true) || object.Equals(row["draft"], true)) continue;
                Version v = Numbers(tag);
                if (v == null || !row.ContainsKey("assets")) continue;
                string want = "Kerosene-" + tag.Substring(1) + "-larp.zip";
                foreach (Dictionary<string, object> a in (object[])row["assets"])
                {
                    Release r = Updater.ReadAsset(a);
                    if (r.ZipName != want || !r.ZipUrl.StartsWith(DownloadPrefix + tag + "/", StringComparison.Ordinal)) continue;
                    if (!Regex.IsMatch(r.Sha256, "^[a-f0-9]{64}$") || r.ZipSize <= 0 || r.ZipSize > 64L << 20) continue;
                    r.Tag = tag;
                    if (best == null || v > best.Version) best = new Offer { Tag = tag, Version = v, Zip = r };
                }
            }
            lastFound = best;
            return best;
        }

        /// Is `offer` newer than the installed menu? (`manual`: a tag that failed is offered again too.)
        internal static bool Newer(Offer offer, string mods, bool manual)
        {
            if (offer == null) return false;
            if (!manual && Read(Path.Combine(mods, FailedFile)) == offer.Tag) return false;
            string have = InstalledTag(mods);
            if (have == offer.Tag) return false;
            Version h = Numbers(have);
            if (h == null) return true;
            if (h != offer.Version) return h < offer.Version;
            // Same numbers, another suffix: "-alpha" < "-beta" < "-rc1" < none.
            string a = have.Contains("-") ? have.Substring(have.IndexOf('-')) : "~", b = offer.Tag.Contains("-") ? offer.Tag.Substring(offer.Tag.IndexOf('-')) : "~";
            return string.CompareOrdinal(a, b) < 0;
        }

        // Kerosene 0.13 makes its vehicle pictures from memory: that needs ViceHook 0.13's createTextureFromPixels.
        internal static bool NeedsHook(Offer offer, string mods)
        {
            if (offer.Version < new Version(0, 13, 0)) return false;
            try
            {
                var exports = Pe.Exports(ViceX.Current(mods, "ViceHook.dll"));
                return exports == null || !exports.Contains("createTextureFromPixels") || !exports.Contains("setTexturePixels");
            }
            catch (Exception) { return true; }
        }

        /// Downloads, checks and puts the official Kerosene in larp\mods\plugins (the menu in use kept to go back).
        internal static void Install(Offer offer, string larp, CancellationToken stop, Action<int> progress)
        {
            if (Game.AnyGameRunning()) throw new IOException(L.T("Cierra el juego primero.", "Close the game first."));
            if (!ViceX.Writable || !Game.SamePath(larp, Game.LarpDir)) throw new InvalidOperationException(L.T("Kerosene no se actualiza en una versión personalizada de larp.", "Kerosene is not updated in a custom larp version."));
            string mods = Path.Combine(larp, "mods");
            string hook = Path.Combine(mods, "ViceHook.dll");
            if (!File.Exists(hook)) hook += ".off";
            if (!File.Exists(hook)) throw new InvalidOperationException(L.T("Falta nuestro ViceHook.dll en larp\\mods.", "Our ViceHook.dll is missing from larp\\mods."));
            string stage = LarpVersions.Stage();
            try
            {
                string zip = Path.Combine(stage, "kerosene.part"), x = Path.Combine(stage, "new");
                LarpVersions.Fetch(offer.Zip, zip, stop, progress);
                LarpVersions.Extract(zip, x, stop);
                string asi = Path.Combine(x, @"mods\Kerosene.asi"), data = Path.Combine(x, @"mods\Kerosene");
                if (!File.Exists(asi) || !Directory.Exists(data) || !File.Exists(Path.Combine(data, "banner.png")))
                    throw new InvalidDataException(L.T("El paquete de Kerosene no es el esperado (falta mods\\Kerosene.asi o mods\\Kerosene).", "The Kerosene package is not as expected (mods\\Kerosene.asi or mods\\Kerosene is missing)."));
                // Its own updater for people without a launcher (since 0.11.0: update.bat and updater\*.bat, beside the data): left
                // out, this launcher updates it. The menu does not use them. Any other program in there is still refused.
                foreach (string bat in UpdaterFiles(data)) File.Delete(bat);
                if (Directory.GetFiles(data, "*", SearchOption.AllDirectories).Any(f => Regex.IsMatch(f, @"\.(dll|asi|exe|bat|cmd|ps1)$", RegexOptions.IgnoreCase)))
                    throw new InvalidDataException(L.T("La carpeta de datos de Kerosene trae programas: no se instala.", "Kerosene's data folder has programs in it: not installed."));
                string why = Incompatible(asi, hook);
                if (why != null) throw new InvalidDataException(L.T("Esta versión de Kerosene no encaja con nuestro ViceHook: ", "This Kerosene version does not fit our ViceHook: ") + why);
                stop.ThrowIfCancellationRequested();
                Place(asi, data, mods, offer.Tag);
            }
            finally { try { LarpVersions.Clean(stage); } catch (Exception) { } }
        }

        static IEnumerable<string> UpdaterFiles(string data)
        {
            string one = Path.Combine(data, "update.bat"), dir = Path.Combine(data, "updater");
            if (File.Exists(one)) yield return one;
            if (Directory.Exists(dir)) foreach (string f in Directory.GetFiles(dir, "*.bat")) yield return f;
        }

        /// null when every function the .asi takes from ViceHook.dll is in ours (and both are x64); else what is wrong.
        internal static string Incompatible(string asi, string hook)
        {
            try
            {
                var need = Pe.Imports(asi, "ViceHook.dll");
                if (need == null || need.Count == 0) return L.T("no es un plugin x64 de ViceHook.", "it is not an x64 ViceHook plugin.");
                var have = Pe.Exports(hook);
                if (have == null) return L.T("nuestro ViceHook.dll no se pudo leer.", "our ViceHook.dll could not be read.");
                var missing = need.Where(n => !have.Contains(n)).ToList();
                if (missing.Count > 0) return L.T("le faltan ", "it lacks ") + string.Join(", ", missing.Take(8)) + (missing.Count > 8 ? "…" : "");
                return null;
            }
            catch (Exception e) { return e.Message; }
        }

        /// The player's settings (the .ini files beside the data). The ones in locales and themes are Kerosene's own
        /// and follow its version, as with its installer.
        static bool Players(string rel)
        {
            return PlayerFiles.Contains(rel, StringComparer.OrdinalIgnoreCase) ||
                   (rel.EndsWith(".ini", StringComparison.OrdinalIgnoreCase) && Path.GetFileName(rel) == rel);
        }

        /// A language or theme that comes with Kerosene (not the player's own files there: those are not in the package).
        internal static bool Factory(string key)
        {
            return key.StartsWith(@"plugins\Kerosene\locales\", StringComparison.OrdinalIgnoreCase) ||
                   key.StartsWith(@"plugins\Kerosene\themes\", StringComparison.OrdinalIgnoreCase);
        }

        static void Replace(ModFiles menu, ChangeSet changes, string mods, string asi, string data, string tag)
        {
            string target = ViceX.Current(mods, ModFiles.Asi);
            menu.Put(changes, ModFiles.Asi, asi, target);
            if (Directory.Exists(data))
            {
                LarpVersions.PlainTree(data);
                foreach (string file in Directory.GetFiles(data, "*", SearchOption.AllDirectories))
                {
                    string rel = file.Substring(data.Length + 1), key = Path.Combine(@"plugins\Kerosene", rel);
                    if (Players(rel) && File.Exists(Path.Combine(mods, key))) continue;
                    menu.Put(changes, key, file, null, true);
                    if (rel.Equals("locations.txt", StringComparison.OrdinalIgnoreCase))
                        menu.Text(changes, "locations.sha256", ModFiles.Hash(file));
                }
            }
            if (tag.Length > 0) menu.Text(changes, OfficialStamp, tag);
            else menu.Remove(changes, OfficialStamp);
        }

        static void Place(string asi, string data, string mods, string tag)
        {
            MenuUpdate.Commit(Path.GetDirectoryName(mods), changes =>
            {
                var menu = ModFiles.Legacy(mods, ModFiles.Menu, changes);
                if (!ViceX.OwnHook(mods)) throw ModFiles.Conflict(Path.Combine(mods, "ViceHook.dll"));
                if (!Newer(new Offer { Tag = tag, Version = Numbers(tag) }, mods, true)) return;
                Upgrade(menu, changes, mods, asi, data, tag);
                menu.Save(changes);
            });
            try { EnsureKeys(mods, null); } catch (IOException e) { AppLog.Write(e.Message); }
        }

        internal static void Upgrade(ModFiles menu, ChangeSet changes, string mods, string asi, string data, string tag)
        {
            string target = ViceX.Current(mods, ModFiles.Asi);
            if (!menu.Accept(ModFiles.Asi, target)) throw ModFiles.Conflict(target);
            // Retire a 1.0.14 backup file by file, including its old data tree.
            string previous = Prev(mods);
            if (Directory.Exists(previous))
            {
                LarpVersions.PlainTree(previous);
                foreach (string file in Directory.GetFiles(previous, "*", SearchOption.AllDirectories))
                    if (menu.Expected(file.Substring(mods.Length + 1)) == null) changes.Stash(file, ModFiles.Hash(file));
            }
            // Only incoming package paths are candidates for a legacy replacement.
            if (Directory.Exists(data))
            {
                LarpVersions.PlainTree(data);
                foreach (string file in Directory.GetFiles(data, "*", SearchOption.AllDirectories))
                {
                    string rel = file.Substring(data.Length + 1), key = Path.Combine(@"plugins\Kerosene", rel);
                    string path = Path.Combine(mods, key);
                    if (menu.Expected(key) != null || !File.Exists(path) ||
                        Players(rel) || rel.EndsWith(".log", StringComparison.OrdinalIgnoreCase)) continue;
                    if (rel.Equals("locations.txt", StringComparison.OrdinalIgnoreCase) &&
                        ModFiles.Hash(path) != Read(Path.Combine(mods, "locations.sha256"))) continue;
                    menu.Snapshot(key, path);
                }
            }
            foreach (string key in menu.Names.Where(k => k.StartsWith(PrevDir + "\\", StringComparison.OrdinalIgnoreCase)).ToArray())
                menu.Remove(changes, key);
            menu.Put(changes, Path.Combine(PrevDir, "Kerosene.asi"), target);
            foreach (string key in menu.Names.Where(k => k.StartsWith("plugins\\Kerosene\\", StringComparison.OrdinalIgnoreCase)).ToArray())
            {
                string path = Path.Combine(mods, key);
                if (menu.Matches(key, path)) menu.Put(changes, Path.Combine(PrevDir, key.Substring(8)), path);
            }
            menu.Text(changes, Path.Combine(PrevDir, "tag.txt"), OfficialTag(mods));
            menu.Text(changes, Path.Combine(PrevDir, "version.txt"), InstalledTag(mods));
            Replace(menu, changes, mods, asi, data, tag);
            menu.Text(changes, PendingFile, tag);
            if (Read(Path.Combine(mods, FailedFile)) == tag) menu.Remove(changes, FailedFile);
        }

        internal static string Rollback(string mods, bool failed)
        {
            string left = InstalledTag(mods);
            MenuUpdate.Commit(Path.GetDirectoryName(mods), changes =>
            {
                var menu = ModFiles.Legacy(mods, ModFiles.Menu, changes);
                string prev = Prev(mods);
                LarpVersions.PlainTree(prev);
                foreach (string file in Directory.GetFiles(prev, "*", SearchOption.AllDirectories))
                {
                    string key = file.Substring(mods.Length + 1);
                    if (menu.Expected(key) == null) menu.Snapshot(key, file);
                    else if (!menu.Matches(key, file)) throw ModFiles.Conflict(file);
                }
                if (!HasPrevious(mods)) throw ModFiles.Conflict(prev);
                Replace(menu, changes, mods, Path.Combine(prev, "Kerosene.asi"), Path.Combine(prev, "Kerosene"), PreviousTag(mods));
                if (failed && left.Length > 0) menu.Text(changes, FailedFile, left);
                menu.Remove(changes, PendingFile);
                foreach (string key in menu.Names.Where(k => k.StartsWith(PrevDir + "\\", StringComparison.OrdinalIgnoreCase)).ToArray())
                    menu.Remove(changes, key);
                menu.Save(changes);
            });
            try { EnsureKeys(mods, null); } catch (IOException e) { AppLog.Write(e.Message); }
            return left;
        }

        // ---- the first start after an update ----

        /// Before a start with the mod menu on: a new menu not yet tried is watched from now on.
        internal static string Arm(string mods)
        {
            string tag = Pending(mods);
            if (tag.Length == 0 || tag != InstalledTag(mods)) return null;
            string session = tag + "\narmed " + Guid.NewGuid().ToString("N");
            UpdatePending(mods, session);
            return session;
        }

        internal static bool Armed(string mods, string session)
        {
            return session != null && Read(Path.Combine(mods, PendingFile)) == session &&
                   InstalledTag(mods) == Pending(mods);
        }

        internal static void Confirm(string mods) { if (Pending(mods).Length > 0) UpdatePending(mods, null); }

        static void UpdatePending(string mods, string value)
        {
            // A successful first run can be confirmed while the game is still open.
            // Only the launcher's own metadata changes, never a binary or a player's file.
            if (!ViceX.Writable || !Game.SamePath(mods, Game.ModsDir) || (value != null && Game.AnyGameRunning()))
                throw ModFiles.Conflict(mods);
            ChangeSet.Run(Path.GetDirectoryName(mods), changes =>
            {
                var menu = ModFiles.Legacy(mods, ModFiles.Menu, changes);
                if (value == null) menu.Remove(changes, PendingFile);
                else menu.Text(changes, PendingFile, value);
                menu.Save(changes);
            });
        }

        internal sealed class LogState { internal bool Fresh, Loaded, Ready; internal string NotLoaded, ReadyVersion, Key; }

        /// What ViceHook.log (written anew at each start) says of Kerosene since `since`.
        internal static LogState ReadLog(string mods, DateTime since)
        {
            var st = new LogState();
            string log = Path.Combine(mods, "ViceHook.log");
            try
            {
                if (!File.Exists(log) || File.GetLastWriteTime(log) < since.AddSeconds(-5)) return st;
                st.Fresh = true;
                string text;
                using (var fs = new FileStream(log, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                using (var r = new StreamReader(fs)) text = r.ReadToEnd();
                st.Loaded = text.Contains("plugin Kerosene.asi loaded");
                Match m = Regex.Match(text, @"plugin Kerosene\.asi did not load \(Windows error (\d+)\)");
                if (m.Success) st.NotLoaded = m.Groups[1].Value;
                m = Regex.Match(text, @"\[Kerosene\] v(\S+) ready \(.*?\): (.+?) opens the menu");
                if (m.Success) { st.Ready = true; st.ReadyVersion = m.Groups[1].Value; st.Key = m.Groups[2].Value; }
            }
            catch (Exception) { }
            return st;
        }

        /// While playing: Kerosene said it is ready and the game has run a while: the new menu is fine.
        internal static void WhilePlaying(string mods, DateTime startedAt, string session)
        {
            if (Pending(mods).Length == 0 || !Armed(mods, session) || (DateTime.Now - startedAt).TotalSeconds < EarlySeconds) return;
            LogState st = ReadLog(mods, startedAt);
            if (st.Ready && st.ReadyVersion == Pending(mods).TrimStart('v')) Confirm(mods);
        }

        /// After the first start with a new menu: null when fine (or not known yet), else why it failed.
        internal static string Verdict(string mods, DateTime startedAt, DateTime lastSeen, bool crashed, bool byPlayer, string session)
        {
            string tag = Pending(mods);
            if (tag.Length == 0 || !Armed(mods, session) || startedAt == DateTime.MinValue) return null;
            double secs = (lastSeen - startedAt).TotalSeconds;
            bool early = secs < EarlySeconds;
            LogState st = ReadLog(mods, startedAt);
            string v = tag.TrimStart('v');
            // Closed by the player before the menu could say it was ready (it does on entering the world, minutes after
            // the window opens): nothing failed. The next start says.
            if (byPlayer && !st.Ready && st.NotLoaded == null) return null;
            if (!st.Fresh) return early ? L.T("el juego se cerró antes de que ViceHook arrancara (no hay ViceHook.log nuevo).", "the game closed before ViceHook started (no new ViceHook.log).") : null;
            if (st.NotLoaded != null) return string.Format(L.T("Windows no pudo cargar Kerosene.asi (error {0}).", "Windows could not load Kerosene.asi (error {0})."), st.NotLoaded);
            if (!st.Loaded) return early || crashed ? L.T("ViceHook no cargó Kerosene.asi.", "ViceHook did not load Kerosene.asi.") : null;
            if (st.Ready && st.ReadyVersion != v) return string.Format(L.T("se cargó Kerosene {0} en vez de {1}.", "Kerosene {0} loaded instead of {1}."), st.ReadyVersion, v);
            if (!st.Ready && (early || crashed)) return crashed ? L.T("el juego se cerró por un error antes de que Kerosene arrancara.", "the game crashed before Kerosene started.")
                                                                : L.T("el juego se cerró antes de que Kerosene arrancara.", "the game closed before Kerosene started.");
            if (st.Ready && crashed && early && !byPlayer) return string.Format(L.T("el juego se cerró por un error a los {0} s de empezar, con Kerosene {1} cargado.", "the game crashed {0} s after starting, with Kerosene {1} loaded."), (int)secs, v);
            if (st.Ready) Confirm(mods);
            return null;   // (a long clean run where Kerosene never started: not judged; the next start says)
        }

        // ---- keys ----

        static bool Usable(string v)
        {
            if (string.IsNullOrEmpty(v)) return false;
            string n = Names.FirstOrDefault(x => x.Equals(v.Trim(), StringComparison.OrdinalIgnoreCase));
            return n != null && n != "F2" && !Regex.IsMatch(n, "^F([5-9]|10)$");
        }

        /// The game's vehicle pictures (data\ttdb\ui\ttdb_ui.ttpf). Kerosene 0.13.1 takes the first file of that name
        /// near one the game has open, and can stop at pack\core_restofworld's, which has no vehicle in it ("The game
        /// has no picture of this one" for all). Its own setting, game_folder=, names the right one. A folder the
        /// player wrote that works is kept.
        internal static void PointToGame(string mods, string gameDir)
        {
            const string store = @"data\ttdb\ui\ttdb_ui.ttpf";
            if (string.IsNullOrEmpty(gameDir) || !File.Exists(Path.Combine(gameDir, store))) return;
            ViceX.EditIni(ViceX.KeroseneIni(mods), lines =>
            {
                // Kerosene keeps the last of a repeated key.
                string now = ViceX.IniValue(Enumerable.Reverse(lines), "game_folder");
                try { if (!string.IsNullOrEmpty(now) && File.Exists(Path.Combine(now, store))) return; }
                catch (ArgumentException) { }
                lines.RemoveAll(l => ViceX.IniValue(new[] { l }, "game_folder") != null);
                ViceX.SetLine(lines, "game_folder", Path.GetFullPath(gameDir), "=");
            });
        }

        /// Every hotkey written out: the player's own when usable (not larp's F5-F10, not F2, not twice), else ours
        /// (menu F4, clean F3, ghost F1, noclip F11, first person F12). `avoid`: another menu's key (ViceX's).
        internal static void EnsureKeys(string mods, string avoid)
        {
            string ini = ViceX.KeroseneIni(mods);
            ViceX.EditIni(ini, lines =>
            {
                var now = HotkeyIni.Select(k => ViceX.IniValue(lines, k)).ToArray();
                var pick = new string[HotkeyIni.Length];
                var used = new List<string>();
                if (!string.IsNullOrEmpty(avoid)) used.Add(avoid);
                for (int i = 0; i < HotkeyIni.Length; i++)
                {
                    string v = now[i];
                    if (Usable(v)) v = Names.First(x => x.Equals(v.Trim(), StringComparison.OrdinalIgnoreCase));
                    if (!Usable(v) || used.Contains(v, StringComparer.OrdinalIgnoreCase))
                        v = !used.Contains(Defaults[i], StringComparer.OrdinalIgnoreCase) ? Defaults[i] : Spare.First(x => !used.Contains(x, StringComparer.OrdinalIgnoreCase) && !Defaults.Skip(i + 1).Contains(x));
                    pick[i] = v;
                    used.Add(v);
                }
                for (int i = 0; i < HotkeyIni.Length; i++)
                    if (now[i] != pick[i]) ViceX.SetLine(lines, HotkeyIni[i], pick[i], "=");
            });
        }
    }

    /// Just enough of a PE32+ file: the functions it imports from one DLL, and the ones it exports.
    internal static class Pe
    {
        sealed class Img
        {
            internal byte[] B; internal List<int[]> Sec = new List<int[]>(); internal int Dir;
            internal int Off(long rva)
            {
                foreach (int[] s in Sec) if (rva >= s[0] && rva < s[0] + Math.Max(s[1], s[3])) return (int)(rva - s[0] + s[2]);
                throw new InvalidDataException("RVA");
            }
            internal string Str(long rva) { int o = Off(rva), e = o; while (B[e] != 0) e++; return Encoding.ASCII.GetString(B, o, e - o); }
            internal int I32(int o) { return BitConverter.ToInt32(B, o); }
        }

        static Img Open(string file)
        {
            var im = new Img { B = File.ReadAllBytes(file) };
            byte[] b = im.B;
            if (b.Length < 0x100 || b[0] != 'M' || b[1] != 'Z') return null;
            int pe = im.I32(0x3C);
            if (pe <= 0 || pe + 0x108 > b.Length || im.I32(pe) != 0x4550) return null;
            if (BitConverter.ToUInt16(b, pe + 4) != 0x8664) return null;                 // x64 only
            int nsec = BitConverter.ToUInt16(b, pe + 6), optSize = BitConverter.ToUInt16(b, pe + 20), opt = pe + 24;
            if (BitConverter.ToUInt16(b, opt) != 0x20B) return null;                    // PE32+
            im.Dir = opt + 112;
            int st = opt + optSize;
            for (int i = 0; i < nsec; i++)
            {
                int s = st + i * 40;
                im.Sec.Add(new[] { im.I32(s + 12), im.I32(s + 8), im.I32(s + 20), im.I32(s + 16) });   // rva, vsize, raw, rawsize
            }
            return im;
        }

        /// null: not a PE32+ x64 file. Empty: it imports nothing from `dll`. (By ordinal: "#n".)
        internal static HashSet<string> Imports(string file, string dll)
        {
            Img im = Open(file);
            if (im == null) return null;
            var r = new HashSet<string>(StringComparer.Ordinal);
            int rva = im.I32(im.Dir + 8);
            if (rva == 0) return r;
            for (int d = im.Off(rva); ; d += 20)
            {
                int oft = im.I32(d), name = im.I32(d + 12), ft = im.I32(d + 16);
                if (name == 0 && ft == 0) break;
                if (!im.Str(name).Equals(dll, StringComparison.OrdinalIgnoreCase)) continue;
                for (int t = im.Off(oft != 0 ? oft : ft); ; t += 8)
                {
                    long v = BitConverter.ToInt64(im.B, t);
                    if (v == 0) break;
                    r.Add(v < 0 ? "#" + (v & 0xFFFF) : im.Str((v & 0x7FFFFFFF) + 2));
                }
            }
            return r;
        }

        internal static bool IsX64(string file) { return Open(file) != null; }

        /// The 32-bit number a program exports under that name (D3D12SDKVersion), or 0.
        internal static long Dword(string file, string name)
        {
            Img im;
            try { im = Open(file); } catch (Exception) { return 0; }
            if (im == null) return 0;
            try
            {
                int rva = im.I32(im.Dir);
                if (rva == 0) return 0;
                int e = im.Off(rva), n = im.I32(e + 24), funcs = im.I32(e + 28), names = im.I32(e + 32), ords = im.I32(e + 36);
                for (int i = 0; i < n; i++)
                {
                    if (im.Str(im.I32(im.Off(names) + i * 4)) != name) continue;
                    int ordinal = BitConverter.ToUInt16(im.B, im.Off(ords) + i * 2);
                    return (uint)im.I32(im.Off(im.I32(im.Off(funcs) + ordinal * 4)));
                }
            }
            catch (Exception) { }
            return 0;
        }

        internal static HashSet<string> Exports(string file)
        {
            Img im = Open(file);
            if (im == null) return null;
            var r = new HashSet<string>(StringComparer.Ordinal);
            int rva = im.I32(im.Dir);
            if (rva == 0) return r;
            int e = im.Off(rva), n = im.I32(e + 24), names = im.I32(e + 32);
            for (int i = 0; i < n; i++) r.Add(im.Str(im.I32(im.Off(names) + i * 4)));
            return r;
        }
    }

    public sealed partial class Ui
    {
        DateTime keroseneLook;   // the last look at ViceHook.log while playing

        /// PLAY with the mod menu on: a compatible official Kerosene is offered first (5 s at most), then our own
        /// mod menu updates (ViceHook) and ViceX.
        async void CheckMenuAndPlay()
        {
            if (LegacyMods.Pair(Game.ModsDir, ModFiles.Asi) || LegacyMods.Pair(Game.ModsDir, "ViceHook.dll"))
            { CheckViceXAndPlay(); return; }
            if (!s.ModMenu || !Game.HasModMenu || s.Get("ModMenuAutoUpdates", "1") == "0" || !ViceX.Writable) { CheckOurMenuAndPlay(); return; }
            if (!VersionIdle()) return;
            string larp = Game.LarpDir, mods = Game.ModsDir;
            versionBusy = true;
            Kerosene.Offer offer = null;
            try
            {
                Task<Kerosene.Offer> check = Task.Run(() => Kerosene.Latest(false));
                if (await Task.WhenAny(check, Task.Delay(5000)) == check && !check.IsFaulted) offer = check.Result;
                else { Task late = check.ContinueWith(t => { if (t.IsFaulted) t.Exception.Handle(e => true); }); }
            }
            catch (Exception) { }
            finally { versionBusy = false; }
            if (!w.IsVisible || !VersionIdle() || !Game.SamePath(larp, Game.LarpDir)) return;
            if (!Kerosene.Newer(offer, mods, false) || s.Get("KeroseneSkip", "") == offer.Tag) { CheckOurMenuAndPlay(); return; }
            if (Kerosene.NeedsHook(offer, mods)) { CheckOurMenuAndPlay(); return; }
            Ask(L.T("Hay una versión nueva de Kerosene", "A new version of Kerosene is out"),
                string.Format(L.T("Kerosene {0} está en su página oficial (tienes {1}). Se descarga de ahí, se comprueba con su SHA-256 y se instala con nuestro ViceHook, conservando tus ajustes, trajes, marcadores y ubicaciones. La tecla del menú sigue siendo {2}.\n\nSi la versión nueva no arranca, se vuelve sola a la que tienes ahora.",
                                    "Kerosene {0} is on its official page (you have {1}). It is downloaded from there, checked against its SHA-256 and installed with our ViceHook, keeping your settings, outfits, bookmarks and places. The menu key stays {2}.\n\nIf the new version does not start, the one you have now comes back by itself."),
                              offer.Tag.TrimStart('v'), Kerosene.Describe(mods), ViceX.KeroseneKey(mods)),
                L.T("Actualizar y jugar", "Update and play"), L.T("Jugar sin actualizar", "Play without updating"),
                () => InstallKerosene(offer, larp, () => CheckOurMenuAndPlay()),
                () => { if (dialogCheck.IsChecked == true) { s.Set("KeroseneSkip", offer.Tag); SaveQuietly(); } CheckOurMenuAndPlay(); });
            dialogCheck.Content = L.T("No volver a preguntar por esta versión", "Don't ask again for this version");
            dialogCheck.Visibility = Visibility.Visible;
        }

        /// "Check for update" on the Kerosene card.
        void CheckKerosene()
        {
            if (!ModsIdle() || !ViceX.Writable) return;
            string larp = Game.LarpDir, mods = Game.ModsDir;
            versionBusy = true;
            Task.Run(() => Kerosene.Latest()).ContinueWith(t => w.Dispatcher.BeginInvoke(new Action(() =>
            {
                versionBusy = false;
                if (!ModsIdle()) return;
                if (t.IsFaulted || t.Result == null)
                {
                    Message("Kerosene", L.T("No se pudo consultar su página: ", "Its page could not be read: ") + (t.IsFaulted ? t.Exception.GetBaseException().Message : L.T("no hay versiones para larp.", "no releases for larp.")));
                    return;
                }
                Kerosene.Offer offer = t.Result;
                if (!Kerosene.Newer(offer, mods, true)) { Message("Kerosene", L.T("Ya tienes la última versión (", "You have the latest version (") + offer.Tag.TrimStart('v') + ")."); return; }
                if (Kerosene.NeedsHook(offer, mods)) { CheckOurMenuAndPlay(true); return; }
                Ask(L.T("Actualizar Kerosene", "Update Kerosene"),
                    string.Format(L.T("Kerosene {0} (tienes {1}). Se descarga de su página oficial, se comprueba con su SHA-256 y se instala con nuestro ViceHook. La versión que tienes se guarda para poder volver a ella.",
                                      "Kerosene {0} (you have {1}). It is downloaded from its official page, checked against its SHA-256 and installed with our ViceHook. The version you have is kept so you can go back to it."),
                                  offer.Tag.TrimStart('v'), Kerosene.Describe(mods)),
                    L.T("Actualizar", "Update"), L.T("Cancelar", "Cancel"), () => InstallKerosene(offer, larp, () => BuildSettingsLater()), null);
            })));
        }

        void InstallKerosene(Kerosene.Offer offer, string larp, Action done)
        {
            if (!ModsIdle()) return;
            versionBusy = true;
            larpStop = new CancellationTokenSource();
            CancellationTokenSource stop = larpStop;
            ShowProgress(L.T("Actualizando Kerosene a ", "Updating Kerosene to ") + offer.Tag.TrimStart('v'), L.T("Descargando Kerosene…", "Downloading Kerosene…"),
                         L.T("Se comprueba con su SHA-256 y con nuestro ViceHook. Tus ajustes, trajes, marcadores y ubicaciones se conservan.",
                             "It is checked against its SHA-256 and against our ViceHook. Your settings, outfits, bookmarks and places are kept."), offer.Zip.ZipSize);
            Task.Factory.StartNew(() => Kerosene.Install(offer, larp, stop.Token, n => w.Dispatcher.BeginInvoke(new Action(() => SetProgress(n >= 100 ? 99 : n)))))
                .ContinueWith(t => w.Dispatcher.BeginInvoke(new Action(() =>
                {
                    versionBusy = false;
                    larpStop = null;
                    HideProgress();
                    bool cancelled = stop.IsCancellationRequested;
                    stop.Dispose();
                    if (cancelled) return;
                    if (t.IsFaulted)
                    {
                        Message(L.T("No se pudo actualizar Kerosene", "Kerosene could not be updated"),
                                t.Exception.GetBaseException().Message + L.T("\n\nKerosene sigue como estaba.", "\n\nKerosene stays as it was."), done);
                        return;
                    }
                    ShowSummary();
                    done();
                })));
        }

        /// "Go back to the previous version" on the Kerosene card.
        void KeroseneBack()
        {
            string mods = Game.ModsDir;
            if (!ModsIdle() || !Kerosene.HasPrevious(mods)) return;
            string prev = KeroText(Path.Combine(Kerosene.Prev(mods), "version.txt"));
            Ask(L.T("¿Volver a la versión anterior de Kerosene?", "Go back to the previous Kerosene version?"),
                string.Format(L.T("Se vuelve a Kerosene {0} (la que tenías antes de actualizar). Tus ajustes, trajes y marcadores se quedan como están. La versión actual no se te volverá a ofrecer sola.",
                                  "Kerosene {0} comes back (the one you had before updating). Your settings, outfits and bookmarks stay as they are. The current version will not be offered again by itself."),
                              prev.Length > 0 ? prev.TrimStart('v') : "?"),
                L.T("Volver", "Go back"), L.T("Cancelar", "Cancel"),
                () =>
                {
                    try { if (!ModsIdle()) return; Kerosene.Rollback(mods, true); ShowSummary(); Message("Kerosene", L.T("Listo: vuelves a tener Kerosene ", "Done: you have Kerosene ") + Kerosene.Describe(mods) + "."); }
                    catch (Exception e) { Message(L.T("No se pudo volver atrás", "Could not go back"), e.Message); }
                    BuildSettingsLater();
                }, null);
        }

        static string KeroText(string f) { try { return File.Exists(f) ? File.ReadAllText(f).Trim() : ""; } catch (Exception) { return ""; } }

        /// The game closed: after the first start with a new Kerosene, a failure brings the previous one back.
        /// True when it told the player (then the plain "closed" notice is not shown too).
        bool KeroseneAfterPlay(DateTime from, DateTime to, bool crashed, bool byPlayer, string session)
        {
            string mods = Game.ModsDir;
            string why;
            try { why = Kerosene.Verdict(mods, from, to, crashed, byPlayer, session); } catch (Exception) { return false; }
            if (why == null) return false;
            string left = Kerosene.Pending(mods).TrimStart('v'), back;
            try
            {
                Kerosene.Rollback(mods, true);
                back = Kerosene.Describe(mods);
            }
            catch (Exception e)
            {
                Kerosene.LastFailure = "Kerosene " + left + ": " + why + " / rollback: " + e.Message;
                Ask(L.T("Kerosene nuevo no funcionó", "The new Kerosene did not work"),
                    string.Format(L.T("Kerosene {0} no arrancó: {1}\n\nNo se pudo volver a la versión anterior: {2}\n\nApaga el mod menu en Ajustes > Mods y comparte el informe.",
                                      "Kerosene {0} did not start: {1}\n\nThe previous version could not come back: {2}\n\nTurn the mod menu off in Settings > Mods and share the report."), left, why, e.Message),
                    L.T("Copiar informe", "Copy report"), L.T("Cerrar", "Close"), CopyReport, null);
                return true;
            }
            Kerosene.LastFailure = "Kerosene " + left + ": " + why + " -> " + back;
            Ask(L.T("Kerosene ha vuelto a la versión anterior", "Kerosene went back to the previous version"),
                string.Format(L.T("Kerosene {0} no funcionó en este arranque: {1}\n\nSe ha vuelto solo a Kerosene {2}, así que la próxima vez el menú funciona como antes. Esa versión no se te volverá a ofrecer sola (Ajustes > Mods > Buscar actualización para probarla otra vez).\n\nSi nos avisas, comparte el informe: lleva el registro de ViceHook.",
                                  "Kerosene {0} did not work on this start: {1}\n\nKerosene {2} came back by itself, so next time the menu works as before. That version will not be offered again by itself (Settings > Mods > Check for update to try it again).\n\nIf you tell us, share the report: it has ViceHook's log."),
                              left, why, back),
                L.T("Copiar informe", "Copy report"), L.T("Cerrar", "Close"), CopyReport, null);
            return true;
        }

        /// The Kerosene card's row: its version, update, go back, page.
        void KeroseneTools(StackPanel body, bool can)
        {
            string mods = Game.ModsDir;
            Muted(body, L.T("Versión: ", "Version: ") + Kerosene.Describe(mods) + (Kerosene.Pending(mods).Length > 0 ? L.T("  ·  se comprueba en el próximo arranque", "  ·  checked on the next start") : ""));
            if (Kerosene.LastFailure.Length > 0) Muted(body, L.T("Última vuelta atrás: ", "Last automatic return: ") + Kerosene.LastFailure);
            var tools = new WrapPanel { Margin = new Thickness(0, 8, 0, 0) };
            Button upd = Act(L.T("Buscar actualización", "Check for update"), CheckKerosene, can);
            upd.Margin = new Thickness(0, 0, 8, 8);
            tools.Children.Add(upd);
            bool prev = Kerosene.HasPrevious(mods);
            string pv = KeroText(Path.Combine(Kerosene.Prev(mods), "version.txt"));
            Button back = Act(L.T("Volver a la versión anterior", "Go back to the previous version") + (prev && pv.Length > 0 ? " (" + pv.TrimStart('v') + ")" : ""), KeroseneBack, can && prev);
            back.Margin = new Thickness(0, 0, 8, 8);
            tools.Children.Add(back);
            Button page = Act(L.T("Página de Kerosene", "Kerosene's page"), () => OpenLink(Kerosene.Page), true);
            page.Margin = new Thickness(0, 0, 8, 8);
            tools.Children.Add(page);
            body.Children.Add(tools);
        }
    }
}
