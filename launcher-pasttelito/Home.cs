// ItsNotPasttelito VI - our larp folders (%LOCALAPPDATA%\ItsNotPasttelito\larp: data, cache, logs)
// and the first start of 1.0.7, when the launcher moves from VIctory to larp:
//  1. no victory.exe nor larp.exe open while saves are copied or anything is deleted (looked at
//     again right before copying and right before deleting);
//  2. each non-empty part (saves, storage, save-backups) of our old data (the INI's DataDir, else
//     <home>\victory\data) copied into larp's data folder where that part is missing, and checked
//     (same files, sizes and dates); a part already there is compared the same way, never written over;
//  3. the old data goes only when every part of it is in larp's folder as it is (checked again right
//     before); otherwise only the old cache goes. <home>\victory is deleted only when <home> is ours
//     (a settings.ini of an earlier version) and nothing that is not ours is in it; the old victory.exe
//     beside the launcher only after such an earlier version;
//  4. still no saves: those of VIctory-NVIDIA (%LOCALAPPDATA%\victory) or of a larp installed
//     elsewhere are looked for (only read) and offered; Settings offers the same later.
// Everything is written down in carpeta-propia.txt. Nothing is ever written in VIctory-NVIDIA's
// folder, in another larp, nor in %LOCALAPPDATA%\larp.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

namespace Pasttelito
{
    public static class Migration
    {
        /// Of each title's data folder, what is worth keeping (a save, the title's storage, the
        /// backups an import made).
        static readonly string[] SaveParts = { "saves", "storage", "save-backups" };

        /// Steps 2 and 3 done (kept until they are, so a failure is tried again next time).
        public const string Flag = "Larp107Moved";
        /// Step 4 asked once at the start.
        public const string AskedFlag = "Larp107SavesAsked";
        /// The settings.ini was there before 1.0.7, written by our earlier launcher: <home> is ours.
        public const string OldLauncherFlag = "Pre107";

        public static volatile bool Busy;

        /// Our VIctory folder until 1.0.6 (a VICTORY_HOME the user set had ours beside it, never deleted).
        public static string OldOwnHome { get { return Path.Combine(Settings.Home, "victory"); } }

        /// At load, before anything of this version is written: an INI of our earlier launcher
        /// (its own keys: OwnFolders, DefaultsFor, a NotesSeen of another version) marks <home> as ours.
        public static void NoteOldLauncher(Settings s)
        {
            if (s.Has(Flag) || s.Has(OldLauncherFlag) || s.Has("LarpDefaultsFor")) return;
            string notes = s.Get("NotesSeen", "");
            if (s.Has("OwnFolders") || s.Has("DefaultsFor") || (notes.Length > 0 && notes != BuildInfo.Version))
                s.Set(OldLauncherFlag, "1");
        }

        // ---- Saves ----------------------------------------------------------------------------

        static bool NonEmpty(string dir)
        {
            try { return Directory.Exists(dir) && Directory.EnumerateFiles(dir, "*", SearchOption.AllDirectories).GetEnumerator().MoveNext(); }
            catch (Exception) { return false; }
        }

        /// Whether a data folder (data\<title>\saves...) has a save: a file in some title's `saves`.
        public static bool HasSaves(string data)
        {
            try
            {
                if (string.IsNullOrEmpty(data) || !Directory.Exists(data)) return false;
                foreach (string title in Directory.GetDirectories(data))
                    if (NonEmpty(Path.Combine(title, "saves"))) return true;
            }
            catch (Exception) { }
            return false;
        }

        /// The non-empty parts (saves, storage, save-backups) of a data folder's titles.
        public static List<string> Parts(string data)
        {
            var list = new List<string>();
            try
            {
                if (string.IsNullOrEmpty(data) || !Directory.Exists(data)) return list;
                foreach (string title in Directory.GetDirectories(data))
                    foreach (string part in SaveParts)
                    {
                        string p = Path.Combine(title, part);
                        if (NonEmpty(p)) list.Add(p);
                    }
            }
            catch (Exception) { }
            return list;
        }

        /// Whether a data folder has anything worth copying.
        public static bool HasAnything(string data) { return Parts(data).Count > 0; }

        /// The newest write under a data folder's saves (to pick the newest of several).
        static DateTime SavedAt(string data)
        {
            DateTime at = DateTime.MinValue;
            try
            {
                foreach (string title in Directory.GetDirectories(data))
                {
                    string saves = Path.Combine(title, "saves");
                    if (!Directory.Exists(saves)) continue;
                    foreach (string f in Directory.EnumerateFiles(saves, "*", SearchOption.AllDirectories))
                    {
                        DateTime t = File.GetLastWriteTimeUtc(f);
                        if (t > at) at = t;
                    }
                }
            }
            catch (Exception) { }
            return at;
        }

        /// A folder's files: relative path -> size and write time (to the second, as copies keep it).
        static SortedDictionary<string, string> Listing(string dir)
        {
            var d = new SortedDictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            if (!Directory.Exists(dir)) return d;
            string root = Path.GetFullPath(dir).TrimEnd((char)92) + (char)92;
            foreach (string f in Directory.EnumerateFiles(dir, "*", SearchOption.AllDirectories))
            {
                var i = new FileInfo(f);
                d[Path.GetFullPath(f).Substring(root.Length)] = i.Length + "|" + (i.LastWriteTimeUtc.Ticks / TimeSpan.TicksPerSecond);
            }
            return d;
        }

        /// Whether two folders hold the same files (names, sizes, write times, and every byte: saves are
        /// small, and two saves of the same size and minute are not the same save).
        public static bool Same(string a, string b)
        {
            var x = Listing(a); var y = Listing(b);
            if (x.Count != y.Count) return false;
            foreach (var kv in x)
            {
                string v;
                if (!y.TryGetValue(kv.Key, out v) || v != kv.Value) return false;
            }
            foreach (string rel in x.Keys)
                if (!SameBytes(Path.Combine(a, rel), Path.Combine(b, rel))) return false;
            return true;
        }

        static bool SameBytes(string p, string q)
        {
            using (var x = new FileStream(p, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
            using (var y = new FileStream(q, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
            {
                if (x.Length != y.Length) return false;
                var bx = new byte[1 << 16]; var by = new byte[1 << 16];
                while (true)
                {
                    int n = x.Read(bx, 0, bx.Length);
                    if (n == 0) return true;
                    int m = 0;
                    while (m < n) { int k = y.Read(by, m, n - m); if (k == 0) return false; m += k; }
                    for (int i = 0; i < n; i++) if (bx[i] != by[i]) return false;
                }
            }
        }

        /// What became of each part of a copy.
        public sealed class CopyResult
        {
            public int Copied;      // copied now and checked
            public int AlreadyThere;// the destination already had it, the same
            public int Different;   // the destination has something else there: left alone, both kept
            public bool AllThere { get { return Different == 0; } }
        }

        /// Copies a data folder's non-empty parts into ours, part by part: a part missing there goes
        /// through a ".copying" folder put in place when whole, then checked against its origin; a part
        /// already there is compared (never written over). Nothing in `fromData` is changed. Throws
        /// when a copy does not check out. `stillClosed`: asked before each copy (false: stops).
        /// Touches no Settings (runs on a task).
        public static CopyResult CopySaves(string fromData, string toData, Func<bool> stillClosed)
        {
            var r = new CopyResult();
            string fromRoot = Path.GetFullPath(fromData).TrimEnd((char)92) + (char)92;
            foreach (string from in Parts(fromData))
            {
                string to = Path.Combine(toData, Path.GetFullPath(from).Substring(fromRoot.Length));
                if (NonEmpty(to))
                {
                    if (Same(from, to)) { r.AlreadyThere++; Log("already there " + to); }
                    else { r.Different++; Log("kept both: " + to + " differs from " + from + " (not copied over it)"); }
                    continue;
                }
                if (stillClosed != null && !stillClosed()) throw new GameOpenException();
                string tmp = to + ".copying";
                // (Through a link a part of the origin could be this very folder: then nothing is cleared.)
                if (Directory.Exists(tmp) && Parts(fromData).Any(p => (LinkOnTheWay(Path.GetFullPath(p)) ?? LinkInside(p)) != null)) throw new IOException("a copy cut short is there and the origin has a link: " + tmp);
                if (Directory.Exists(tmp) && !SafeDelete(tmp, true, null)) throw new IOException("a copy cut short could not be cleared: " + tmp);
                CopyTree(from, tmp);
                if (!Same(from, tmp)) throw new IOException("the copy of " + from + " does not match it (a game writing?)");
                if (Directory.Exists(to) && !SafeDelete(to, true, null)) throw new IOException("could not clear the empty " + to);
                Directory.Move(tmp, to);
                if (!Same(from, to)) throw new IOException("the copy of " + from + " does not match it");
                r.Copied++;
                Log("copied " + from + " -> " + to + " (checked: names, sizes, dates, bytes)");
            }
            return r;
        }

        public sealed class GameOpenException : Exception
        {
            public GameOpenException() : base("a game (victory.exe / larp.exe) was opened") { }
        }

        static void CopyTree(string from, string to)
        {
            Directory.CreateDirectory(to);
            foreach (string f in Directory.GetFiles(from))
            {
                string dest = Path.Combine(to, Path.GetFileName(f));
                using (var src = new FileStream(f, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                using (var dst = new FileStream(dest, FileMode.Create, FileAccess.Write))
                    src.CopyTo(dst, 1 << 20);
                File.SetLastWriteTimeUtc(dest, File.GetLastWriteTimeUtc(f));
            }
            foreach (string d in Directory.GetDirectories(from)) CopyTree(d, Path.Combine(to, Path.GetFileName(d)));
        }

        // ---- Deleting: everything the launcher deletes goes through SafeDelete ------------------

        /// The old launcher's files in <home> (and its logs folder's), the only ones of <home> deleted.
        static readonly string[] OldHomeFiles = { "shaders-state.ini", "shaders-left.txt", "shaders-fingerprint.txt", "launcher-restart.txt" };
        static readonly string[] OldLogFiles = { "consola-ultimo-inicio.txt", "compilar-shaders.txt", "get-dlss.txt", "get-fsr.txt", "informe-para-compartir.txt" };

        /// The full, normalized path of `path`, or null when it is not a plain absolute path (relative,
        /// "..", "\\?\", a stream name...).
        static string Plain(string path)
        {
            if (string.IsNullOrEmpty(path) || !Path.IsPathRooted(path) || path.StartsWith(@"\\")) return null;
            if (path.IndexOf(':', 2) >= 0 || path.IndexOf('/') >= 0) return null;
            foreach (string part in path.Split((char)92)) if (part == ".." || part == ".") return null;
            if (path.Length < 3 || path[1] != ':' || path[2] != (char)92) return null;
            try
            {
                string full = Path.GetFullPath(path).TrimEnd((char)92);
                return string.Equals(full, path.TrimEnd((char)92), StringComparison.OrdinalIgnoreCase) ? full : null;
            }
            catch (Exception) { return null; }
        }

        static bool Equal(string a, string b) { return string.Equals(a, b, StringComparison.OrdinalIgnoreCase); }

        /// Whether `full` is `root` or inside it (both from Plain).
        static bool Under(string full, string root, bool orSame)
        {
            if (root == null) return false;
            if (Equal(full, root)) return orSame;
            return full.StartsWith(root + (char)92, StringComparison.OrdinalIgnoreCase);
        }

        /// The link (symbolic link, junction, any reparse point) on the way to `full` or at it, or null.
        static string LinkOnTheWay(string full)
        {
            for (string d = full; !string.IsNullOrEmpty(d); d = Path.GetDirectoryName(d))
            {
                if (!File.Exists(d) && !Directory.Exists(d)) continue;
                if ((File.GetAttributes(d) & FileAttributes.ReparsePoint) != 0) return d;
                if (Path.GetPathRoot(d) == d) break;
            }
            return null;
        }

        /// A link anywhere inside a folder, or null.
        static string LinkInside(string dir)
        {
            foreach (string e in Directory.EnumerateFileSystemEntries(dir))
            {
                if ((File.GetAttributes(e) & FileAttributes.ReparsePoint) != 0) return e;
                if (Directory.Exists(e)) { string l = LinkInside(e); if (l != null) return l; }
            }
            return null;
        }

        /// Why the launcher may not delete `path` (null: it may). It may only delete:
        ///  - <home>\victory or something inside it (our VIctory folder until 1.0.6), when WhyNotDelete
        ///    lets <home>\victory go (nothing of another in it or around it);
        ///  - exactly <launcher>\victory.exe and <launcher>\victory.exe.old;
        ///  - exactly <home>\{shaders-state.ini, shaders-left.txt, shaders-fingerprint.txt,
        ///    launcher-restart.txt}, <home>\logs\{consola-ultimo-inicio.txt, compilar-shaders.txt,
        ///    get-dlss.txt, get-fsr.txt, informe-para-compartir.txt} and <home>\logs when empty;
        ///  - <home>\larp\data\<title>\{saves,storage,save-backups}.copying (a copy of ours cut short)
        ///    and <home>\larp\data\<title>\{saves,storage,save-backups} when empty;
        ///    (the same in the active profile's data, <home>\profiles\<n>\data\<title>\...);
        ///  - <home>\copias-partidas\<date> and the active profile's <home>\profiles\<n>\copias-partidas\<date>
        ///    (the backups before each start beyond the newest ten);
        ///  - exactly <home>\larp\logs\play.log.err (once added to play.log).
        /// Never through a link: when the path, a folder on the way to it or anything inside it is a
        /// link (junction, symbolic link), it is not deleted.
        public static string WhyNotSafe(string path, bool folder, string gameDir)
        {
            string full = Plain(path);
            if (full == null) return "not a plain full path";
            string home = Plain(Settings.Home), launcher = Plain(Game.LauncherDir), larp = Plain(Game.LarpHome);
            if (home == null) return "<home> is not a plain full path";
            string ownHome = Plain(OldOwnHome);
            // The active profile's data and backups (<home>\profiles\<n>\...; without profiles the ones above).
            string data = Plain(Profiles.Data), backups = Plain(Profiles.Backups);
            bool allowed = false;
            if (Under(full, ownHome, true)) allowed = WhyNotDelete(OldOwnHome, gameDir) == null;
            else if (!folder && launcher != null && (Equal(full, launcher + @"\victory.exe") || Equal(full, launcher + @"\victory.exe.old"))) allowed = true;
            else if (!folder && Equal(Path.GetDirectoryName(full), home) && Array.IndexOf(OldHomeFiles, Path.GetFileName(full)) >= 0) allowed = true;
            else if (!folder && Equal(Path.GetDirectoryName(full), home + @"\logs") && Array.IndexOf(OldLogFiles, Path.GetFileName(full)) >= 0) allowed = true;
            else if (folder && Equal(full, home + @"\logs")) allowed = Directory.Exists(full) && Directory.GetFileSystemEntries(full).Length == 0;
            else if (folder && ((larp != null && Equal(Path.GetDirectoryName(Path.GetDirectoryName(full)), larp + @"\data"))
                                || (data != null && Equal(Path.GetDirectoryName(Path.GetDirectoryName(full)), data))))
            {
                string name = Path.GetFileName(full);
                foreach (string p in SaveParts)
                {
                    if (Equal(name, p + ".copying")) allowed = true;
                    if (Equal(name, p)) allowed = Directory.Exists(full) && Directory.GetFileSystemEntries(full).Length == 0;
                }
            }
            else if (folder && (Equal(Path.GetDirectoryName(full), home + @"\copias-partidas") || (backups != null && Equal(Path.GetDirectoryName(full), backups)))) allowed = true;
            else if (!folder && larp != null && Equal(full, larp + @"\logs\play.log.err")) allowed = true;
            if (!allowed) return "not one of the paths the launcher deletes";
            foreach (string g in new[] { Game.VictoryNvidiaHome, Game.LarpDefaultHome, gameDir })
            {
                string gf = string.IsNullOrEmpty(g) ? null : Plain(g);
                if (gf != null && (Under(full, gf, true) || Under(gf, full, true))) return g + " is it, in it or around it";
            }
            string link = LinkOnTheWay(full);
            if (link != null) return "a link on the way: " + link;
            if (folder && Directory.Exists(full)) { link = LinkInside(full); if (link != null) return "a link inside: " + link; }
            return null;
        }

        /// Deletes a file or a folder (whole) only when WhyNotSafe lets it; says so in carpeta-propia.txt
        /// either way. True when it is gone (or was not there).
        public static bool SafeDelete(string path, bool folder, string gameDir)
        {
            try
            {
                if (folder ? !Directory.Exists(path) : !File.Exists(path)) return true;
                string why = WhyNotSafe(path, folder, gameDir);
                if (why != null) { Log("NOT deleted " + path + ": " + why); return false; }
                if (folder) Directory.Delete(path, true); else File.Delete(path);
                Log("deleted " + path);
                return true;
            }
            catch (Exception e) { Log("could not delete " + path + ": " + e.Message); return false; }
        }

        // ---- The first start of 1.0.7 (steps 2 and 3) -----------------------------------------

        /// What the move found and did.
        public sealed class Result
        {
            public bool Ok;          // steps 2 and 3 went through (the flag can be set)
            public bool GameOpen;    // a game was opened meanwhile: wait and try again
            public string OldData;   // where our VIctory saves were
            public int Copied, Different;
            public string Error = "";
        }

        /// Our VIctory saves: the INI's DataDir when the user had one, else <home>\victory\data
        /// (or, when that has nothing and VICTORY_HOME was set, the "<VICTORY_HOME>-ItsNotPasttelito" of
        /// those days). Only read.
        public static string OldData(Settings s)
        {
            string named = s.Get("DataDir", "");
            if (named.Length > 0) return named;
            string own = Path.Combine(OldOwnHome, "data");
            string env = Environment.GetEnvironmentVariable("VICTORY_HOME");
            if (!HasAnything(own) && !string.IsNullOrEmpty(env) && Environment.GetEnvironmentVariable("PASTTELITO_HOME") == null)
            {
                string beside = Path.Combine(env.TrimEnd((char)92) + "-ItsNotPasttelito", "data");
                if (HasAnything(beside)) return beside;
            }
            return own;
        }

        /// Why a folder of ours may not be deleted whole (null: it may): what is not ours in it or
        /// around it (the game, VIctory-NVIDIA's or larp's own folder, a larp install, this launcher).
        public static string WhyNotDelete(string dir, string gameDir)
        {
            var guarded = new List<string> { Game.VictoryNvidiaHome, Game.LarpDefaultHome, Game.LauncherDir, Game.LarpHome };
            if (!string.IsNullOrEmpty(gameDir)) guarded.Add(gameDir);
            foreach (string g in guarded)
                if (Game.IsInside(g, dir) || Game.IsInside(dir, g)) return g + " is in it or around it";
            if (!Game.IsInside(dir, Settings.Home) || Game.SamePath(dir, Settings.Home)) return "not inside " + Settings.Home;
            string larp = FindLarpExe(dir, 0);
            if (larp != null) return "a larp is in it: " + larp;
            if (File.Exists(Path.Combine(dir, Game.TitleExe))) return "a game is in it";
            return null;
        }

        /// A bin\larp.exe (or a game) anywhere under a folder (4 levels down).
        static string FindLarpExe(string dir, int depth)
        {
            try
            {
                string p = Path.Combine(dir, @"bin\larp.exe");
                if (File.Exists(p)) return p;
                if (File.Exists(Path.Combine(dir, Game.TitleExe))) return Path.Combine(dir, Game.TitleExe);
                if (depth >= 4) return null;
                foreach (string d in Directory.EnumerateDirectories(dir))
                {
                    if ((File.GetAttributes(d) & FileAttributes.ReparsePoint) != 0) continue;
                    string f = FindLarpExe(d, depth + 1);
                    if (f != null) return f;
                }
            }
            catch (Exception) { }
            return null;
        }

        /// Steps 2 and 3, off the window's thread (everything it needs read before). The INI is
        /// changed by the caller (CleanSettings) only when `Ok`.
        public static Result Move(string oldData, string newData, string gameDir, bool oldLauncher)
        {
            var r = new Result { OldData = oldData };
            Func<bool> closed = () => !Game.AnyGameRunning();
            string own = OldOwnHome;
            Log("1.0.7: larp; our data " + newData + ", old " + oldData + (oldLauncher ? " (settings of an earlier version)" : " (no settings of an earlier version: nothing is deleted)"));
            string problem = Game.LarpHomeProblem();
            if (problem != null) { r.Error = problem; Log("stopped: " + problem); return r; }
            CopyResult c = new CopyResult();
            try
            {
                if (!Game.SamePath(oldData, newData) && HasAnything(oldData))
                {
                    if (!closed()) throw new GameOpenException();
                    Directory.CreateDirectory(newData);
                    c = CopySaves(oldData, newData, closed);
                    r.Copied = c.Copied; r.Different = c.Different;
                }
                else Log("no old saves to copy");
            }
            catch (GameOpenException e) { r.GameOpen = true; r.Error = e.Message; Log("waits: " + e.Message); return r; }
            catch (Exception e)
            {
                r.Error = e.Message;
                Log("copy failed, nothing is deleted: " + e.Message);
                return r;
            }

            // Step 3: only what is ours, and with no game open.
            try
            {
                if (!closed()) throw new GameOpenException();
                // Every part of the old data in larp's folder as it is, looked at again now.
                bool allThere = c.AllThere;
                if (allThere && !Game.SamePath(oldData, newData))
                {
                    string fromRoot = Path.GetFullPath(oldData).TrimEnd((char)92) + (char)92;
                    foreach (string from in Parts(oldData))
                        if (!Same(from, Path.Combine(newData, Path.GetFullPath(from).Substring(fromRoot.Length)))) { allThere = false; Log("not the same any more: " + from); }
                }
                if (oldLauncher && Directory.Exists(own))
                {
                    string why = WhyNotDelete(own, gameDir);
                    bool dataInOwn = Game.IsInside(oldData, own);
                    if (why != null) Log("kept " + own + ": " + why);
                    else if (allThere || (!dataInOwn && !HasAnything(Path.Combine(own, "data"))))
                    {
                        if (!closed()) throw new GameOpenException();
                        SafeDelete(own, true, gameDir);
                    }
                    else
                    {
                        // The old data stays (not all of it is in larp's folder as it is): only the
                        // old cache, which is what takes room.
                        SafeDelete(Path.Combine(own, "cache"), true, gameDir);
                        Log("kept " + own + " (its data is not all in larp's folder as it is)");
                    }
                }
                // A DataDir of our own elsewhere is never deleted (SafeDelete only deletes inside <home>\victory).
                if (oldLauncher && !Game.IsInside(oldData, own) && Directory.Exists(oldData))
                    Log("kept " + oldData + (allThere ? " (copied and checked; delete it yourself if you like)" : " (not all of it is in larp's folder as it is)"));
                if (oldLauncher)
                {
                    if (!closed()) throw new GameOpenException();
                    foreach (string f in new[] { "victory.exe", "victory.exe.old" })
                        SafeDelete(Path.Combine(Game.LauncherDir, f), false, gameDir);
                    foreach (string f in OldHomeFiles)
                        SafeDelete(Path.Combine(Settings.Home, f), false, gameDir);
                    // The old launcher's own logs (its LogDir).
                    string logs = Path.Combine(Settings.Home, "logs");
                    foreach (string f in OldLogFiles)
                        SafeDelete(Path.Combine(logs, f), false, gameDir);
                    if (Directory.Exists(logs) && Directory.GetFileSystemEntries(logs).Length == 0) SafeDelete(logs, true, gameDir);
                }
                r.Ok = true;
            }
            catch (GameOpenException e) { r.GameOpen = true; r.Error = e.Message; Log("waits: " + e.Message); }
            catch (Exception e)
            {
                r.Error = e.Message;
                Log("clean-up stopped (tried again at the next start): " + e.Message);
            }
            return r;
        }

        /// VIctory's keys out of the INI (the F1 menu's, the sync records, the picture and frame
        /// generation choices, the old folders...).
        public static void CleanSettings(Settings s)
        {
            foreach (string p in new[] { "F1.", "Sync." }) s.RemovePrefix(p);
            foreach (string k in new[] { "Dlss", "DlssHeldOff", "FrameGen", "FgType", "XRes", "Fps", "FpsLine", "Fullscreen", "WaterLight",
                                         "WaterLightFixed", "ReflectionEstimateOff", "RayTracing", "LowMemory", "ShowConsole", "Extra",
                                         "ExtraWritten", "WarmKind", "EditedAt", "StreamlineDir", "VictoryExe", "CacheDir", "DataDir",
                                         "LogDir", "ShaderTotal", "OwnFolders", "DefaultsFor", "FirstPlayNotice" })
                s.Remove(k);
            Log("settings.ini: VIctory's keys removed");
        }

        // ---- Step 4: saves elsewhere (only read) ----------------------------------------------

        /// A data folder with saves to offer.
        public sealed class Source
        {
            public string Data;      // <origin>\data
            public bool IsLarp;      // a larp
            public bool IsVodka;     // a Vodka (neither: VIctory-NVIDIA)
        }

        /// VIctory-NVIDIA's saves (%LOCALAPPDATA%\victory\data, and VICTORY_HOME's if set), or null.
        public static Source FindVictoryNvidia()
        {
            var places = new List<string> { Path.Combine(Game.VictoryNvidiaHome, "data") };
            string env = Environment.GetEnvironmentVariable("VICTORY_HOME");
            if (!string.IsNullOrEmpty(env)) places.Add(Path.Combine(env.TrimEnd((char)92), "data"));
            Source best = null;
            foreach (string d in places)
                if (HasSaves(d) && (best == null || SavedAt(d) > SavedAt(best.Data))) best = new Source { Data = d };
            return best;
        }

        /// Whether a folder is a larp install with saves: bin\larp.exe and data\<title>\saves.
        public static bool IsLarpWithSaves(string dir)
        {
            try
            {
                return File.Exists(Path.Combine(dir, @"bin\larp.exe")) && HasSaves(Path.Combine(dir, "data")) && !Game.SamePath(dir, Game.LarpDir);
            }
            catch (Exception) { return false; }
        }

        /// The saves beside a vodka.exe (data next to it: a portable one, or one unzipped with its data), or null.
        public static string VodkaDataIn(string dir)
        {
            string best = null;
            foreach (string sub in new[] { "", "bin" })
                try
                {
                    string at = Path.Combine(dir, sub), data = Path.Combine(at, "data");
                    if (!File.Exists(Path.Combine(at, "vodka.exe"))) continue;
                    foreach (string d in new[] { data, Path.Combine(dir, "data") })
                        if (Elsewhere(d) && HasSaves(d) && (best == null || SavedAt(d) > SavedAt(best))) best = d;
                }
                catch (Exception) { }
            return best;
        }

        /// Not a folder of this launcher's own.
        static bool Elsewhere(string data)
        {
            try
            {
                return !(Path.GetFullPath(data).TrimEnd((char)92) + (char)92).StartsWith(Path.GetFullPath(Settings.Home).TrimEnd((char)92) + (char)92, StringComparison.OrdinalIgnoreCase);
            }
            catch (Exception) { return false; }
        }

        /// Where Vodka's own launcher keeps the saves: the folder chosen there (paths.dataDir), or its own.
        static IEnumerable<string> VodkaDataPlaces()
        {
            string roaming = Environment.GetEnvironmentVariable("APPDATA");
            if (string.IsNullOrEmpty(roaming)) roaming = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            string own = Path.Combine(roaming, "app.skuza.vodka"), chosen = null;
            try
            {
                string f = Path.Combine(own, "launcher-config.json");
                if (File.Exists(f) && new FileInfo(f).Length < 1 << 20)
                {
                    var config = LarpVersions.Read(File.ReadAllText(f)) as Dictionary<string, object>;
                    object paths;
                    if (config != null && config.TryGetValue("paths", out paths) && paths is Dictionary<string, object>) chosen = Updater.Str((Dictionary<string, object>)paths, "dataDir");
                    if (!System.Text.RegularExpressions.Regex.IsMatch(chosen ?? "", @"^([A-Za-z]:[\\/]|\\\\[^\\/?.])")) chosen = null;   // (a whole path only)
                }
            }
            catch (Exception) { chosen = null; }
            if (!string.IsNullOrEmpty(chosen)) yield return chosen;
            yield return Path.Combine(own, "data");
        }

        static string Newest(List<string> datas, string but)
        {
            string best = null;
            foreach (string d in datas)
                if ((but == null || !Game.SamePath(d, but)) && (best == null || SavedAt(d) > SavedAt(best))) best = d;
            return best;
        }

        /// What step 4 offers: Vodka's newest saves, VIctory-NVIDIA's and larp's (each null if none), in that order.
        public static Source[] FindAll(double seconds)
        {
            var vodkas = new List<string>();
            foreach (string d in VodkaDataPlaces()) if (Elsewhere(d) && HasSaves(d)) vodkas.Add(d);
            Source larp = FindLarp(seconds, vodkas);
            string vodka = Newest(vodkas, null);
            return new[] { vodka == null ? null : new Source { Data = vodka, IsVodka = true }, FindVictoryNvidia(), larp };
        }

        /// The larp install with the newest saves: larp's own default folder (%LOCALAPPDATA%\larp\data,
        /// where it keeps them without LARP_DATA_DIR), and folders with bin\larp.exe in Downloads,
        /// Desktop, Documents and the launcher's parent folder, three levels down at most, for
        /// `seconds` at most. Null if none. (The Vodkas with saves met on the way go to `vodkas`.)
        public static Source FindLarp(double seconds, List<string> vodkas)
        {
            var until = DateTime.UtcNow.AddSeconds(seconds);
            var found = new List<string>();
            string own = Path.Combine(Game.LarpDefaultHome, "data");
            if (HasSaves(own)) found.Add(own);
            var roots = new List<string>();
            // (USERPROFILE read each time, so tests can point it elsewhere; the shell's own Desktop and
            // Documents too only when it is the real profile.)
            string real = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            string profile = Environment.GetEnvironmentVariable("USERPROFILE");
            if (string.IsNullOrEmpty(profile)) profile = real;
            if (!string.IsNullOrEmpty(profile))
                foreach (string n in new[] { "Downloads", "Desktop", "Documents" }) roots.Add(Path.Combine(profile, n));
            if (Game.SamePath(profile, real))
            {
                roots.Add(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory));
                roots.Add(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments));
            }
            try { roots.Add(Path.GetDirectoryName(Game.LauncherDir)); } catch (Exception) { }
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (string r in roots) Walk(r, 0, until, found, seen, vodkas);
            string best = Newest(found, Newest(vodkas, null));   // (Vodka may be set to larp's folder: offered once, as Vodka's)
            return best == null ? null : new Source { Data = best, IsLarp = true };
        }

        static void Walk(string dir, int depth, DateTime until, List<string> found, HashSet<string> seen, List<string> vodkas)
        {
            if (string.IsNullOrEmpty(dir) || DateTime.UtcNow > until || !seen.Add(dir)) return;
            try
            {
                if (!Directory.Exists(dir)) return;
                if ((File.GetAttributes(dir) & FileAttributes.ReparsePoint) != 0) return;
                if (File.Exists(Path.Combine(dir, "vodka.exe")) || File.Exists(Path.Combine(dir, @"bin\vodka.exe")))
                {
                    string data = VodkaDataIn(dir);
                    if (data != null) { vodkas.Add(data); return; }
                }
                if (IsLarpWithSaves(dir)) { found.Add(Path.Combine(dir, "data")); return; }
                if (depth >= 3) return;
                foreach (string d in Directory.EnumerateDirectories(dir))
                {
                    if (DateTime.UtcNow > until) return;
                    string name = Path.GetFileName(d);
                    if (name.StartsWith(".") || name.StartsWith("$")) continue;
                    Walk(d, depth + 1, until, found, seen, vodkas);
                }
            }
            catch (Exception) { }
        }

        /// Done once: the made-pipelines folder of larp before 1.1.7 (cache\pipelines\blobs) deleted.
        public const string OldBlobsFlag = "OldBlobsDeleted";
        /// Tried at most once a session.
        public static int OldBlobsTried;

        /// From larp 1.1.7 on, made pipelines live in cache\pipelines\blobs-windows-v1-<card>-<driver>-...
        /// and the old unscoped cache\pipelines\blobs is never read again (larp's release notes, #376):
        /// gigabytes for nothing. Only that one folder of our own cache, only with larp >= 1.1.7 here and
        /// no game of ours running. Returns true when there is nothing more to do (deleted or absent).
        public static bool DeleteOldBlobs()
        {
            try
            {
                Version v;
                if (!Engines.Active.IsLarp) return false;   // (larp's versions only: seen to when larp is used again)
                string larp = Game.LarpVersion;
                int dash = larp.IndexOf('-');
                if (dash > 0) larp = larp.Substring(0, dash);
                if (!Version.TryParse(larp, out v) || v < new Version(1, 1, 7)) return false;
                if (Game.AnyGameRunning()) return false;
                string key = ShaderFolder.ActiveKey;
                ShaderFolder.Require(key);
                string cache = Path.Combine(ShaderFolder.Root(key), "cache");
                string old = Path.Combine(cache, "pipelines", "blobs");
                if (!Directory.Exists(old)) return true;
                // A link would lead out of our folder: leave it.
                string link = LinkOnTheWay(old);
                if (link != null) { Log("kept " + old + " (a link on the way: " + link + ")"); return true; }
                LarpVersions.Clean(old);
                Log("deleted " + old + " (larp " + Game.LarpVersion + " no longer reads it)");
                return true;
            }
            catch (Exception e) { Log("old pipelines folder not deleted (tried again next start): " + e.Message); return false; }
        }

        public static void Log(string line)
        {
            try
            {
                Directory.CreateDirectory(Settings.Home);
                File.AppendAllText(Path.Combine(Settings.Home, "carpeta-propia.txt"), DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "  " + line + "\r\n");
            }
            catch (Exception) { }
        }
    }

    public sealed partial class Ui
    {
        /// The first start of 1.0.7: steps 1 to 3 (waiting for the games to close only when there is
        /// something to copy or delete), then step 4's card when our folder still has no saves.
        void MoveToLarp(Action then)
        {
            if (s.Has(Migration.Flag)) { OfferSavesOnce(then); return; }
            string oldData = Migration.OldData(s), newData = s.DataDir, gameDir = s.GameDir;
            bool oldLauncher = s.Has(Migration.OldLauncherFlag);
            // (Without settings of an earlier version nothing is deleted: only saves of ours to copy.)
            bool work = Migration.HasAnything(oldData) || (oldLauncher && (Directory.Exists(Migration.OldOwnHome)
                        || File.Exists(Path.Combine(Game.LauncherDir, "victory.exe")) || File.Exists(Path.Combine(Game.LauncherDir, "victory.exe.old"))));
            if (!work)
            {
                Migration.CleanSettings(s);
                s.Set(Migration.Flag, "1");
                SaveQuietly();
                OfferSavesOnce(then);
                return;
            }
            Migration.Busy = true;
            Action run = null;
            Border card = null;
            TextBlock state = null;
            run = () =>
            {
                if (Game.AnyGameRunning())
                {
                    // Step 1: saves may be being written, and a running victory.exe cannot be deleted.
                    if (card == null)
                    {
                        card = WelcomeCard(520);
                        var panel = new StackPanel();
                        panel.Children.Add(new TextBlock { Text = L.T("Cierra el juego para continuar", "Close the game to go on"), FontSize = 20, FontWeight = FontWeights.Bold, TextWrapping = TextWrapping.Wrap });
                        state = new TextBlock
                        {
                            Text = L.T("ItsNotPasttelito VI 1.0.7 usa larp. Antes de pasar tus partidas y quitar lo de VIctory que ya no se usa, cierra VIctory, VIctory-NVIDIA o larp (victory.exe / larp.exe). Sigue solo en cuanto se cierren.",
                                       "ItsNotPasttelito VI 1.0.7 runs on larp. Before your saves are moved over and VIctory's unused files go, close VIctory, VIctory-NVIDIA or larp (victory.exe / larp.exe). It goes on by itself once they close."),
                            Style = (Style)w.FindResource("Note"), FontSize = 13.5, Margin = new Thickness(0, 12, 0, 0),
                        };
                        panel.Children.Add(state);
                        card.Child = panel;
                    }
                    var t = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2) };
                    t.Tick += (o, e) => { t.Stop(); run(); };
                    t.Start();
                    return;
                }
                if (card != null) CloseWelcome();
                Dispatcher ui = w.Dispatcher;
                Task.Factory.StartNew(() => Migration.Move(oldData, newData, gameDir, oldLauncher)).ContinueWith(task => ui.BeginInvoke(new Action(() =>
                {
                    Migration.Result r = task.Exception == null ? task.Result : new Migration.Result { Error = task.Exception.GetBaseException().Message };
                    // A game opened meanwhile: wait for it again (what was copied is compared, not copied twice).
                    if (r.GameOpen) { run(); return; }
                    Migration.Busy = false;
                    if (r.Ok)
                    {
                        Migration.CleanSettings(s);
                        s.Set(Migration.Flag, "1");
                        SaveQuietly();
                    }
                    Refresh();
                    if (!r.Ok)
                    {
                        Migration.Log("not finished: " + r.Error);
                        Message(L.T("No se pudo terminar el cambio a larp", "The move to larp did not finish"),
                                L.T("Tus partidas siguen donde estaban. Se intentará otra vez la próxima vez que abras el launcher. Detalles en ",
                                    "Your saves stay where they were. It is tried again the next time the launcher opens. Details in ")
                                + Path.Combine(Settings.Home, "carpeta-propia.txt") + "\n\n" + r.Error);
                        then();
                        return;
                    }
                    if (r.Different > 0)
                        Message(L.T("Partidas conservadas", "Saves kept"),
                                L.T("La carpeta de larp ya tenía partidas distintas de las de tus versiones anteriores: no se copió encima y las viejas se dejaron donde estaban:\n",
                                    "larp's folder already had saves other than those of your earlier versions: nothing was copied over them, and the old ones stay where they were:\n") + r.OldData,
                                () => OfferSavesOnce(then));
                    else if (r.Copied > 0)
                        Message(L.T("Partidas copiadas", "Saves copied"),
                                L.T("Tus partidas de las versiones anteriores están ya en la carpeta de larp:\n", "Your saves of the earlier versions are now in larp's folder:\n") + s.DataDir,
                                () => OfferSavesOnce(then));
                    else OfferSavesOnce(then);
                })));
            };
            run();
        }

        /// Step 4 at the start, once, and only if a Vodka, VIctory-NVIDIA or larp with saves is found.
        void OfferSavesOnce(Action then)
        {
            if (s.Has(Migration.AskedFlag) || Migration.HasSaves(s.DataDir)) { then(); return; }
            s.Set(Migration.AskedFlag, "1");
            SaveQuietly();
            Dispatcher ui = w.Dispatcher;
            Task.Factory.StartNew(() => Migration.FindAll(6)).ContinueWith(t => ui.BeginInvoke(new Action(() =>
            {
                Migration.Source[] found = t.Exception == null ? t.Result : new Migration.Source[3];
                if (found[0] == null && found[1] == null && found[2] == null) { then(); return; }
                AskCopySaves(found[0], found[1], found[2], then);
            })));
        }

        /// Settings → "Copy saves from…": looks (a few seconds), then the same card.
        void CopySavesFromSettings()
        {
            Message(L.T("Buscando partidas…", "Looking for saves…"), L.T("Unos segundos.", "A few seconds."));
            dialogYes.IsEnabled = false;
            Dispatcher ui = w.Dispatcher;
            Task.Factory.StartNew(() => Migration.FindAll(6)).ContinueWith(t => ui.BeginInvoke(new Action(() =>
            {
                dialogYes.IsEnabled = true;
                CloseDialog(false);
                Migration.Source[] found = t.Exception == null ? t.Result : new Migration.Source[3];
                AskCopySaves(found[0], found[1], found[2], () => { Refresh(); BuildSettingsLater(); });
            })));
        }

        /// The card: copy from Vodka (first), from VIctory-NVIDIA, from larp, look for another folder, or not now; how to
        /// do it by hand. Only copies: the origin is never changed.
        void AskCopySaves(Migration.Source vodka, Migration.Source victory, Migration.Source larp, Action then)
        {
            Migration.Busy = true;
            var card = WelcomeCard(640);
            var panel = new StackPanel();
            panel.Children.Add(new TextBlock { Text = L.T("¿Copiar tus partidas?", "Copy your saves?"), FontSize = 20, FontWeight = FontWeights.Bold, TextWrapping = TextWrapping.Wrap });
            var found = new List<string>();
            if (vodka != null) found.Add("Vodka: " + vodka.Data);
            if (victory != null) found.Add("VIctory-NVIDIA: " + victory.Data);
            if (larp != null) found.Add((Game.SamePath(larp.Data, Path.Combine(Game.LarpDefaultHome, "data")) ? L.T("larp (o Vodka): ", "larp (or Vodka): ") : "larp: ") + larp.Data)   /* (vodka.exe run alone saves there too) */;
            panel.Children.Add(new TextBlock
            {
                Text = (found.Count > 0
                        ? L.T("Aún no tienes partidas aquí, y hay partidas en:\n", "You have no saves here yet, and there are saves in:\n") + string.Join("\n", found.ToArray()) + "\n\n"
                        : L.T("Aún no tienes partidas aquí, y no se encontraron otras. Si tienes Vodka o larp en otra carpeta, búscala.\n\n",
                              "You have no saves here yet, and none were found elsewhere. If you have Vodka or larp in another folder, look for it.\n\n"))
                       + L.T("Solo se copian: el origen no se mueve, no se borra ni se cambia. Tarda unos segundos.",
                             "They are only copied: the origin is not moved, deleted or changed. It takes a few seconds."),
                Style = (Style)w.FindResource("Note"), FontSize = 13.5, Margin = new Thickness(0, 12, 0, 0),
            });
            panel.Children.Add(new TextBlock
            {
                Text = L.T("A mano, con los juegos cerrados: copia el contenido de <origen>\\data\\7952987A\\ (saves, storage) a\n",
                           "By hand, with the games closed: copy what is in <origin>\\data\\7952987A\\ (saves, storage) to\n")
                       + Path.Combine(s.DataDir, "7952987A") + "\\\n" + L.T("O más tarde: Ajustes → Carpetas → Copiar partidas de…", "Or later: Settings → Folders → Copy saves from…"),
                Style = (Style)w.FindResource("Note"), FontSize = 12, Opacity = 0.75, Margin = new Thickness(0, 12, 0, 0),
            });
            var state = new TextBlock { FontSize = 13.5, Margin = new Thickness(0, 12, 0, 0), TextWrapping = TextWrapping.Wrap };
            var searchRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(-8, 8, 0, 0) };
            var row = new WrapPanel { HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 14, 0, 0) };
            panel.Children.Add(searchRow);
            panel.Children.Add(state);
            panel.Children.Add(row);
            card.Child = panel;
            Action finish = () => { Migration.Busy = false; CloseWelcome(); Refresh(); then(); };
            Action<string> copy = null;
            Action buttons = () =>
            {
                row.Children.Clear();
                row.Children.Add(CardButton(L.T("Ahora no", "Not now"), "Ghost", finish));
                searchRow.Children.Clear();
                searchRow.Children.Add(CardButton(L.T("Buscar carpeta de Vodka o larp…", "Find a Vodka or larp folder…"), "Ghost", () =>
                {
                    using (var d = new System.Windows.Forms.FolderBrowserDialog())
                    {
                        d.Description = L.T("Elige la carpeta de Vodka (la que tiene vodka.exe y data) o la de larp (la que tiene bin\\larp.exe y data).", "Pick the Vodka folder (the one with vodka.exe and data) or the larp one (with bin\\larp.exe and data).");
                        d.ShowNewFolderButton = false;
                        if (d.ShowDialog() != System.Windows.Forms.DialogResult.OK) return;
                        string dir = d.SelectedPath;
                        // (The Vodka folder, or its bin or data folder.)
                        string name = Path.GetFileName(dir.TrimEnd((char)92)).ToLowerInvariant(), vodkaData = Migration.VodkaDataIn(dir);
                        if (vodkaData == null && (name == "bin" || name == "data") && !Migration.IsLarpWithSaves(dir)) vodkaData = Migration.VodkaDataIn(Path.GetDirectoryName(dir.TrimEnd((char)92)));
                        if (vodkaData != null) { copy(vodkaData); return; }
                        // (The Larp folder, or its bin or data folder.)
                        if (!Migration.IsLarpWithSaves(dir))
                        {
                            string up = Path.GetDirectoryName(dir.TrimEnd((char)92));
                            if (up != null && Migration.IsLarpWithSaves(up)) dir = up;
                        }
                        if (!Migration.IsLarpWithSaves(dir))
                        {
                            state.Text = Game.SamePath(dir, Game.LarpDir)
                                ? L.T("Esa es la carpeta de larp de este launcher.", "That is this launcher's own larp folder.")
                                : L.T("Esa carpeta no tiene vodka.exe ni bin\\larp.exe con partidas en data\\.", "That folder has no vodka.exe or bin\\larp.exe with saves in data\\.");
                            return;
                        }
                        copy(Path.Combine(dir, "data"));
                    }
                }));
                if (larp != null) row.Children.Add(CardButton(L.T("Copiar de larp", "Copy from larp"), victory == null && vodka == null ? "Primary" : "Ghost", () => copy(larp.Data)));
                if (victory != null) row.Children.Add(CardButton(L.T("Copiar de VIctory-NVIDIA", "Copy from VIctory-NVIDIA"), vodka == null ? "Primary" : "Ghost", () => copy(victory.Data)));
                if (vodka != null) row.Children.Add(CardButton(L.T("Copiar de Vodka", "Copy from Vodka"), "Primary", () => copy(vodka.Data)));
            };
            Dispatcher ui = w.Dispatcher;
            copy = from =>
            {
                row.Children.Clear();
                searchRow.Children.Clear();
                if (Game.AnyGameRunning())
                {
                    // Its saves may be being written: the copy waits for the games to close.
                    state.Text = L.T("Cierra el juego (vodka.exe, victory.exe o larp.exe) para copiar…", "Close the game (vodka.exe, victory.exe or larp.exe) to copy…");
                    var t = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2) };
                    t.Tick += (o, e) => { t.Stop(); copy(from); };
                    t.Start();
                    return;
                }
                state.Text = L.T("Copiando…", "Copying…");
                string to = s.DataDir;
                Migration.Log("copy asked from " + from);
                Task.Factory.StartNew(() => { if (!Migration.HasSaves(from)) throw new IOException(L.T("ya no hay partidas en ", "there are no saves any more in ") + from); Directory.CreateDirectory(to); return Migration.CopySaves(from, to, () => !Game.AnyGameRunning()); }).ContinueWith(t => ui.BeginInvoke(new Action(() =>
                {
                    if (t.Exception != null)
                    {
                        string why = t.Exception.GetBaseException().Message;
                        Migration.Log("copy failed: " + why);
                        state.Text = L.T("No se pudo copiar (el origen no se cambió): ", "Could not copy (the origin was not changed): ") + why;
                        buttons();
                        return;
                    }
                    Migration.CopyResult n = t.Result;
                    if (n.Copied + n.Different + n.AlreadyThere == 0)
                    {
                        // (A drive taken out just now.)
                        state.Text = L.T("No se copió nada: ya no hay partidas en ", "Nothing was copied: there are no saves any more in ") + from;
                        buttons();
                        return;
                    }
                    state.Text = n.Different > 0
                        ? L.T("Ya tenías partidas distintas aquí: se dejaron como estaban (no se copió encima)." + (n.Copied > 0 ? " El resto se copió." : ""),
                              "You already had other saves here: left as they were (nothing copied over them)." + (n.Copied > 0 ? " The rest was copied." : ""))
                        : L.T("Listo: tus partidas están copiadas.", "Done: your saves are copied.");
                    row.Children.Add(CardButton(L.T("Continuar", "Continue"), "Primary", finish));
                })));
            };
            buttons();
        }

        Button CardButton(string text, string style, Action click)
        {
            Button b = WelcomeButton(text, style, click);
            b.FontSize = 13.5;
            b.Padding = new Thickness(16, 8, 16, 8);
            b.Margin = new Thickness(8, 6, 0, 0);
            return b;
        }
    }
}
