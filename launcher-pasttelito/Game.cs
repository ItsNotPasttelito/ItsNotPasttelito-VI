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

        /// The layer's own folder: %LOCALAPPDATA%\victory, or VICTORY_HOME when set for the user
        /// (a start through the F1 menu keeps only the default, so the launcher uses the same).
        public static string VictoryHome
        {
            get
            {
                string named = Environment.GetEnvironmentVariable("VICTORY_HOME");
                if (!string.IsNullOrEmpty(named)) return named;
                return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "victory");
            }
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
        static List<KeyValuePair<string, string>> Ours(Settings s)
        {
            var o = new List<KeyValuePair<string, string>>();
            Action<string, string> add = (k, v) => o.Add(new KeyValuePair<string, string>(k, v));
            add("VICTORY_MENU_CONSOLE", s.Console);
            add("VICTORY_MENU_RES", s.XRes);
            string dlss = DlssHeldOff ? "off" : s.Dlss;
            s.Set("DlssHeldOff", DlssHeldOff ? "1" : "");
            add("VICTORY_MENU_DLSS", dlss);
            // Series S picture (T1 63b902f): its saved size would choose the DLSS mode over the
            // launcher's, so it follows the launcher's mode (dlaa 1080, quality 720, balanced 626,
            // performance 540; 720 without DLSS). F1 changes both and the launcher reads DLSS back.
            add("VICTORY_MENU_S_RES", dlss == "dlaa" ? "1080" : dlss == "balanced" ? "626" : dlss == "performance" ? "540" : "720");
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

        /// Reads back what F1 changed in the game (after it closes, and at the launcher's start).
        public static void PullMenu(Settings s)
        {
            var m = ReadMenu();
            if (m.Count == 0) return;
            string v;
            if ((v = Find(m, "VICTORY_MENU_CONSOLE")) == "series-s" || v == "series-x") s.Console = v;
            v = Find(m, "VICTORY_MENU_RES"); if (v == "1440" || v == "1080to1440" || v == "4k") s.XRes = v;
            // DLSS written off for a start without NVIDIA's files: that "off" (and the frame
            // generation it turned off) is not the player's choice.
            bool heldOff = s.Get("DlssHeldOff", "") == "1";
            v = Find(m, "VICTORY_MENU_DLSS"); if ((v == "off" && !heldOff) || v == "dlaa" || v == "quality" || v == "balanced" || v == "performance") s.Dlss = v;
            int n;
            v = Find(m, "VICTORY_MENU_FRAMEGEN"); if (!heldOff && v != null && int.TryParse(v, out n) && n >= 0 && n <= 6) s.FrameGen = n == 1 ? 2 : n;
            v = Find(m, "VICTORY_MENU_FG_TYPE"); if (v == "auto" || v == "dlss" || v == "fsr") s.FgType = v;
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

            // The start's surroundings: no VICTORY_ left from elsewhere but the user's own home.
            var drop = new List<string>();
            foreach (System.Collections.DictionaryEntry e in Environment.GetEnvironmentVariables())
            {
                string k = Convert.ToString(e.Key);
                if (k.StartsWith("VICTORY_", StringComparison.OrdinalIgnoreCase) && !k.Equals("VICTORY_HOME", StringComparison.OrdinalIgnoreCase)) drop.Add(k);
            }
            foreach (string k in drop) psi.EnvironmentVariables.Remove(k);
            psi.EnvironmentVariables["VICTORY_GAME_DIR"] = s.GameDir;
            psi.EnvironmentVariables["VICTORY_CACHE_DIR"] = s.CacheDir;
            psi.EnvironmentVariables["VICTORY_DATA_DIR"] = s.DataDir;
            psi.EnvironmentVariables["VICTORY_LOG"] = "info";
            string sl = FindStreamline(s, victory);
            if (sl != null) psi.EnvironmentVariables["VICTORY_STREAMLINE_DIR"] = sl;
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
            return Process.Start(psi);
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

        /// What a preload depends on, in one line.
        public static string Stamp(Settings s, string victory, Hardware hw)
        {
            // (With the switches the translations depend on that the launcher can change.)
            return FileStamp(victory ?? "") + "#" + FileStamp(Game.TitlePath(s)) + "#" + hw.DriverVersion + "#" + s.CacheDir.ToLowerInvariant()
                + "#" + (s.F1("VICTORY_EARLY_DEPTH") ?? "1") + "#" + s.Extra.Replace("\r", "").Replace("\n", " ").Trim();
        }

        public static void MarkDone(Settings s, string victory, Hardware hw)
        {
            try
            {
                Directory.CreateDirectory(Settings.Home);
                File.WriteAllText(StateFile, Stamp(s, victory, hw), new UTF8Encoding(false));
            }
            catch (Exception) { }
        }

        /// Pipelines the game wrote down (known-pipelines.bin: entries of a 4-byte size and the
        /// entry, its key the first 16 bytes) that no warm made and none failed (warm-done.txt,
        /// warm-bad.txt): apps\victory\src\warm.rs and crates\victory-gpu\src\pipeline\known.rs.
        public static int CountNew(string cacheDir)
        {
            string dir = Path.Combine(cacheDir, "pipelines");
            string bin = Path.Combine(dir, "known-pipelines.bin");
            if (!File.Exists(bin)) return 0;
            var made = new HashSet<string>();
            try
            {
                string done = Path.Combine(dir, "warm-done.txt");
                if (File.Exists(done))
                    foreach (string line in File.ReadLines(done))
                    {
                        int sp = line.IndexOf(' ');
                        if (sp > 0) made.Add(line.Substring(sp + 1).Trim());
                    }
                string bad = Path.Combine(dir, "warm-bad.txt");
                if (File.Exists(bad))
                    foreach (string line in File.ReadLines(bad))
                    {
                        int sp = line.IndexOf(' ');
                        made.Add((sp > 0 ? line.Substring(0, sp) : line).Trim());
                    }
                byte[] bytes;
                using (var fs = new FileStream(bin, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                {
                    bytes = new byte[fs.Length];
                    int at = 0;
                    while (at < bytes.Length)
                    {
                        int got = fs.Read(bytes, at, bytes.Length - at);
                        if (got <= 0) break;
                        at += got;
                    }
                }
                var seen = new HashSet<string>();
                int pos = 0, count = 0;
                var sb = new StringBuilder(32);
                while (pos + 4 <= bytes.Length)
                {
                    int size = BitConverter.ToInt32(bytes, pos);
                    if (size < 0 || pos + 4 + size > bytes.Length) break;
                    sb.Length = 0;
                    for (int i = 0; i < 16 && i < size; i++) sb.Append(bytes[pos + 4 + i].ToString("x2"));
                    string key = sb.ToString();
                    if (seen.Add(key) && !made.Contains(key)) count++;
                    pos += 4 + size;
                }
                return count;
            }
            catch (Exception) { return 0; }
        }

        public static ShaderState Check(Settings s, string victory, Hardware hw)
        {
            var st = new ShaderState();
            string saved = "";
            try { if (File.Exists(StateFile)) saved = File.ReadAllText(StateFile).Trim(); } catch (Exception) { }
            st.NewPipelines = CountNew(s.CacheDir);
            bool translated = Directory.Exists(Path.Combine(s.CacheDir, "shaders"));
            if (saved.Length == 0 || !translated)
            {
                st.Needed = true; st.FirstTime = true;
                st.Reason = L.T("Primera vez: compila los shaders para que el juego no dé tirones.",
                                "First time: make the shaders so the game does not stutter.");
            }
            else if (saved != Stamp(s, victory, hw))
            {
                st.Needed = true;
                st.Reason = L.T("Cambió el juego, victory.exe o el driver de la gráfica: hay que compilar de nuevo.",
                                "The game, victory.exe or the graphics driver changed: make them again.");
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
