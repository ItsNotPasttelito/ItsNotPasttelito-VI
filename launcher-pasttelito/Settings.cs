// ItsNotPasttelito VI - settings: one key=value file under %LOCALAPPDATA%\ItsNotPasttelito.
// C# 5 (the .NET Framework compiler every Windows 10/11 has): no newer syntax here.
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace Pasttelito
{
    public sealed class Settings
    {
        // Where the launcher keeps its own things (settings, cache, saves, logs, NVIDIA's files).
        public static string Home
        {
            get
            {
                string named = Environment.GetEnvironmentVariable("PASTTELITO_HOME");
                if (!string.IsNullOrEmpty(named)) return named;
                return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ItsNotPasttelito");
            }
        }

        public static string FilePath { get { return Path.Combine(Home, "settings.ini"); } }

        readonly Dictionary<string, string> values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        public string Get(string key, string fallback)
        {
            string v;
            return values.TryGetValue(key, out v) && v != null ? v : fallback;
        }

        public void Set(string key, string value) { values[key] = value ?? ""; }

        /// When the file was last written before this launcher read it (DateTime.MinValue: none).
        public DateTime LoadedFileTimeUtc = DateTime.MinValue;

        public bool Has(string key) { return values.ContainsKey(key); }

        public void Remove(string key) { values.Remove(key); }

        public void RemovePrefix(string prefix)
        {
            var gone = new List<string>();
            foreach (string k in values.Keys) if (k.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) gone.Add(k);
            foreach (string k in gone) values.Remove(k);
        }

        // ---- Typed views -------------------------------------------------------------------

        public string GameDir { get { return Get("GameDir", ""); } set { Set("GameDir", value); } }
        // Shaders and saves in our own victory folder (%LOCALAPPDATA%\ItsNotPasttelito\victory\cache
        // and \data: never VIctory-NVIDIA's, whose saves are copied once by OwnHome). Both outside the
        // launcher's install folder, so an update of the launcher or of victory.exe never touches them.
        public string CacheDir { get { return Get("CacheDir", Path.Combine(Game.VictoryHome, "cache")); } set { Set("CacheDir", value); } }
        public string DataDir { get { return Get("DataDir", Path.Combine(Game.VictoryHome, "data")); } set { Set("DataDir", value); } }
        public string LogDir { get { return Get("LogDir", Path.Combine(Home, "logs")); } set { Set("LogDir", value); } }
        public string StreamlineDir { get { return Get("StreamlineDir", Path.Combine(Home, "streamline")); } set { Set("StreamlineDir", value); } }

        /// "series-s" or "series-x".
        public string Console { get { return Get("Console", "series-s"); } set { Set("Console", value); } }
        /// Series X picture: "1440", "1080to1440", "4k" (the layer's own names, play.rs RESOLUTIONS).
        public string XRes { get { return Get("XRes", "1440"); } set { Set("XRes", value); } }
        /// "off", "dlaa", "quality", "balanced", "performance", "ultraperformance" (play.rs DLSS_MODES).
        public string Dlss { get { return Get("Dlss", "performance"); } set { Set("Dlss", value); } }
        /// Frames shown for each one rendered: 0 (off), 2..6.
        public int FrameGen { get { return ParseInt(Get("FrameGen", "0"), 0); } set { Set("FrameGen", value.ToString()); } }
        /// "auto", "dlss", "fsr", "fsr4" (experimental: only F1 offers it).
        public string FgType { get { return Get("FgType", "auto"); } set { Set("FgType", value); } }
        /// Frames a second at most: 30, 60, 120 or 1000 (no cap).
        public int Fps { get { return ParseInt(Get("Fps", "1000"), 1000); } set { Set("Fps", value.ToString()); } }
        public bool WaterLight { get { return Get("WaterLight", "1") == "1"; } set { Set("WaterLight", value ? "1" : "0"); } }
        public bool RayTracing { get { return Get("RayTracing", "0") == "1"; } set { Set("RayTracing", value ? "1" : "0"); } }
        /// Texture detail on demand (less video memory, may blur): only offered under 12 GB.
        public bool LowMemory { get { return Get("LowMemory", "0") == "1"; } set { Set("LowMemory", value ? "1" : "0"); } }
        public bool Fullscreen { get { return Get("Fullscreen", "1") == "1"; } set { Set("Fullscreen", value ? "1" : "0"); } }
        public bool ShowConsole { get { return Get("ShowConsole", "0") == "1"; } set { Set("ShowConsole", value ? "1" : "0"); } }
        public bool FpsLine { get { return Get("FpsLine", "1") == "1"; } set { Set("FpsLine", value ? "1" : "0"); } }
        /// "normal", "above", "high".
        public string Priority { get { return Get("Priority", "above"); } set { Set("Priority", value); } }
        /// "en" (the default, as the launcher first opens) or "es".
        public string Language { get { return Get("Language", "en") == "es" ? "es" : "en"; } set { Set("Language", value); } }

        /// An F1 menu setting the launcher was given (F1Items), or null: not set by the launcher.
        public string F1(string var) { return Has("F1." + var) ? Get("F1." + var, "") : null; }
        public void SetF1(string var, string value) { Set("F1." + var, value); }

        /// Puts every choice back within what the layer and this card take, so a start never
        /// gets a value it does not know (an older file, a hand edit, F1 on another PC).
        public void Sanitize(Hardware hw)
        {
            if (Console != "series-s" && Console != "series-x") Console = "series-s";
            if (XRes != "1440" && XRes != "1080to1440" && XRes != "4k") XRes = "1440";
            if (Array.IndexOf(new[] { "off", "dlaa", "quality", "balanced", "performance", "ultraperformance" }, Dlss) < 0) Dlss = "performance";
            if (FgType != "auto" && FgType != "dlss" && FgType != "fsr" && FgType != "fsr4") FgType = "auto";
            // DLAA is quality on Series S (its game stops at the boot screens at that scene size;
            // crates\victory-gpu\src\streamline\plan.rs on_console): said here as it runs.
            if (Console == "series-s" && Dlss == "dlaa") Dlss = "quality";
            if (Array.IndexOf(new[] { 30, 60, 120, 1000 }, Fps) < 0) Fps = Fps > 0 && Fps <= 1000 ? Fps : 1000;
            int fg = FrameGen;
            if (fg == 1) fg = 2;
            if (fg < 0 || fg > 6) fg = 0;
            if (!hw.HasDlssFrameGen)
            {
                // No NVIDIA frame generation here: AMD's FSR 3, 2x at most.
                if (fg > 2) fg = 2;
                if (FgType == "dlss") FgType = "auto";
            }
            // Both frame generations run with DLSS upscaling on: NVIDIA's needs it, and FSR 3 without it left
            // the title on its own upscaler, which closed the game (T1 df2daaf): off without DLSS.
            if (Dlss == "off" || !hw.IsNvidiaRtx) fg = 0;
            if (fg > 2 && (!hw.HasMultiFrameGen || FgType == "fsr" || FgType == "fsr4")) fg = 2; // more than 2x: DLSS on an RTX 50 (victory says so too)
            FrameGen = fg;
            if (Priority != "normal" && Priority != "above" && Priority != "high") Priority = "above";
            foreach (F1Item i in F1Item.Every)
            {
                string v = F1(i.Var);
                if (v != null && !i.Allows(v)) values.Remove("F1." + i.Var);
            }
        }
        /// Further switches, "NAME=value" separated by spaces or new lines (advanced).
        public string Extra { get { return Get("Extra", ""); } set { Set("Extra", value); } }
        /// "used" (the pipelines played with: minutes) or "all" (every known one: about an hour).
        public string WarmKind { get { return Get("WarmKind", "used"); } set { Set("WarmKind", value); } }

        static int ParseInt(string s, int fallback)
        {
            int n;
            return int.TryParse(s, out n) ? n : fallback;
        }

        // ---- File -------------------------------------------------------------------------

        public static Settings Load()
        {
            var s = new Settings();
            try
            {
                string path = FilePath;
                // (A save cut between its two steps left only the new file.)
                if (!File.Exists(path) && File.Exists(path + ".tmp")) path += ".tmp";
                if (File.Exists(path))
                {
                    foreach (string raw in ReadLines(path))
                    {
                        string line = raw.Trim();
                        if (line.Length == 0 || line.StartsWith("#") || line.StartsWith(";")) continue;
                        int eq = line.IndexOf('=');
                        if (eq <= 0) continue;
                        // Extra keeps its line breaks escaped as \n (only Extra: a path such as
                        // C:\Juegos\nuevo must stay as it is).
                        string key = line.Substring(0, eq).Trim(), value = line.Substring(eq + 1).Trim();
                        if (key.Equals("Extra", StringComparison.OrdinalIgnoreCase)) value = value.Replace("\\n", "\n");
                        s.values[key] = value;
                    }
                }
            }
            catch (Exception)
            {
                // Unreadable: defaults, never written over the settings that are there.
                s.unreadable = true;
            }
            try { if (File.Exists(FilePath)) s.LoadedFileTimeUtc = File.GetLastWriteTimeUtc(FilePath); } catch (Exception) { }
            return s;
        }

        bool unreadable;

        /// The file's lines; tried for a moment (an antivirus or a sync tool may hold it).
        static string[] ReadLines(string path)
        {
            for (int i = 0; ; i++)
            {
                try { return File.ReadAllLines(path, Encoding.UTF8); }
                catch (IOException) { if (i >= 4) throw; }
                System.Threading.Thread.Sleep(200);
            }
        }

        public void Save()
        {
            if (unreadable) return;
            Directory.CreateDirectory(Home);
            var sb = new StringBuilder();
            sb.AppendLine("# ItsNotPasttelito VI - settings (the launcher writes this file)");
            var keys = new List<string>(values.Keys);
            keys.Sort(StringComparer.OrdinalIgnoreCase);
            foreach (string k in keys)
            {
                string v = (values[k] ?? "").Replace("\r", "");
                // Extra's line breaks as \n; any other value is one line (a break there is dropped).
                v = k.Equals("Extra", StringComparison.OrdinalIgnoreCase) ? v.Replace("\n", "\\n") : v.Replace("\n", " ");
                sb.Append(k).Append('=').AppendLine(v);
            }
            string tmp = FilePath + ".tmp";
            File.WriteAllText(tmp, sb.ToString(), new UTF8Encoding(false));
            if (File.Exists(FilePath))
            {
                // In one step, so that a power cut leaves the old file or the new one.
                try { File.Replace(tmp, FilePath, null); return; }
                catch (Exception) { if (!File.Exists(tmp)) throw; }
                if (File.Exists(FilePath)) File.Delete(FilePath);
            }
            File.Move(tmp, FilePath);
        }

        // ---- Defaults by card (the user's rule: never lower other PCs' picture) -------------

        /// First start: picks settings for the card found. Everything stays changeable.
        public void ApplyDefaultsFor(Hardware hw)
        {
            if (hw.IsNvidiaRtx && hw.VramGb >= 11.5)
            {
                // 12 GB and more: the profile the layer is tuned on (play.rs defaults).
                Console = "series-x"; XRes = "1440"; Dlss = "quality";
                FrameGen = 0; FgType = "auto"; LowMemory = false;
            }
            else if (hw.IsNvidiaRtx && hw.RtxSeries >= 40)
            {
                // 8 GB RTX 40: the fastest measured (RTX 4060: 19.3 fps rendered, ~38 shown).
                Console = "series-s"; Dlss = "performance"; FrameGen = 2; FgType = "dlss"; LowMemory = false;
            }
            else if (hw.IsNvidiaRtx)
            {
                // RTX 20/30: DLSS upscaling yes, NVIDIA frame generation no.
                Console = "series-s"; Dlss = "performance"; FrameGen = 0; FgType = "auto"; LowMemory = hw.VramGb < 11.5;
            }
            else
            {
                // Other cards: the title's own FidelityFX upscaling at half size.
                Console = "series-s"; Dlss = "performance"; FrameGen = 0; FgType = "auto"; LowMemory = hw.VramGb > 0 && hw.VramGb < 11.5;
            }
            Fps = 1000; WaterLight = true; RayTracing = false; Fullscreen = true; FpsLine = true;
            // F1's other settings back to the play defaults (written out, so F1's file follows).
            foreach (F1Item i in F1Item.Every) SetF1(i.Var, i.Default);
            Set("DefaultsFor", hw.GpuName + " " + hw.VramGb.ToString("0") + " GB");
        }

        /// The quality presets of the main screen ("540p" ... "1440p"): console and DLSS mode.
        /// Series S's output is 1920x1080 and DLSS/FidelityFX draw the scene at the mode's scale
        /// (performance 0.5, balanced 0.58, quality 0.67; no DLAA there: crates\victory-gpu\src\streamline\plan.rs).
        public void ApplyQuality(string preset)
        {
            switch (preset)
            {
                case "540": Console = "series-s"; Dlss = "performance"; break;
                case "720": Console = "series-s"; Dlss = "quality"; break;
                case "1440": Console = "series-x"; XRes = "1440"; Dlss = "quality"; break;
            }
        }

        /// Which quality preset the settings are (or "" if none).
        public string QualityPreset
        {
            get
            {
                if (Console == "series-s" && Dlss == "performance") return "540";
                if (Console == "series-s" && Dlss == "quality") return "720";
                if (Console == "series-x" && XRes == "1440" && Dlss == "quality") return "1440";
                return "";
            }
        }
    }
}
