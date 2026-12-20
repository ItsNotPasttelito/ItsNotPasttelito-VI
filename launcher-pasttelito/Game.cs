// ItsNotPasttelito VI - the game side: larp beside the launcher (<launcher>\larp, the official
// package's folder), the game's folder, and starting larp as its own Larp\bin\launch.ps1 does
// (same switches, same command line, same folder; without the .ps1, options.ini nor game-dir.txt).
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;

namespace Pasttelito
{
    public static class Game
    {
        public const string TitleExe = "game_scarlett_master.exe";
        const char Slash = (char)92;

        // ---- Where things are ----------------------------------------------------------------

        public static string LauncherDir
        {
            get { return Path.GetDirectoryName(Process.GetCurrentProcess().MainModule.FileName); }
        }

        /// larp's package: <launcher>\larp (bin\larp.exe, bin\dlss, bin\fsr, README.txt...). larp
        /// looks for controls.ini and mods\ in the folder above bin\ (mouse.rs, mods.rs): this one.
        public static string LarpDir { get { return LarpVersions.PathFor(LarpVersions.Active); } }
        /// The .exe of the engine in use (larp.exe, or vodka.exe...: Engines.cs).
        public static string LarpExe { get { return Engines.ExeIn(LarpDir); } }
        public static bool HasLarp { get { return File.Exists(LarpExe); } }

        /// The optional mod menu, beside larp: larp loads mods\ViceHook.dll itself (its built-in mods\
        /// loader, mods.rs); ViceHook then loads mods\plugins\Kerosene.asi (a subfolder larp does not read).
        public static string ModsDir { get { return Path.Combine(LarpDir, "mods"); } }
        public static bool HasModMenu
        {
            get
            {
                if (!ViceX.Writable) return File.Exists(Path.Combine(ModsDir, "ViceHook.dll")) && File.Exists(Path.Combine(ModsDir, ModFiles.Asi));
                return ViceX.Present(ModsDir, "ViceHook.dll") && ViceX.Present(ModsDir, ModFiles.Asi);
            }
        }

        internal static bool SkipModSync(Settings s, LarpOptions.Caps caps)
        {
            return caps.Known && caps.HasEnv("LARP_NO_MODS") && !(s.ModMenu && HasModMenu) && !Homestead.On(s) && !ViceX.On(s) && !UserMods.Active(ModsDir);
        }

        /// What larp would also load with mods on: the .dll/.asi in %LOCALAPPDATA%\larp\mods (another
        /// larp's) and in larp\bin\mods (only read; mods.rs loads all three folders).
        public static List<string> OtherMods()
        {
            var list = new List<string>();
            foreach (string dir in new[] { Path.Combine(LarpDefaultHome, "mods"), Path.Combine(LarpDir, @"bin\mods") })
            {
                try
                {
                    if (!Directory.Exists(dir)) continue;
                    foreach (string f in Directory.GetFiles(dir))
                    {
                        string ext = Path.GetExtension(f).ToLowerInvariant();
                        if (ext == ".dll" || ext == ".asi") list.Add(f);
                    }
                }
                catch (Exception) { }
            }
            return list;
        }

        /// %LOCALAPPDATA%, read each time (tests point it elsewhere); the shell's folder only when unset.
        public static string LocalAppData
        {
            get
            {
                string env = Environment.GetEnvironmentVariable("LOCALAPPDATA");
                return string.IsNullOrEmpty(env) ? Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData) : env;
            }
        }

        /// VIctory-NVIDIA's own folder (only ever read).
        public static string VictoryNvidiaHome { get { return Path.Combine(LocalAppData, "victory"); } }
        /// larp's own default folder, when it runs without LARP_* (only ever read).
        public static string LarpDefaultHome { get { return Path.Combine(LocalAppData, "larp"); } }

        /// Our larp data, cache and logs: always <home>\larp (LarpHomeProblem says when it may not be used).
        public static string LarpHome { get { return Path.Combine(Settings.Home, "larp"); } }

        /// Why <home>\larp may not be used (null: it may): it is VIctory-NVIDIA's or larp's own folder or
        /// inside one, or a larp install (a folder with bin\larp.exe) is it or holds it. Then the launcher
        /// says so and does not start: whatever PASTTELITO_HOME names, nothing of another is written.
        public static string LarpHomeProblem()
        {
            string own = LarpHome;
            foreach (string other in new[] { VictoryNvidiaHome, LarpDefaultHome })
                if (IsInside(own, other) || IsInside(other, own))
                    return L.T("La carpeta de datos (" + own + ") coincide con " + other + " o está dentro: es de otro programa. Cambia PASTTELITO_HOME.",
                               "The data folder (" + own + ") is or is inside " + other + ": another program's. Change PASTTELITO_HOME.");
            try
            {
                for (string d = Path.GetFullPath(own); !string.IsNullOrEmpty(d); d = Path.GetDirectoryName(d))
                    if (File.Exists(Path.Combine(d, @"bin\larp.exe")))
                        return L.T("La carpeta de datos (" + own + ") está dentro de una instalación de larp (" + d + "). Cambia PASTTELITO_HOME.",
                                   "The data folder (" + own + ") is inside a larp install (" + d + "). Change PASTTELITO_HOME.");
            }
            catch (Exception) { }
            return null;
        }

        public static bool SamePath(string a, string b)
        {
            try { return string.Equals(Path.GetFullPath(a).TrimEnd(Slash), Path.GetFullPath(b).TrimEnd(Slash), StringComparison.OrdinalIgnoreCase); }
            catch (Exception) { return false; }
        }

        /// Whether `inner` is `outer` or inside it.
        public static bool IsInside(string inner, string outer)
        {
            try
            {
                string i = Path.GetFullPath(inner).TrimEnd(Slash) + Slash, o = Path.GetFullPath(outer).TrimEnd(Slash) + Slash;
                return i.StartsWith(o, StringComparison.OrdinalIgnoreCase);
            }
            catch (Exception) { return false; }
        }

        /// larp's version, from the package's BUILD.txt ("larp v1.1.8 [...]" up to 1.1.8, "Larp Community Enhanced Fork v1.1.12 [...]", "LarpCity v1.3.0 [...]" since 1.3.0), or "".
        public static string LarpVersion { get { return LarpVersionIn(LarpDir); } }

        /// A larp package's BUILD.txt: at its top, or in bin\ (larp-more-better since 0.7.0).
        internal static string BuildFile(string dir)
        {
            string top = Path.Combine(dir, "BUILD.txt");
            return File.Exists(top) ? top : Path.Combine(dir, "bin", "BUILD.txt");
        }

        /// The same, of the larp package in `dir` (its BUILD.txt), or "".
        public static string LarpVersionIn(string dir)
        {
            string engine = Engines.VersionIn(dir);
            if (engine != null) return engine;
            try
            {
                // larp-more-better says it in a line of its own ("version=v0.6.3").
                string line = LarpVersions.BuildLine(dir, "version").TrimStart('v', 'V');
                if (Regex.IsMatch(line, @"^[0-9]+\.[0-9][0-9A-Za-z.\-]{0,40}$")) return line;
                string f = BuildFile(dir);
                if (!File.Exists(f) || new FileInfo(f).Length > 65536) return "";
                // "LarpCity v1.3.0 - Windows NVIDIA (FULL)" since 1.3.0 (larpcity/larp).
                Match m = Regex.Match(File.ReadAllText(f), @"\blarp(?:city)?\b[^\r\n]*?\bv([0-9]+\.[0-9][0-9A-Za-z.\-]*)", RegexOptions.IgnoreCase);
                return m.Success ? m.Groups[1].Value : "";
            }
            catch (Exception) { return ""; }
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

        /// The logs of the last start: what larp prints (stdout) and its log lines (stderr: tracing).
        public static string PlayLog(Settings s) { return Path.Combine(s.LogDir, "play.log"); }
        public static string PlayLogErr(Settings s) { return PlayLog(s) + ".err"; }

        /// As launch.ps1 does when the game ends: play.log.err added at the end of play.log, and
        /// deleted. Only once no larp.exe of ours runs (a relaunch writes to the same files).
        public static void MergeLogs(Settings s)
        {
            try
            {
                string err = PlayLogErr(s);
                if (!File.Exists(err) || Running().Count > 0) return;
                using (var to = new FileStream(PlayLog(s), FileMode.Append, FileAccess.Write, FileShare.ReadWrite))
                using (var from = new FileStream(err, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                    from.CopyTo(to);
                Migration.SafeDelete(err, false, s.GameDir);
            }
            catch (Exception) { }
        }

        /// The list of the title's creations of earlier runs that a preload makes
        /// (crates\larp-gpu\src\pipeline\created.rs FILE, in the cache's `pipelines` folder:
        /// apps\larp\src\run.rs `cache_subdir("shaders")`, d3d12x.rs `with_file_name("pipelines")`).
        /// Without it (or only its 8-byte tag) a preload has nothing to make.
        public static string PreloadList(Settings s) { return Path.Combine(s.CacheDir, @"pipelines\created-pipelines.bin"); }

        /// What the last finished "Make shaders" made: the list's size and time, the driver and larp's
        /// version. Playing again (the list grows), a new driver (larp >= 1.1.7 keeps the made pipelines
        /// per card and driver) or another larp makes it differ: then making them again is worth it.
        /// Made in another mode than the usual one: part of the mark, so that changing it counts as not made.
        static string PrepareMode(Settings s)
        {
            string mode = Engines.Active == Engines.Vodka ? s.Get("Vk.prepareMode", "balanced") : "balanced";
            return mode == "balanced" ? "" : "|" + mode;
        }

        public static string ShadersMark(Settings s, string driver)
        {
            try
            {
                // (An engine with its own prepare-shaders: the driver, the engine and its version.)
                if (Prepares) return HasFiles(Path.Combine(s.CacheDir, "shaders")) ? "prepare|" + (driver ?? "") + "|" + LarpVersions.Active + "|" + TitleStamp(s) + PrepareMode(s) : "";
                var f = new FileInfo(PreloadList(s));
                if (!f.Exists) return "";
                // And the made pipelines themselves (deleted by hand, or another card): none, no mark.
                bool blobs = false;
                foreach (string d in Directory.EnumerateDirectories(f.DirectoryName, "blobs-windows-*"))
                    using (var e = Directory.EnumerateFileSystemEntries(d).GetEnumerator()) if (e.MoveNext()) { blobs = true; break; }
                if (!blobs) return "";
                return f.Length + "|" + f.LastWriteTimeUtc.Ticks + "|" + (driver ?? "") + "|" + LarpVersion
                    + (LarpVersions.Active == "bundled" ? "" : "|" + LarpDir);
            }
            catch (Exception) { return ""; }
        }

        /// The game's own program, as its date and size: another copy or version of the game has other shaders.
        static string TitleStamp(Settings s)
        {
            var f = new FileInfo(TitlePath(s));
            return f.FullName + (f.Exists ? "|" + f.Length + "|" + f.LastWriteTimeUtc.Ticks : "");
        }

        static bool HasFiles(string dir)
        {
            if (!Directory.Exists(dir)) return false;
            using (var e = Directory.EnumerateFiles(dir, "*", SearchOption.AllDirectories).GetEnumerator()) return e.MoveNext();
        }

        /// "Make shaders" is the engine's own prepare-shaders (Vodka): the game's files read, no game started.
        public static bool Prepares { get { return !Engines.Active.IsLarp && LarpOptions.Active.Known && !LarpOptions.Active.Preload && LarpOptions.Active.Prepare; } }

        /// Another engine that surely has larp's preload (its program was read and has it).
        static bool PreloadsAsLarp { get { return LarpOptions.Active.Known && LarpOptions.Active.Preload; } }

        public static bool CanPreload(Settings s)
        {
            if (Prepares) return s.GameDir.Length > 0;
            if (!Engines.Active.IsLarp && !PreloadsAsLarp) return false;
            try { var f = new FileInfo(PreloadList(s)); return f.Exists && f.Length > 8; }
            catch (Exception) { return false; }
        }

        // ---- Saves -----------------------------------------------------------------------------

        /// Before each start, a copy of the saves (every title's `saves` and `storage` under the
        /// data folder) into the launcher's folder, the newest ten kept: a bad start or update
        /// cannot take a game's progress with it. Small (the game's saves are a few MB).
        public static void BackupSaves(Settings s, bool required = false)
        {
            try
            {
                if (required)
                {
                    LarpVersions.PlainPath(s.DataDir);
                    LarpVersions.PlainPath(Profiles.Backups);
                }
                SaveTools.Recover(s);
                if (!Directory.Exists(s.DataDir)) return;
                string root = Profiles.Backups;   // the active profile's
                // Copied into a temporary folder that takes its name once whole (two in the same second: "-2"),
                // so a copy cut short is never a backup (SaveTools.MakeBackup).
                string made = SaveTools.MakeBackup(s, root, DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss", System.Globalization.CultureInfo.InvariantCulture), to =>
                {
                    bool any = false;
                    foreach (string title in Directory.GetDirectories(s.DataDir))
                        foreach (string part in new[] { "saves", "storage" })
                        {
                            string from = Path.Combine(title, part);
                            if (required && !Directory.Exists(from) && Directory.Exists(from + ".replaced"))
                                throw new IOException(L.T("Hay una restauración pendiente en ", "A restore is pending in ") + title);
                            if (!Directory.Exists(from) || Directory.GetFileSystemEntries(from).Length == 0) continue;
                            if (required) LarpVersions.PlainTree(from);
                            CopyTree(from, Path.Combine(to, Path.GetFileName(title), part));
                            any = true;
                        }
                    return any;
                });
                if (made == null) return;
                // Only the ones made before a start: the ones kept before a restore or an import stay.
                var old = new List<string>(Directory.GetDirectories(root));
                old.RemoveAll(d => !SaveTools.StartBackupName.IsMatch(Path.GetFileName(d)));
                old.Sort((a, b) => string.CompareOrdinal(SaveTools.OrderKey(a), SaveTools.OrderKey(b)));
                for (int i = 0; i < old.Count - 10; i++)
                    Migration.SafeDelete(old[i], true, s.GameDir);
            }
            catch (Exception) { if (required) throw; }
        }

        static void CopyTree(string from, string to)
        {
            Directory.CreateDirectory(to);
            foreach (string f in Directory.GetFiles(from)) File.Copy(f, Path.Combine(to, Path.GetFileName(f)), true);
            foreach (string d in Directory.GetDirectories(from)) CopyTree(d, Path.Combine(to, Path.GetFileName(d)));
        }

        // ---- Starting ------------------------------------------------------------------------

        static string Quote(string arg) { return "\"" + arg + "\""; }

        /// larp.exe's command line, as launch.ps1 builds it:
        /// `run "<title>" --execute [--console series-s] [--stream-budget N] -- [-skipToIIS]`.
        public static string CommandLine(Settings s)
        {
            var c = new StringBuilder(Quote(LarpExe)).Append(" run ").Append(Quote(TitlePath(s))).Append(" --execute");
            // Only what this larp takes (an option it does not know would stop it): LarpOptions reads its help.
            LarpOptions.Caps caps = LarpOptions.Active;
            // (Vodka's own launcher always says it.)
            if (caps.Has("console") && (s.Console == "series-s" || Engines.Active == Engines.Vodka)) c.Append(" --console ").Append(s.Console);
            if (s.StreamBudget > 0 && (s.StreamBudget <= 9999999 || Engines.Active == Engines.Vodka) && caps.Has("stream-budget")) c.Append(" --stream-budget ").Append(s.StreamBudget);
            if (Engines.Active == Engines.Vodka && caps.Has("card-budget")) c.Append(VodkaSettings.CardArgument(s));
            c.Append(LarpOptions.Extra(s, caps));
            c.Append(" --");
            if (!s.Intro) c.Append(" -skipToIIS");
            return c.ToString();
        }

        /// The child's environment, as launch.ps1 sets it: every LARP_* inherited taken out, then
        /// its own. `preload`: LARP_PRELOAD=1 (crates\larp-gpu\src\pipeline\make.rs `preload_done`).
        public static SortedDictionary<string, string> ChildEnvironment(Settings s, bool preload, bool start = false)
        {
            var env = BaseEnvironment(s, preload, start);
            if (Engines.Active == Engines.Vodka) VodkaSettings.Environment(s, env, preload);
            return env;
        }

        internal static SortedDictionary<string, string> BaseEnvironment(Settings s, bool preload, bool start)
        {
            var env = new SortedDictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (System.Collections.DictionaryEntry e in Environment.GetEnvironmentVariables())
            {
                string k = Convert.ToString(e.Key);
                // (RUST_LOG too: larp reads it when LARP_LOG is not set, and the preload's last line is INFO.)
                if (k.Length == 0 || k.StartsWith("LARP_", StringComparison.OrdinalIgnoreCase) || k.Equals("RUST_LOG", StringComparison.OrdinalIgnoreCase)) continue;
                env[k] = Convert.ToString(e.Value);
            }
            string bin = Path.Combine(LarpDir, "bin");
            Engines.Vars(env, LarpDir);
            LarpDefaults.Vars(env, LarpDir, s.Console == "series-s", s.CacheDir, Engines.F10In(Path.Combine(s.DataDir, "7952987A")));
            if (Engines.Active == Engines.Vodka) Components.Vars(env, LarpDir, s, Hardware.Detect(), Engines.F10In(Path.Combine(s.DataDir, "7952987A")), preload, start);
            env["LARP_CACHE_DIR"] = s.CacheDir;
            env["LARP_DATA_DIR"] = s.DataDir;
            VodkaKeys.EnvironmentFor(s, env);
            env["LARP_FRAME_RATE"] = s.FrameRateNow.ToString();
            if (!env.ContainsKey("LARP_DLSS_PATH")) env["LARP_DLSS_PATH"] = Path.Combine(bin, "dlss");
            if (!env.ContainsKey("LARP_FSR_PATH")) env["LARP_FSR_PATH"] = Path.Combine(bin, "fsr");
            env["LARP_DS_TRIGGERS"] = "1";
            env["LARP_PROMPTS"] = "auto";
            env["LARP_TRAINER"] = "1";
            // Vodka's own option for add-ons bought on the console account (Settings > Game engine > Vodka; off by default).
            string owned = Engines.OwnedIds(s);
            if (!preload && owned.Length > 0) env["LARP_OWNED"] = owned;
            if (s.Fullscreen && !preload) env["LARP_DISPLAY_MODE"] = "borderless";
            // Always suppress all native mods during shader preparation.
            if (preload || !((s.ModMenu && HasModMenu) || Homestead.On(s) || ViceX.On(s) || UserMods.Active(ModsDir))) env["LARP_NO_MODS"] = "1";
            if (preload) env["LARP_PRELOAD"] = "1";
            return env;
        }

        /// Starts larp for the title (`preload`: "Make shaders", the same start with LARP_PRELOAD=1),
        /// in larp's folder, with what it prints in logs\play.log and play.log.err (written anew).
        /// Throws with the reason.
        public static LarpProcess Start(Settings s, bool preload)
        {
            s.Sanitize();
            string title = TitlePath(s);
            if (!File.Exists(title)) throw new InvalidOperationException(L.T("No se encuentra el juego: ", "The game is not found: ") + title);
            if (!HasLarp) throw new InvalidOperationException(L.T("No hay ningún motor instalado. Elige uno en Ajustes > Motor del juego.", "No engine is installed. Choose one in Settings > Game engine."));
            string problem = LarpHomeProblem();
            if (problem != null) throw new InvalidOperationException(problem);
            ShaderFolder.Require(ShaderFolder.ActiveKey);
            MergeLogs(s);
            Directory.CreateDirectory(s.CacheDir);
            Directory.CreateDirectory(s.DataDir);
            Directory.CreateDirectory(s.LogDir);
            bool prepare = preload && Prepares;
            if (preload && !prepare && !Engines.Active.IsLarp && !PreloadsAsLarp)
                throw new InvalidOperationException(string.Format(L.T("{0} no puede compilar shaders antes de jugar.", "{0} cannot make shaders before playing."), Engines.ActiveLabel));
            // Another engine had these saves last: a copy of them first, whatever it opens the game for.
            if (!prepare) Engines.Handover(s);
            bool noMods = !preload && SkipModSync(s, LarpOptions.Active);
            if (!preload)
            {
                if (!noMods) ViceX.Sync(s);
                BackupSaves(s);
            }
            string session = null;
            if (!preload && !noMods && s.ModMenu && ViceX.Writable &&
                File.Exists(Path.Combine(ModsDir, "ViceHook.dll")) && File.Exists(Path.Combine(ModsDir, ModFiles.Asi)))
            {
                // Kerosene's keys written out (never its own automatic ones under larp: F5 menu, F8), and a new
                // Kerosene watched on its first start (Kerosene.cs).
                string vicex = ViceX.On(s) ? ViceX.OpenKeys[ViceX.GetIndex(ModsDir, "menu.open_key", ViceX.DefaultKey, ViceX.OpenKeys.Length)] : null;
                try { Kerosene.EnsureKeys(ModsDir, vicex); } catch (Exception e) { AppLog.Write(e.Message); }
                try { Kerosene.PointToGame(ModsDir, s.GameDir); } catch (Exception e) { AppLog.Write(e.Message); }
                try { session = Kerosene.Arm(ModsDir); } catch (Exception e) { AppLog.Write(e.Message); }
            }
            var env = ChildEnvironment(s, preload, true);
            if (noMods) env["LARP_NO_MODS"] = "1";
            if (prepare)
            {
                env.Remove("LARP_PRELOAD");
                env["LARP_GAME_DIR"] = s.GameDir;
                // (A drive's root keeps its slash, doubled before the closing quote: "D:" alone is the folder in use there.)
                string game = s.GameDir.TrimEnd('\\');
                if (game.EndsWith(":")) game += "\\\\";
                return LarpProcess.Start(LarpExe, Quote(LarpExe) + " prepare-shaders " + Quote(game) + VodkaSettings.PrepareArgument(s, LarpOptions.Active),
                                         LarpDir, env, PlayLog(s), PlayLogErr(s));
            }
            var p = LarpProcess.Start(LarpExe, CommandLine(s), LarpDir, env, PlayLog(s), PlayLogErr(s));
            if (!env.ContainsKey("LARP_NO_MODS")) p.KeroseneSession = session;
            p.WatchTitle(Art(s, "xbs_logo_44.png"), Art(s, "xbs_logo_150.png"));
            return p;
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

        /// The processes of our own larp.exe (the game, or a relaunch of it: lifecycle.rs starts
        /// larp.exe again with the same handles).
        public static List<Process> Running()
        {
            var list = new List<Process>();
            string ours = LarpExe;
            foreach (Process p in Process.GetProcessesByName(Path.GetFileNameWithoutExtension(ours)))
            {
                string path = null;
                try { path = ImagePath(p.Id); } catch (Exception) { }
                if (path != null && SamePath(path, ours)) list.Add(p);
                else p.Dispose();
            }
            return list;
        }

        /// A larp.exe or victory.exe that is not ours (VIctory-NVIDIA, another larp): two games at
        /// once do not fit in memory, and saves may be being written.
        public static bool OtherGameRunning()
        {
            string ours = LarpExe;
            foreach (string name in Engines.ProcessNames())
                foreach (Process p in Process.GetProcessesByName(name))
                {
                    try
                    {
                        string path = null;
                        try { path = ImagePath(p.Id); } catch (Exception) { }
                        if (name == "victory" || path == null || !SamePath(path, ours)) return true;
                    }
                    finally { p.Dispose(); }
                }
            return false;
        }

        /// Any larp.exe or victory.exe at all, ours included (before saves are copied or deleted).
        public static bool AnyGameRunning()
        {
            foreach (string name in Engines.ProcessNames())
            {
                Process[] ps = Process.GetProcessesByName(name);
                foreach (Process p in ps) p.Dispose();
                if (ps.Length > 0) return true;
            }
            return false;
        }
    }

    /// One larp.exe started by the launcher, held by its handle: told apart from any other
    /// larp.exe, and ended alone (what a preload made is kept).
    public sealed class LarpProcess : IDisposable
    {
        internal string KeroseneSession;
        IntPtr handle;
        public int Id { get; private set; }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        struct STARTUPINFO
        {
            public int cb;
            public string lpReserved, lpDesktop, lpTitle;
            public int dwX, dwY, dwXSize, dwYSize, dwXCountChars, dwYCountChars, dwFillAttribute, dwFlags;
            public short wShowWindow, cbReserved2;
            public IntPtr lpReserved2, hStdInput, hStdOutput, hStdError;
        }

        [StructLayout(LayoutKind.Sequential)]
        struct PROCESS_INFORMATION
        {
            public IntPtr hProcess, hThread;
            public int dwProcessId, dwThreadId;
        }

        [StructLayout(LayoutKind.Sequential)]
        sealed class SECURITY_ATTRIBUTES
        {
            public int nLength;
            public IntPtr lpSecurityDescriptor;
            public int bInheritHandle;
        }

        [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        static extern bool CreateProcessW(string app, StringBuilder cmd, IntPtr pa, IntPtr ta, bool inherit, uint flags,
                                          IntPtr env, string cwd, ref STARTUPINFO si, out PROCESS_INFORMATION pi);
        [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        static extern IntPtr CreateFileW(string name, uint access, uint share, SECURITY_ATTRIBUTES sa, uint disposition, uint flags, IntPtr template);
        [DllImport("kernel32.dll", SetLastError = true)]
        static extern bool CloseHandle(IntPtr h);
        [DllImport("kernel32.dll", SetLastError = true)]
        static extern uint WaitForSingleObject(IntPtr h, uint ms);
        [DllImport("kernel32.dll", SetLastError = true)]
        static extern bool GetExitCodeProcess(IntPtr h, out uint code);
        [DllImport("kernel32.dll", SetLastError = true)]
        static extern bool TerminateProcess(IntPtr h, uint code);

        static readonly IntPtr Invalid = new IntPtr(-1);

        static IntPtr Open(string path, bool write, SECURITY_ATTRIBUTES sa)
        {
            // Shared for reading (the launcher follows the log) and deletion; written anew.
            IntPtr h = CreateFileW(path, write ? 0x40000000u : 0x80000000u, 1 | 2 | 4, sa, write ? 2u /* CREATE_ALWAYS */ : 3u /* OPEN_EXISTING */, 0x80, IntPtr.Zero);
            if (h == Invalid) throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error(), path);
            return h;
        }

        /// CreateProcess with stdout and stderr into the two files (as Start-Process
        /// -RedirectStandardOutput/-RedirectStandardError: real files, so the game never writes to a
        /// pipe that the launcher's closing would break), stdin from NUL, no console window.
        public static LarpProcess Start(string exe, string commandLine, string dir, SortedDictionary<string, string> env, string outLog, string errLog)
        {
            var sa = new SECURITY_ATTRIBUTES { nLength = Marshal.SizeOf(typeof(SECURITY_ATTRIBUTES)), bInheritHandle = 1 };
            IntPtr input = IntPtr.Zero, output = IntPtr.Zero, error = IntPtr.Zero, block = IntPtr.Zero;
            try
            {
                input = Open("NUL", false, sa);
                output = Open(outLog, true, sa);
                error = Open(errLog, true, sa);
                var text = new StringBuilder();
                foreach (var kv in env)
                {
                    if (kv.Key.IndexOf('=') >= 0 || kv.Key.IndexOf('\0') >= 0) continue;
                    text.Append(kv.Key).Append('=').Append((kv.Value ?? "").Replace("\0", "")).Append('\0');
                }
                text.Append('\0');
                block = Marshal.StringToHGlobalUni(text.ToString());
                var si = new STARTUPINFO();
                si.cb = Marshal.SizeOf(typeof(STARTUPINFO));
                si.dwFlags = 0x100; // STARTF_USESTDHANDLES
                si.hStdInput = input; si.hStdOutput = output; si.hStdError = error;
                PROCESS_INFORMATION pi;
                const uint flags = 0x00000400 /* CREATE_UNICODE_ENVIRONMENT */ | 0x08000000 /* CREATE_NO_WINDOW */;
                if (!CreateProcessW(exe, new StringBuilder(commandLine), IntPtr.Zero, IntPtr.Zero, true, flags, block, dir, ref si, out pi))
                    throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error(), exe);
                CloseHandle(pi.hThread);
                return new LarpProcess { handle = pi.hProcess, Id = pi.dwProcessId };
            }
            finally
            {
                foreach (IntPtr h in new[] { input, output, error }) if (h != IntPtr.Zero && h != Invalid) CloseHandle(h);
                if (block != IntPtr.Zero) Marshal.FreeHGlobal(block);
            }
        }

        public bool HasExited
        {
            get { return handle == IntPtr.Zero || WaitForSingleObject(handle, 0) == 0; }
        }

        /// Its exit code once it ended (-1 before, or unknown).
        public int ExitCode
        {
            get
            {
                uint code;
                if (!HasExited || handle == IntPtr.Zero || !GetExitCodeProcess(handle, out code)) return -1;
                return unchecked((int)code);
            }
        }

        // ---- The window's title --------------------------------------------------------------
        // The game names its window "Americas", and larp adds " | larp N fps ..." after the text it
        // first reads. Without changing larp, the launcher renames the window of THIS process only:
        // "ItsNotPasttelito VI", keeping larp's part. Read without a message (InternalGetWindowText),
        // set with a time limit (SendMessageTimeout, gives up if the window does not answer).

        public const string WindowTitle = "ItsNotPasttelito VI";

        delegate bool EnumWindowsProc(IntPtr hwnd, IntPtr lParam);
        [DllImport("user32.dll")] static extern bool EnumWindows(EnumWindowsProc proc, IntPtr lParam);
        [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr hwnd, out uint pid);
        [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr hwnd);
        [DllImport("user32.dll")] static extern IntPtr GetWindow(IntPtr hwnd, uint cmd);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int InternalGetWindowText(IntPtr hwnd, StringBuilder text, int max);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        static extern IntPtr SendMessageTimeoutW(IntPtr hwnd, uint msg, IntPtr wParam, string lParam, uint flags, uint timeout, out IntPtr result);

        [DllImport("user32.dll", EntryPoint = "SendMessageTimeoutW")]
        static extern IntPtr SendMessageTimeoutPtr(IntPtr hwnd, uint msg, IntPtr wParam, IntPtr lParam, uint flags, uint timeout, out IntPtr result);
        [DllImport("user32.dll")] static extern IntPtr CreateIconFromResourceEx(byte[] bits, uint size, bool icon, uint version, int cx, int cy, uint flags);
        [DllImport("user32.dll")] static extern bool DestroyIcon(IntPtr icon);
        [DllImport("user32.dll")] static extern int GetSystemMetrics(int index);

        /// An icon from a PNG of the player's copy of the game (Windows reads PNG icon data as is),
        /// or zero: no file, not a PNG, too big, or Windows refuses it (then the window keeps its own).
        public static IntPtr IconFrom(string png, int size)
        {
            try
            {
                if (png == null) return IntPtr.Zero;
                var f = new FileInfo(png);
                if (!f.Exists || f.Length < 8 || f.Length > 4 * 1024 * 1024) return IntPtr.Zero;
                byte[] b = File.ReadAllBytes(png);
                if (b[0] != 0x89 || b[1] != 0x50 || b[2] != 0x4E || b[3] != 0x47) return IntPtr.Zero;
                return CreateIconFromResourceEx(b, (uint)b.Length, true, 0x00030000, size, size, 0);
            }
            catch (Exception) { return IntPtr.Zero; }
        }

        /// The new text for a window's text, or null when it is already ours (or empty).
        public static string RetitleFor(string text)
        {
            if (string.IsNullOrEmpty(text) || text.StartsWith(WindowTitle, StringComparison.Ordinal)) return null;
            int i = text.IndexOf(" | larp", StringComparison.Ordinal);
            return i >= 0 ? WindowTitle + text.Substring(i) : WindowTitle;
        }

        /// Keeps the title of this process's windows as WindowTitle while it runs (every 0.5 s), and
        /// of the larp.exe of ours that larp starts again by itself (lifecycle.rs relaunch: Game.Running),
        /// until none of them is left.
        public void WatchTitle(string smallLogo, string bigLogo)
        {
            uint id = (uint)Id;
            var t = new System.Threading.Thread(() =>
            {
                IntPtr small = IconFrom(smallLogo ?? bigLogo, GetSystemMetrics(49 /* SM_CXSMICON */));
                IntPtr big = IconFrom(bigLogo ?? smallLogo, GetSystemMetrics(11 /* SM_CXICON */));
                var iconed = new HashSet<IntPtr>();
                try
                {
                    var pids = new HashSet<uint>();
                    pids.Add(id);
                    for (int tick = 0; ; tick++)
                    {
                        // Every 2 s: this process while it runs, and every larp.exe of ours.
                        if (tick % 4 == 0)
                        {
                            pids.Clear();
                            if (!HasExited) pids.Add(id);
                            foreach (Process r in Game.Running()) { pids.Add((uint)r.Id); r.Dispose(); }
                            if (pids.Count == 0) break;
                        }
                        EnumWindows((hwnd, l) =>
                        {
                            uint pid;
                            GetWindowThreadProcessId(hwnd, out pid);
                            if (!pids.Contains(pid) || !IsWindowVisible(hwnd) || GetWindow(hwnd, 4 /* GW_OWNER */) != IntPtr.Zero) return true;
                            var b = new StringBuilder(512);
                            InternalGetWindowText(hwnd, b, b.Capacity);
                            string next = RetitleFor(b.ToString());
                            IntPtr r;
                            if (next != null) SendMessageTimeoutW(hwnd, 0x000C /* WM_SETTEXT */, IntPtr.Zero, next, 0x0002 /* SMTO_ABORTIFHUNG */, 1000, out r);
                            // The game's own logo (from the player's copy) as the window's icon, once per window.
                            if (iconed.Add(hwnd))
                            {
                                if (small != IntPtr.Zero) SendMessageTimeoutPtr(hwnd, 0x0080 /* WM_SETICON */, (IntPtr)0 /* ICON_SMALL */, small, 0x0002, 1000, out r);
                                if (big != IntPtr.Zero) SendMessageTimeoutPtr(hwnd, 0x0080 /* WM_SETICON */, (IntPtr)1 /* ICON_BIG */, big, 0x0002, 1000, out r);
                            }
                            return true;
                        }, IntPtr.Zero);
                        System.Threading.Thread.Sleep(500);
                    }
                }
                catch (Exception) { }
                // No window of ours is left: the icons can go.
                if (small != IntPtr.Zero) DestroyIcon(small);
                if (big != IntPtr.Zero) DestroyIcon(big);
            });
            t.IsBackground = true;
            t.Name = "larp-title";
            t.Start();
        }

        /// Ends this process only (its handle: never another larp.exe).
        public void Kill()
        {
            if (handle != IntPtr.Zero && !HasExited) TerminateProcess(handle, 1);
        }

        public void Dispose()
        {
            if (handle != IntPtr.Zero) { CloseHandle(handle); handle = IntPtr.Zero; }
        }
    }
}
