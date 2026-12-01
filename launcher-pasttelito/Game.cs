// ItsNotPasttelito VI - the game side: finding victory.exe and the title, the F1 menu's settings
// file (shared with the game: what the launcher sets, F1 can change, and back), starting
// `victory play`, watching it, and telling when shaders should be made again.
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace Pasttelito
{
    public static class Game
    {
        public const string TitleExe = "game_scarlett_master.exe";

        // ---- Where things are ----------------------------------------------------------------

        /// VIctory-NVIDIA's folder: %LOCALAPPDATA%\victory, or VICTORY_HOME when the user set it
        /// (only the starts' own environment gets ours, never the launcher's). Ours until v1.0.2;
        /// now only copied from once (OwnHome).
        public static string LegacyHome
        {
            get
            {
                string named = Environment.GetEnvironmentVariable("VICTORY_HOME");
                if (!string.IsNullOrEmpty(named)) return named.TrimEnd(Slash);
                return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "victory");
            }
        }

        const string OursSuffix = "-ItsNotPasttelito";
        const char Slash = (char)92;

        /// Our own victory folder, given to every victory.exe we start as VICTORY_HOME (the F1
        /// restart inherits it): %LOCALAPPDATA%\ItsNotPasttelito\victory. A VICTORY_HOME the user
        /// set (another drive, for room) gets ours beside it: <that folder>-ItsNotPasttelito.
        /// Never VIctory-NVIDIA's own, whatever PASTTELITO_HOME names.
        public static string VictoryHome
        {
            get
            {
                string named = Environment.GetEnvironmentVariable("VICTORY_HOME");
                string own = !string.IsNullOrEmpty(named) && Environment.GetEnvironmentVariable("PASTTELITO_HOME") == null
                    ? named.TrimEnd(Slash) + OursSuffix
                    : Path.Combine(Settings.Home, "victory");
                return SamePath(own, LegacyHome) ? own + OursSuffix : own;
            }
        }

        public static bool SamePath(string a, string b)
        {
            try { return string.Equals(Path.GetFullPath(a).TrimEnd(Slash), Path.GetFullPath(b).TrimEnd(Slash), StringComparison.OrdinalIgnoreCase); }
            catch (Exception) { return false; }
        }

        /// The F1 menu's file (apps\victory\src\play.rs: `victory-settings.txt` in the home).
        public static string MenuFile { get { return Path.Combine(VictoryHome, "victory-settings.txt"); } }

        public static string LauncherDir
        {
            get { return Path.GetDirectoryName(Process.GetCurrentProcess().MainModule.FileName); }
        }

        /// victory.exe: the one the settings name, else beside the launcher.
        public static string FindVictory(Settings s)
        {
            string named = s.Get("VictoryExe", "");
            if (named.Length > 0 && File.Exists(named)) return Path.GetFullPath(named);
            string beside = Path.Combine(LauncherDir, "victory.exe");
            if (File.Exists(beside)) return beside;
            return null;
        }

        public static string TitlePath(Settings s)
        {
            return s.GameDir.Length == 0 ? "" : Path.Combine(s.GameDir, TitleExe);
        }

        /// Whether a folder is the game's: the title's executable in it. `why`: what is missing.
        public static bool IsGameFolder(string dir, out string why)
        {
            why = "";
            if (string.IsNullOrEmpty(dir) || !Directory.Exists(dir)) { why = L.T("La carpeta no existe.", "The folder does not exist."); return false; }
            if (!File.Exists(Path.Combine(dir, TitleExe)))
            {
                why = L.T("No está " + TitleExe + " en esa carpeta. Elige la carpeta del juego (la que lo tiene).",
                          "There is no " + TitleExe + " in that folder. Pick the game's folder (the one that has it).");
                return false;
            }
            return true;
        }

        /// The game's own pictures, read where they are (nothing is copied).
        public static string Art(Settings s, string name)
        {
            if (s.GameDir.Length == 0) return null;
            string p = Path.Combine(s.GameDir, name);
            return File.Exists(p) ? p : null;
        }

        // ---- NVIDIA's and AMD's files ------------------------------------------------------------
        // victory.exe asks for them itself only in a console of its own (the F1 menu's and the
        // warm-up's restarts open one); the launcher asks first, in its window, and either gets them
        // or leaves victory.exe's own "declined" mark (play.rs: `<home>\nvidia-sdk\declined`,
        // `<home>\amd-fidelityfx\declined`), so that console never asks. `get-dlss`/`get-fsr` remove it.

        public static string NvidiaDeclined { get { return Path.Combine(VictoryHome, @"nvidia-sdk\declined"); } }
        public static string AmdDeclined { get { return Path.Combine(VictoryHome, @"amd-fidelityfx\declined"); } }

        public static void Decline(string mark, string command)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(mark));
                File.WriteAllText(mark, "asked once (ItsNotPasttelito VI); `victory " + command + "` fetches them\r\n");
            }
            catch (Exception) { }
        }

        static readonly string[] FsrFiles = { "amd_fidelityfx_loader_dx12.dll", "amd_fidelityfx_framegeneration_dx12.dll" };

        /// The folder with AMD's FSR 3 files, as play.rs looks for them, or null.
        public static string FindFsr(string victory)
        {
            var places = new List<string>();
            places.Add(Path.Combine(VictoryHome, "amd-fidelityfx"));
            // (VIctory-NVIDIA's download too: only read, so nobody downloads them twice.)
            places.Add(Path.Combine(LegacyHome, "amd-fidelityfx"));
            if (victory != null)
            {
                string here = Path.GetDirectoryName(victory);
                places.Add(Path.Combine(here, "fidelityfx"));
                places.Add(Path.Combine(here, @"amd-sdk\FidelityFX\bin"));
                places.Add(here);
            }
            foreach (string p in places)
            {
                bool all = true;
                foreach (string f in FsrFiles) if (!File.Exists(Path.Combine(p, f))) { all = false; break; }
                if (all) return p;
            }
            return null;
        }

        static bool HasStreamline(string dir)
        {
            return !string.IsNullOrEmpty(dir) && File.Exists(Path.Combine(dir, "sl.interposer.dll"));
        }

        /// The folder with NVIDIA's DLSS files, as play.rs looks for them, or null.
        public static string FindStreamline(Settings s, string victory)
        {
            var places = new List<string>();
            places.Add(s.StreamlineDir);
            places.Add(Path.Combine(VictoryHome, @"nvidia-sdk\Streamline\bin\x64"));
            places.Add(Path.Combine(LegacyHome, @"nvidia-sdk\Streamline\bin\x64"));
            if (victory != null)
            {
                string here = Path.GetDirectoryName(victory);
                places.Add(Path.Combine(here, @"nvidia-sdk\Streamline\bin\x64"));
                places.Add(here);
            }
            foreach (string p in places) if (HasStreamline(p)) return p;
            return null;
        }

        // ---- The F1 menu's file --------------------------------------------------------------

        /// Its lines in order, `VICTORY_...` ones only (later lines win, as play.rs reads them).
        static List<KeyValuePair<string, string>> ReadMenu()
        {
            var list = new List<KeyValuePair<string, string>>();
            try
            {
                if (!File.Exists(MenuFile)) return list;
                foreach (string raw in File.ReadAllLines(MenuFile))
                {
                    int eq = raw.IndexOf('=');
                    if (eq <= 0) continue;
                    string k = raw.Substring(0, eq).Trim(), v = raw.Substring(eq + 1).Trim();
                    if (!k.StartsWith("VICTORY_")) continue;
                    list.RemoveAll(p => p.Key == k);
                    list.Add(new KeyValuePair<string, string>(k, v));
                }
            }
            catch (Exception) { }
            return list;
        }

        static string Find(List<KeyValuePair<string, string>> menu, string key)
        {
            for (int i = menu.Count - 1; i >= 0; i--) if (menu[i].Key == key) return menu[i].Value;
            return null;
        }

        /// This start has no NVIDIA files: DLSS (and with it frame generation) is written off.
        public static bool DlssHeldOff;
        /// This PC's card runs DLSS (an NVIDIA RTX); set once the card is known.
        public static bool CardHasDlss = true;

        /// What the launcher puts in the menu's file before each start (empty: unset, the layer's default).
        static List<KeyValuePair<string, string>> Ours(Settings s, bool record = true)
        {
            var o = new List<KeyValuePair<string, string>>();
            Action<string, string> add = (k, v) => o.Add(new KeyValuePair<string, string>(k, v));
            add("VICTORY_MENU_CONSOLE", s.Console);
            add("VICTORY_MENU_RES", s.XRes);
            string dlss = DlssHeldOff || (!record && s.Get("DlssHeldOff", "") == "1") ? "off" : s.Dlss;
            if (record) s.Set("DlssHeldOff", DlssHeldOff ? "1" : "");
            add("VICTORY_MENU_DLSS", dlss);
            // Series S picture (T1 63b902f): its saved size would choose the DLSS mode over the
            // launcher's, so it follows the launcher's mode (quality 720, balanced 626, performance 540;
            // 720 without DLSS; no 1080: DLAA stops the Series S title at the boot screens, play.rs
            // S_SIZES). F1 changes both and the launcher reads DLSS back.
            add("VICTORY_MENU_S_RES", dlss == "balanced" ? "626" : dlss == "performance" ? "540" : dlss == "ultraperformance" ? "360" : "720");
            add("VICTORY_MENU_FRAMEGEN", s.FrameGen.ToString());
            add("VICTORY_MENU_FG_TYPE", s.FgType);
            add("VICTORY_MENU_FPS", s.Fps.ToString());
            add("VICTORY_FPS_LINE", s.FpsLine ? "1" : "0");
            add("VICTORY_FULLSCREEN", s.Fullscreen ? "1" : "");
            add("VICTORY_WATER_LIGHT", s.WaterLight ? "" : "0"); // (since T1 64d4931: empty = on, 0 = off)
            add("VICTORY_BVH_BUILDER", s.RayTracing ? "1" : "");
            add("VICTORY_LEVELS_ON_DEMAND", s.LowMemory ? "1" : "0");
            foreach (F1Item i in F1Item.Every)
            {
                string v = s.F1(i.Var);
                if (v != null && i.Allows(v)) add(i.Var, v);
            }
            foreach (var kv in ExtraPairs(s.Extra)) add(kv.Key, kv.Value);
            return o;
        }

        /// "NAME=value" pairs of the advanced field (VICTORY_ names only; others are ignored).
        public static List<KeyValuePair<string, string>> ExtraPairs(string extra)
        {
            var list = new List<KeyValuePair<string, string>>();
            foreach (string part in (extra ?? "").Split(new[] { ' ', '\n', '\r', '\t', ';' }, StringSplitOptions.RemoveEmptyEntries))
            {
                int eq = part.IndexOf('=');
                if (eq <= 0) continue;
                string k = part.Substring(0, eq).Trim().ToUpperInvariant();
                if (!k.StartsWith("VICTORY_") || k.StartsWith("VICTORY_MENU_")) continue;
                bool ok = true;
                foreach (char c in k) if (!(char.IsLetterOrDigit(c) || c == '_')) ok = false;
                if (ok) list.Add(new KeyValuePair<string, string>(k, part.Substring(eq + 1).Trim()));
            }
            return list;
        }

        /// victory.exe's exit codes for F1's restart handed to the launcher
        /// (crates\victory-gpu\src\host\menu.rs LAUNCHER_RESTART, LAUNCHER_RESTART_PRELOAD).
        public const int RestartExit = 7570, RestartPreloadExit = 7571;

        /// The restart F1 asked for in VICTORY_HOME\launcher-restart.txt ("restart", "preload"),
        /// taken (the file deleted); null without one from the last two minutes.
        public static string TakeRestartRequest()
        {
            try
            {
                string f = Path.Combine(VictoryHome, "launcher-restart.txt");
                if (!File.Exists(f)) return null;
                bool fresh = (DateTime.UtcNow - File.GetLastWriteTimeUtc(f)).TotalMinutes < 2;
                string what = File.ReadAllText(f).Trim();
                File.Delete(f);
                return fresh ? what : null;
            }
            catch (Exception) { return null; }
        }

        /// Each line as the launcher last wrote it to the menu's file (in the INI).
        const string SyncPrefix = "Sync.";

        /// Writes the launcher's choices into the menu's file, keeping every other line there
        /// (what F1 saved), and taking out advanced switches the launcher put in before and
        /// no longer has.
        public static void PushMenu(Settings s)
        {
            var menu = ReadMenu();
            var ours = Ours(s);
            var oursKeys = new HashSet<string>();
            foreach (var kv in ours) oursKeys.Add(kv.Key);
            foreach (string gone in s.Get("ExtraWritten", "").Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries))
                if (!oursKeys.Contains(gone)) menu.RemoveAll(p => p.Key == gone);
            foreach (var kv in ours)
            {
                string k = kv.Key;
                menu.RemoveAll(p => p.Key == k);
                menu.Add(kv);
                s.Set(SyncPrefix + k, kv.Value);
            }
            var extraKeys = new List<string>();
            foreach (var kv in ExtraPairs(s.Extra)) extraKeys.Add(kv.Key);
            s.Set("ExtraWritten", string.Join(",", extraKeys.ToArray()));
            var sb = new StringBuilder("# Saved by the F1 menu; applied over the play settings at every start (an empty value: unset).\r\n");
            sb.Append("# (ItsNotPasttelito VI writes its choices here too before each start.)\r\n");
            foreach (var kv in menu) sb.Append(kv.Key).Append('=').Append(kv.Value).Append("\r\n");
            Directory.CreateDirectory(VictoryHome);
            string tmp = MenuFile + ".tmp";
            File.WriteAllText(tmp, sb.ToString(), new UTF8Encoding(false));
            if (File.Exists(MenuFile)) File.Delete(MenuFile);
            File.Move(tmp, MenuFile);
        }

        /// Reads back what F1 changed in the game (after it closes, and at the launcher's start),
        /// line by line against what the launcher last wrote there ("Sync." in the INI):
        /// - a line still as the launcher wrote it keeps the launcher's value (changed in Settings
        ///   since, it is not undone by the file's old one);
        /// - a line F1 changed comes back, unless the launcher changed the same choice after F1
        ///   last saved the file (Settings or the main screen while the game ran: "EditedAt");
        /// - no record yet (first start of this version): the file comes back only if it is newer
        ///   than the INI this launcher read, else the INI's choices stand;
        /// - the launcher's always-written console line missing: F1's RESET (it deletes the file;
        ///   a save after it writes only rows changed since), so the launcher's choices go back to
        ///   this PC's defaults (`hw` given) and only what F1 saved after the reset comes back.
        public static void PullMenu(Settings s, Hardware hw = null)
        {
            var m = ReadMenu();
            bool synced = s.Has(SyncPrefix + "VICTORY_MENU_CONSOLE");
            bool reset = synced && Find(m, "VICTORY_MENU_CONSOLE") == null;
            if (reset)
            {
                if (hw != null) s.ApplyDefaultsFor(hw);
                s.RemovePrefix(SyncPrefix);
                s.Set("DlssHeldOff", "");
            }
            if (m.Count == 0) return;
            DateTime fileAt = DateTime.MinValue;
            try { fileAt = File.GetLastWriteTimeUtc(MenuFile); } catch (Exception) { }
            if (!synced && !reset && s.LoadedFileTimeUtc > DateTime.MinValue && fileAt <= s.LoadedFileTimeUtc)
            {
                // The INI was written after the file: its choices are the newer ones.
                foreach (var p in m) s.Set(SyncPrefix + p.Key, p.Value);
                return;
            }
            if (!reset)
            {
                var now = new Dictionary<string, string>();
                foreach (var kv in Ours(s, false)) now[kv.Key] = kv.Value;
                long edited;
                bool launcherLater = long.TryParse(s.Get("EditedAt", ""), out edited) && edited > fileAt.Ticks;
                m.RemoveAll(p =>
                {
                    string was = s.Get(SyncPrefix + p.Key, null);
                    if (was == p.Value) return true;
                    string mine;
                    return launcherLater && was != null && now.TryGetValue(p.Key, out mine) && mine != was;
                });
            }
            foreach (var p in m) s.Set(SyncPrefix + p.Key, p.Value);
            string v;
            if ((v = Find(m, "VICTORY_MENU_CONSOLE")) == "series-s" || v == "series-x") s.Console = v;
            v = Find(m, "VICTORY_MENU_RES"); if (v == "1440" || v == "1080to1440" || v == "4k") s.XRes = v;
            // DLSS written off for a start without NVIDIA's files: that "off" (and the frame
            // generation it turned off) is not the player's choice; with a record, such a line is
            // as the launcher wrote it and never gets here.
            bool heldOff = s.Get("DlssHeldOff", "") == "1" && !synced;
            v = Find(m, "VICTORY_MENU_DLSS"); if ((v == "off" && !heldOff) || v == "dlaa" || v == "quality" || v == "balanced" || v == "performance" || v == "ultraperformance") s.Dlss = v;
            int n;
            v = Find(m, "VICTORY_MENU_FRAMEGEN"); if (!heldOff && v != null && int.TryParse(v, out n) && n >= 0 && n <= 6) s.FrameGen = n == 1 ? 2 : n;
            v = Find(m, "VICTORY_MENU_FG_TYPE"); if (v == "auto" || v == "dlss" || v == "fsr" || v == "fsr4") s.FgType = v;
            v = Find(m, "VICTORY_MENU_FPS"); if (v != null && int.TryParse(v, out n) && n >= 1 && n <= 1000) s.Fps = n;
            v = Find(m, "VICTORY_FPS_LINE"); if (v != null) s.FpsLine = v != "0";
            v = Find(m, "VICTORY_FULLSCREEN"); if (v != null) s.Fullscreen = v == "1";
            v = Find(m, "VICTORY_WATER_LIGHT"); if (v != null) s.WaterLight = v != "0";
            v = Find(m, "VICTORY_BVH_BUILDER"); if (v != null) s.RayTracing = v == "1";
            v = Find(m, "VICTORY_LEVELS_ON_DEMAND"); if (v != null) s.LowMemory = v == "1";
            foreach (F1Item i in F1Item.Every)
            {
                v = Find(m, i.Var);
                if (v != null && i.Allows(v)) s.SetF1(i.Var, v);
            }
        }

        // ---- Saves -----------------------------------------------------------------------------

        /// Before each start, a copy of the saves (every title's `saves` and `storage` under the
        /// data folder) into the launcher's folder, the newest ten kept: a bad start or update
        /// cannot take a game's progress with it. Small (the game's saves are a few MB).
        public static void BackupSaves(Settings s)
        {
            try
            {
                if (!Directory.Exists(s.DataDir)) return;
                string root = Path.Combine(Settings.Home, "copias-partidas");
                string to = Path.Combine(root, DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss"));
                bool any = false;
                foreach (string title in Directory.GetDirectories(s.DataDir))
                    foreach (string part in new[] { "saves", "storage" })
                    {
                        string from = Path.Combine(title, part);
                        if (!Directory.Exists(from)) continue;
                        CopyTree(from, Path.Combine(to, Path.GetFileName(title), part));
                        any = true;
                    }
                if (!any) return;
                var old = new List<string>(Directory.GetDirectories(root));
                old.Sort(StringComparer.Ordinal);
                for (int i = 0; i < old.Count - 10; i++)
                    try { Directory.Delete(old[i], true); } catch (Exception) { }
            }
            catch (Exception) { /* a copy that could not be made does not stop the game */ }
        }

        static void CopyTree(string from, string to)
        {
            Directory.CreateDirectory(to);
            foreach (string f in Directory.GetFiles(from)) File.Copy(f, Path.Combine(to, Path.GetFileName(f)), true);
            foreach (string d in Directory.GetDirectories(from)) CopyTree(d, Path.Combine(to, Path.GetFileName(d)));
        }

        // ---- Starting ------------------------------------------------------------------------

        static string Quote(string arg)
        {
            return "\"" + arg.Replace("\"", "\\\"") + "\"";
        }

        /// The console log of a hidden start (what victory.exe prints; the game's own log is in
        /// VictoryHome\logs).
        public static string ConsoleLog(Settings s, bool preload)
        {
            Directory.CreateDirectory(s.LogDir);
            return Path.Combine(s.LogDir, preload ? "compilar-shaders.txt" : "consola-ultimo-inicio.txt");
        }

        /// Starts `victory play` for the title (`preload`: shaders first, as F1's PRELOAD SHADERS
        /// does, then the game). Hidden starts write what it prints into a file. Returns the
        /// process started (cmd.exe for a hidden one), or throws with the reason.
        public static Process Start(Settings s, string victory, bool preload)
        {
            string title = TitlePath(s);
            if (!File.Exists(title)) throw new InvalidOperationException(L.T("No se encuentra el juego: ", "The game is not found: ") + title);
            if (victory == null) throw new InvalidOperationException(L.T("Falta victory.exe junto al launcher.", "victory.exe is missing beside the launcher."));
            BackupSaves(s);
            TakeRestartRequest(); // (one left from a restart this launcher did not see: not for this start)
            // Without NVIDIA's files (declined), DLSS is written off for this start: play.rs fetches them
            // on its own when the menu's file names a DLSS mode (T1). The launcher keeps its choice.
            // A card without DLSS (not an RTX) is the same with NVIDIA's files got anyway: written off too.
            DlssHeldOff = !CardHasDlss || FindStreamline(s, victory) == null;
            PushMenu(s);
            s.Save();

            var args = new StringBuilder("play ").Append(Quote(title));
            // Frame generation off: not made ready either, so its memory goes to textures and no
            // AMD files are asked for (F1 can still turn it on: the restart reads the menu's file).
            if (s.FrameGen == 0) args.Append(" --no-framegen-ready");
            if (preload) args.Append(" --preload");

            bool hidden = preload || !s.ShowConsole;
            ProcessStartInfo psi;
            if (hidden)
            {
                string log = ConsoleLog(s, preload);
                try { File.WriteAllText(log, ""); } catch (Exception) { }
                // stdin from NUL: victory.exe then asks nothing (its questions wait for a key).
                psi = new ProcessStartInfo(Environment.ExpandEnvironmentVariables(@"%SystemRoot%\System32\cmd.exe"),
                    "/d /s /c \"" + Quote(victory) + " " + args + " <nul >" + Quote(log) + " 2>&1\"");
                psi.CreateNoWindow = true;
            }
            else
            {
                psi = new ProcessStartInfo(victory, args.ToString());
                psi.CreateNoWindow = false;
            }
            psi.UseShellExecute = false;
            psi.WorkingDirectory = Path.GetDirectoryName(victory);

            OwnSurroundings(psi);
            psi.EnvironmentVariables["VICTORY_GAME_DIR"] = s.GameDir;
            psi.EnvironmentVariables["VICTORY_CACHE_DIR"] = s.CacheDir;
            psi.EnvironmentVariables["VICTORY_DATA_DIR"] = s.DataDir;
            psi.EnvironmentVariables["VICTORY_LOG"] = "info";
            // F1's SAVE AND RESTART / PRELOAD hand the restart to this launcher while it is open
            // (exit code RestartExit / RestartPreloadExit): no console, our start with our settings.
            psi.EnvironmentVariables["VICTORY_LAUNCHER_RESTART"] = Process.GetCurrentProcess().Id.ToString();
            string sl = FindStreamline(s, victory);
            if (sl != null) psi.EnvironmentVariables["VICTORY_STREAMLINE_DIR"] = sl;
            string fsr = FindFsr(victory);
            if (fsr != null) psi.EnvironmentVariables["VICTORY_FIDELITYFX_DIR"] = fsr;
            Directory.CreateDirectory(s.CacheDir);
            Directory.CreateDirectory(s.DataDir);
            return Process.Start(psi);
        }

        /// Runs `victory <command>` hidden, what it prints into `log` (get-dlss, get-fsr).
        public static Process RunTool(Settings s, string victory, string command, string log)
        {
            try { File.WriteAllText(log, ""); } catch (Exception) { }
            var psi = new ProcessStartInfo(Environment.ExpandEnvironmentVariables(@"%SystemRoot%\System32\cmd.exe"),
                "/d /s /c \"" + Quote(victory) + " " + command + " <nul >" + Quote(log) + " 2>&1\"");
            psi.CreateNoWindow = true;
            psi.UseShellExecute = false;
            psi.WorkingDirectory = Path.GetDirectoryName(victory);
            OwnSurroundings(psi);
            return Process.Start(psi);
        }

        /// A start's surroundings: no VICTORY_ left from elsewhere, and our own folder as its home
        /// (its settings, caches, logs and SDKs: never VIctory-NVIDIA's).
        internal static void OwnSurroundings(ProcessStartInfo psi)
        {
            var drop = new List<string>();
            foreach (System.Collections.DictionaryEntry e in Environment.GetEnvironmentVariables())
            {
                string k = Convert.ToString(e.Key);
                if (k.StartsWith("VICTORY_", StringComparison.OrdinalIgnoreCase)) drop.Add(k);
            }
            foreach (string k in drop) psi.EnvironmentVariables.Remove(k);
            Directory.CreateDirectory(VictoryHome);
            psi.EnvironmentVariables["VICTORY_HOME"] = VictoryHome;
        }

        /// Ends a start and every process under it (a preload's helpers too). What a preload made is kept.
        public static void KillTree(Process p)
        {
            if (p == null) return;
            try
            {
                if (p.HasExited) return;
                var k = new ProcessStartInfo(Environment.ExpandEnvironmentVariables(@"%SystemRoot%\System32\taskkill.exe"), "/T /F /PID " + p.Id);
                k.CreateNoWindow = true; k.UseShellExecute = false;
                using (var t = Process.Start(k)) t.WaitForExit(10000);
            }
            catch (Exception) { }
        }

        // ---- Is it running ---------------------------------------------------------------------

        [DllImport("kernel32.dll", SetLastError = true)]
        static extern IntPtr OpenProcess(uint access, bool inherit, int pid);
        [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        static extern bool QueryFullProcessImageName(IntPtr process, int flags, StringBuilder name, ref int size);
        [DllImport("kernel32.dll")]
        static extern bool CloseHandle(IntPtr h);

        static string ImagePath(int pid)
        {
            IntPtr h = OpenProcess(0x1000 /* QUERY_LIMITED_INFORMATION */, false, pid);
            if (h == IntPtr.Zero) return null;
            try
            {
                var sb = new StringBuilder(1024);
                int size = sb.Capacity;
                return QueryFullProcessImageName(h, 0, sb, ref size) ? sb.ToString() : null;
            }
            finally { CloseHandle(h); }
        }

        /// The processes of this very victory.exe (the game, a restart from F1, a preload's helpers).
        /// The game's newest log says it is starting itself again (play.rs/menu.rs `restart` writes
        /// "settings menu: restarting" just before it ends), within the last half minute.
        public static bool RestartAnnounced()
        {
            try
            {
                var dir = new DirectoryInfo(Path.Combine(VictoryHome, "logs"));
                FileInfo newest = null;
                foreach (FileInfo f in dir.GetFiles("victory-nvidia-play-*.log"))
                    if (newest == null || f.LastWriteTimeUtc > newest.LastWriteTimeUtc) newest = f;
                if (newest == null || (DateTime.UtcNow - newest.LastWriteTimeUtc).TotalSeconds > 30) return false;
                using (var fs = new FileStream(newest.FullName, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                {
                    long from = Math.Max(0, fs.Length - 16384);
                    fs.Seek(from, SeekOrigin.Begin);
                    var buf = new byte[fs.Length - from];
                    int n = fs.Read(buf, 0, buf.Length);
                    return System.Text.Encoding.UTF8.GetString(buf, 0, n).Contains("settings menu: restarting");
                }
            }
            catch (Exception) { return false; }
        }

        public static List<Process> Running(string victory)
        {
            var list = new List<Process>();
            if (victory == null) return list;
            string name = Path.GetFileNameWithoutExtension(victory);
            foreach (Process p in Process.GetProcessesByName(name))
            {
                string path = null;
                try { path = ImagePath(p.Id); } catch (Exception) { }
                if (path != null && string.Equals(Path.GetFullPath(path), victory, StringComparison.OrdinalIgnoreCase)) list.Add(p);
                else p.Dispose();
            }
            return list;
        }
    }

    /// When to make shaders again: never made, or this victory.exe / the title / the graphics
    /// driver changed since, or the game wrote down pipelines (new places) not made yet.
    public sealed class ShaderState
    {
        public bool Needed;
        public bool FirstTime;
        public string Reason = "";
        public int NewPipelines;

        static string StateFile { get { return Path.Combine(Settings.Home, "shaders-state.ini"); } }

        static string FileStamp(string path)
        {
            try
            {
                var f = new FileInfo(path);
                return f.Exists ? path.ToLowerInvariant() + "|" + f.Length + "|" + f.LastWriteTimeUtc.Ticks : "";
            }
            catch (Exception) { return ""; }
        }

        /// The `victory fingerprint` being asked now (0: none): it is not the game.
        public static volatile int AskingPid;

        static string FingerprintFile { get { return Path.Combine(Settings.Home, "shaders-fingerprint.txt"); } }

        /// What the shaders made for this victory.exe depend on (`victory fingerprint`: the
        /// translator with its settings, the driver, the card), as VIctory-NVIDIA's cache keys on
        /// it: a new victory.exe whose translator did not change keeps its shaders. Asked once
        /// per victory.exe, driver and cache folder (kept in shaders-fingerprint.txt); if it
        /// cannot be asked, the file's own stamp stands in (any new victory.exe counts as new).
        static string Fingerprint(Settings s, string victory, Hardware hw)
        {
            string exe = FileStamp(victory ?? "");
            if (exe.Length == 0) return exe;
            string of = exe + "#" + hw.DriverVersion + "#" + s.CacheDir.ToLowerInvariant();
            try
            {
                if (File.Exists(FingerprintFile))
                {
                    string[] kept = File.ReadAllLines(FingerprintFile);
                    if (kept.Length == 2 && kept[0] == of) return "fp:" + kept[1];
                }
                var psi = new ProcessStartInfo(victory, "fingerprint");
                psi.CreateNoWindow = true;
                psi.UseShellExecute = false;
                psi.RedirectStandardOutput = true;
                psi.RedirectStandardError = true;
                psi.RedirectStandardInput = true;
                psi.WorkingDirectory = Path.GetDirectoryName(victory);
                Game.OwnSurroundings(psi);
                psi.EnvironmentVariables["VICTORY_GAME_DIR"] = s.GameDir;
                psi.EnvironmentVariables["VICTORY_CACHE_DIR"] = s.CacheDir;
                using (var p = Process.Start(psi))
                try
                {
                    AskingPid = p.Id;
                    p.StandardInput.Close();
                    var err = p.StandardError.ReadToEndAsync();
                    var read = p.StandardOutput.ReadToEndAsync();
                    if (!p.WaitForExit(60000)) { try { p.Kill(); } catch (Exception) { } return exe; }
                    err.Wait(5000);
                    string text = read.Wait(5000) ? read.Result : "";
                    string fp = "";
                    foreach (string line in text.Split('\n'))
                    {
                        string t = line.Trim();
                        if (t.Length == 16 && System.Text.RegularExpressions.Regex.IsMatch(t, "^[0-9a-f]{16}$")) fp = t;
                    }
                    if (p.ExitCode != 0 || fp.Length == 0) return exe;
                    Directory.CreateDirectory(Settings.Home);
                    File.WriteAllText(FingerprintFile, of + "\n" + fp, new UTF8Encoding(false));
                    return "fp:" + fp;
                }
                finally { AskingPid = 0; }
            }
            catch (Exception) { return exe; }
        }

        /// What a preload depends on, in one line.
        public static string Stamp(Settings s, string victory, Hardware hw)
        {
            // (With the switches the translations depend on that the launcher can change.)
            return Fingerprint(s, victory, hw) + "#" + FileStamp(Game.TitlePath(s)) + "#" + hw.DriverVersion + "#" + s.CacheDir.ToLowerInvariant()
                + "#" + (s.F1("VICTORY_EARLY_DEPTH") ?? "1") + "#" + s.Extra.Replace("\r", "").Replace("\n", " ").Trim()
                // Full light and shadows (in the shader cache's key): only when turned off, so that
                // the stamps of everyone who leaves it on stay as they were.
                + (string.IsNullOrEmpty(s.F1(F1Item.FullLight.Var)) ? "" : "#ww=" + s.F1(F1Item.FullLight.Var))
                // Ray tracing turns VICTORY_BVH_NO_HIT off (in the key): only matters with that in Extra.
                + (s.RayTracing && Game.ExtraPairs(s.Extra).FindLast(p => p.Key == "VICTORY_BVH_NO_HIT").Value == "1" ? "#rt" : "");
        }

        /// The cache was copied whole to a new folder: the record names the new one, the rest of
        /// it (exe, title, driver, switches) still has to match for the shaders to count as made.
        public static void MovedCache(string from, string to)
        {
            try
            {
                if (!File.Exists(StateFile)) return;
                string saved = File.ReadAllText(StateFile).Trim();
                // (As the INI wrote it, or the same folder written another way: "\" at the end, full path.)
                string b = "#" + to.ToLowerInvariant() + "#";
                string full = from;
                try { full = Path.GetFullPath(from); } catch (Exception) { }
                foreach (string f in new[] { from, from.TrimEnd((char)92), full, full.TrimEnd((char)92) })
                {
                    string a = "#" + f.ToLowerInvariant() + "#";
                    if (!saved.Contains(a)) continue;
                    File.WriteAllText(StateFile, saved.Replace(a, b), new UTF8Encoding(false));
                    return;
                }
            }
            catch (Exception) { }
        }

        /// What the last whole preload left: its stamp, the fingerprint it made pipelines under
        /// ("made before (<fp>, on ...", warm.rs), then the keys it tried and could not make (a
        /// shader that does not translate: no host pipeline, so never in warm-done.txt). Those are
        /// not new until the stamp changes.
        static string LeftFile { get { return Path.Combine(Settings.Home, "shaders-left.txt"); } }

        /// (Ray tracing makes a pipeline that is refused without it: CS_RaytracingResolve.)
        static string LeftStamp(Settings s, string stamp) { return stamp + (s.RayTracing ? "#rt-on" : ""); }

        /// A preload ended whole: up to date from now on. `fp`: as its log said ("" if it did not).
        public static void MarkDone(Settings s, string victory, Hardware hw, string fp)
        {
            try
            {
                string stamp = Stamp(s, victory, hw), cache = s.CacheDir, left = LeftStamp(s, stamp);
                int min = UsedListMin(s);
                Directory.CreateDirectory(Settings.Home);
                File.WriteAllText(StateFile, stamp, new UTF8Encoding(false));
                // (Read off the window's thread: the files are tens of MB.)
                System.Threading.Tasks.Task.Factory.StartNew(() =>
                {
                    try
                    {
                        var lines = new List<string> { left, fp };
                        lines.AddRange(NotMade(cache, min, fp));
                        File.WriteAllLines(LeftFile, lines, new UTF8Encoding(false));
                    }
                    catch (Exception) { }
                });
            }
            catch (Exception) { }
        }

        /// warm.rs USED_LIST_MIN: with an early list of at least this many, a preload makes only
        /// the pipelines in it (VICTORY_PRELOAD_USED_MIN changes it).
        static int UsedListMin(Settings s)
        {
            int n;
            return int.TryParse(Game.ExtraPairs(s.Extra).FindLast(p => p.Key == "VICTORY_PRELOAD_USED_MIN").Value ?? "", out n) && n >= 0 ? n : 1000;
        }

        static bool IsHex(string w, int length)
        {
            if (w.Length != length) return false;
            foreach (char c in w) if (!Uri.IsHexDigit(c)) return false;
            return true;
        }

        /// The pipelines a preload would make now: those the game wrote down (known-pipelines.bin:
        /// entries of a 4-byte size and the entry, its key the first 16 bytes) that no warm made and
        /// none failed (warm-done.txt, warm-bad.txt), and, once the game left an early list, only
        /// those in it: apps\victory\src\warm.rs (`run`, `bad_keys`, `used_pipelines_recorded`)
        /// and crates\victory-gpu\src\pipeline\known.rs. `fp`: only what was made under that
        /// fingerprint counts as made, as there ("": under any).
        static List<string> NotMade(string cacheDir, int usedMin, string fp)
        {
            // (Asked at every return to the window: read again only once a file changed.)
            string sign = cacheDir + "|" + usedMin + "|" + fp;
            foreach (string f in new[] { "known-pipelines.bin", "warm-done.txt", "warm-bad.txt", "early-pipelines.txt" })
                sign += "|" + FileStamp(Path.Combine(cacheDir, "pipelines", f));
            lock (notMadeLock)
            {
                if (notMadeSign == sign) return notMade;
                List<string> left = FindNotMade(cacheDir, usedMin, fp);
                if (left == null) return new List<string>();
                notMadeSign = sign; notMade = left;
                return left;
            }
        }

        const string Hex = "0123456789abcdef";
        static readonly object notMadeLock = new object();
        static string notMadeSign = "";
        static List<string> notMade;

        /// (Null: a file could not be read.)
        static List<string> FindNotMade(string cacheDir, int usedMin, string fp)
        {
            var left = new List<string>();
            string dir = Path.Combine(cacheDir, "pipelines");
            string bin = Path.Combine(dir, "known-pipelines.bin");
            if (!File.Exists(bin)) return left;
            var made = new HashSet<string>();
            HashSet<string> early = null;
            try
            {
                string done = Path.Combine(dir, "warm-done.txt");
                if (File.Exists(done))
                    foreach (string line in File.ReadLines(done))
                    {
                        int sp = line.IndexOf(' ');
                        if (sp > 0 && (fp.Length == 0 || line.Substring(0, sp) == fp)) made.Add(line.Substring(sp + 1).Trim());
                    }
                string bad = Path.Combine(dir, "warm-bad.txt");
                if (File.Exists(bad))
                    foreach (string line in File.ReadLines(bad))
                    {
                        string[] words = line.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
                        if (words.Length == 0) continue;
                        // "<key> fp=<fingerprint> <why>", "<fingerprint> <key>" or "<key> <why>".
                        string key = words[0], of = "";
                        if (words.Length > 1 && IsHex(words[0], 16) && IsHex(words[1], 32)) { key = words[1]; of = words[0]; }
                        else if (words.Length > 1 && words[1].StartsWith("fp=") && IsHex(words[1].Substring(3), 16)) of = words[1].Substring(3);
                        if (of.Length == 0 || fp.Length == 0 || of.Equals(fp, StringComparison.OrdinalIgnoreCase)) made.Add(key);
                    }
                string used = Path.Combine(dir, "early-pipelines.txt");
                if (File.Exists(used))
                {
                    early = new HashSet<string>();
                    int listed = 0;
                    foreach (string line in File.ReadLines(used))
                    {
                        if (line.Trim().Length > 0) listed++;
                        early.Add(line);
                    }
                    if (listed < Math.Max(1, usedMin)) early = null;
                }
                var seen = new HashSet<string>();
                // (Entry by entry: the whole file, some 50 MB, is not held in memory.)
                using (var fs = new FileStream(bin, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete, 1 << 16))
                using (var r = new BinaryReader(fs))
                {
                    long length = fs.Length, pos = 0;
                    var sb = new StringBuilder(32);
                    while (pos + 4 <= length)
                    {
                        int size = r.ReadInt32();
                        if (size < 0 || pos + 4 + size > length) break;
                        byte[] head = r.ReadBytes(Math.Min(16, size));
                        sb.Length = 0;
                        foreach (byte b in head) sb.Append(Hex[b >> 4]).Append(Hex[b & 15]);
                        string key = sb.ToString();
                        if (seen.Add(key) && !made.Contains(key) && (early == null || early.Contains(key))) left.Add(key);
                        pos += 4 + size;
                        if (size > 16) fs.Seek(size - 16, SeekOrigin.Current);
                    }
                }
                return left;
            }
            catch (Exception) { return null; }
        }

        /// The pipelines a preload would make now, without those the last one could not make.
        static int CountNew(Settings s, string stamp)
        {
            string fp = "";
            var tried = new HashSet<string>();
            try
            {
                if (File.Exists(LeftFile))
                {
                    string[] kept = File.ReadAllLines(LeftFile);
                    if (kept.Length >= 2 && kept[0] == LeftStamp(s, stamp))
                    {
                        fp = kept[1].Trim();
                        for (int i = 2; i < kept.Length; i++) tried.Add(kept[i].Trim());
                    }
                }
            }
            catch (Exception) { }
            int count = 0;
            foreach (string key in NotMade(s.CacheDir, UsedListMin(s), fp)) if (!tried.Contains(key)) count++;
            return count;
        }

        public static ShaderState Check(Settings s, string victory, Hardware hw)
        {
            var st = new ShaderState();
            string saved = "";
            try { if (File.Exists(StateFile)) saved = File.ReadAllText(StateFile).Trim(); } catch (Exception) { }
            string stamp = Stamp(s, victory, hw);
            st.NewPipelines = CountNew(s, stamp);
            // (Something in it: `victory fingerprint` opens the folder, so it may be there empty.)
            string shadersDir = Path.Combine(s.CacheDir, "shaders");
            bool translated = false;
            try { translated = Directory.Exists(shadersDir) && Directory.EnumerateFileSystemEntries(shadersDir).GetEnumerator().MoveNext(); }
            catch (Exception) { }
            // A preload always leaves warm-done.txt: gone, F1's CLEAR SHADER CACHE (it deletes
            // `shaders` and `pipelines`, play.rs) took what the record below says was made.
            if (!File.Exists(Path.Combine(s.CacheDir, "pipelines", "warm-done.txt"))) translated = false;
            if (saved.Length == 0 || !translated)
            {
                st.Needed = true; st.FirstTime = true;
                st.Reason = L.T("Puedes jugar ya: se compilan solos mientras juegas. Compilarlos antes evita tirones la primera vez.",
                                "You can play now: they are made while you play. Making them first avoids stutter the first time.");
            }
            else if (saved != stamp)
            {
                st.Needed = true;
                st.Reason = L.T("Versión o driver nuevos: puedes jugar ya (se compilan solos mientras juegas) o compilarlos antes para menos tirones.",
                                "New version or driver: you can play now (they are made while you play) or make them first for less stutter.");
            }
            else if (st.NewPipelines > 0)
            {
                st.Needed = true;
                st.Reason = string.Format(L.T("{0} gráficos nuevos de zonas que exploraste.", "{0} new pipelines from places you explored."), st.NewPipelines);
            }
            return st;
        }
    }
}
