// ItsNotPasttelito VI - settings: one key=value file under %LOCALAPPDATA%\ItsNotPasttelito.
// C# 5 (the .NET Framework compiler every Windows 10/11 has): no newer syntax here.
// Only what larp takes at its start (Larp\bin\launch.ps1, Larp\options.ini): the console the game
// sees, the frame rate, the stream budget and the intro. Everything else (resolution, DLSS/FSR,
// frame generation, the game's language...) is larp's own menu in the game (F10), kept by larp in
// data\<title>\settings.ini: the launcher never writes it.
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace Pasttelito
{
    public sealed class Settings
    {
        // Where the launcher keeps its own things (settings, and larp's data, cache and logs).
        public static string Home
        {
            get
            {
                string named = Environment.GetEnvironmentVariable("PASTTELITO_HOME");
                if (!string.IsNullOrEmpty(named)) return named;
                return Path.Combine(Game.LocalAppData, "ItsNotPasttelito");
            }
        }

        public static string FilePath { get { return Path.Combine(Home, "settings.ini"); } }

        readonly Dictionary<string, string> values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        // Each profile's own keys (ModMenu, ViceX, PlayedSeconds...: Profiles.Keys) are kept as P<n>.<key>:
        // Get/Set/Has/Remove go to the active profile's (Profiles.Key). The Raw ones take the key as written.
        public string Get(string key, string fallback) { return RawGet(Profiles.Key(key), fallback); }

        public void Set(string key, string value) { RawSet(Profiles.Key(key), value); }

        internal IEnumerable<string> Keys { get { return values.Keys; } }
        public bool Has(string key) { return RawHas(Profiles.Key(key)); }

        public void Remove(string key) { RawRemove(Profiles.Key(key)); }

        internal string RawGet(string key, string fallback)
        {
            string v;
            return values.TryGetValue(key, out v) && v != null ? v : fallback;
        }
        internal void RawSet(string key, string value) { values[key] = value ?? ""; }
        internal bool RawHas(string key) { return values.ContainsKey(key); }
        internal void RawRemove(string key) { values.Remove(key); }

        public void RemovePrefix(string prefix)
        {
            var gone = new List<string>();
            foreach (string k in values.Keys) if (k.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) gone.Add(k);
            foreach (string k in gone) values.Remove(k);
        }

        // ---- Typed views -------------------------------------------------------------------

        public string GameDir { get { return Get("GameDir", ""); } set { Set("GameDir", value); } }

        // larp's folders, outside the launcher's own (an update never touches them): fixed, under
        // %LOCALAPPDATA%\ItsNotPasttelito\larp (PASTTELITO_HOME moves them, for tests).
        // Each engine has its own shader cache (larp's versions share larp's): Engines.cs.
        public string CacheDir { get { return Engines.CacheDir(Engines.Active.Key); } }
        /// The active profile's (<home>\profiles\<n>\data); without profiles, <home>\larp\data.
        public string DataDir { get { return Profiles.Data; } }
        public string LogDir { get { return Path.Combine(Game.LarpHome, "logs"); } }

        /// "series-s" (`--console series-s`) or "series-x" (no `--console`: larp's own default).
        public string Console { get { return Get("Console", "series-s"); } set { Set("Console", value); } }
        /// LARP_FRAME_RATE: 30, 40 or 60 (options.ini `frame_rate`).
        public int FrameRate { get { return ParseInt(Get("FrameRate", "60"), 60); } set { Set("FrameRate", value.ToString()); } }
        /// `--stream-budget`: 0 for the game's own (options.ini `stream_budget = default`), else MB.
        public int StreamBudget { get { return ParseInt(Get("StreamBudget", "0"), 0); } set { Set("StreamBudget", value.ToString()); } }
        /// The game's intro video (launch.ps1 -Intro); without it `-skipToIIS`.
        public bool Intro { get { return Get("Intro", "0") == "1"; } set { Set("Intro", value ? "1" : "0"); } }
        /// Full screen at the start (LARP_DISPLAY_MODE=borderless, larp's own borderless full screen); off:
        /// not set, so larp's F10 `display_mode` decides. On by default.
        public bool Fullscreen { get { return Get("Fullscreen", "1") == "1"; } set { Set("Fullscreen", value ? "1" : "0"); } }
        /// Per-profile mods, off by default.
        public bool HomesteadOn { get { return Get("Homestead", "0") == "1"; } set { Set("Homestead", value ? "1" : "0"); } }
        public bool ModMenu { get { return Get("ModMenu", "0") == "1"; } set { Set("ModMenu", value ? "1" : "0"); } }
        /// The notice at JUGAR while the mod menu is on ("do not show it again" clears it).
        public bool ModMenuPlayNotice { get { return Get("ModMenuPlayNotice", "1") == "1"; } set { Set("ModMenuPlayNotice", value ? "1" : "0"); } }
        /// "normal", "above", "high" (the launcher raises larp's processes).
        public string Priority { get { return Get("Priority", "above"); } set { Set("Priority", value); } }
        /// "en" (the default, as the launcher first opens) or "es".
        public string Language { get { return Get("Language", "en") == "es" ? "es" : "en"; } set { Set("Language", value); } }

        /// The game's own stream budget for the console it sees (Larp\options.ini): a number at or
        /// above it changes nothing.
        public int GameStreamBudget { get { return Console == "series-x" ? 6236 : 3977; } }

        /// Puts every choice back within what launch.ps1 accepts.
        public void Sanitize()
        {
            if (Console != "series-s" && Console != "series-x") Console = "series-s";
            int fr = FrameRate;
            if (fr != 30 && fr != 40 && fr != 60) FrameRate = 60;
            // launch.ps1: `default` or [1-9][0-9]{0,6}.
            int sb = StreamBudget;
            if (sb < 0 || sb > 9999999) StreamBudget = 0;
            if (Priority != "normal" && Priority != "above" && Priority != "high") Priority = "above";
        }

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
                        s.values[line.Substring(0, eq).Trim()] = line.Substring(eq + 1).Trim();
                    }
                }
            }
            catch (Exception)
            {
                // Unreadable: defaults, never written over the settings that are there.
                s.unreadable = true;
            }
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
                sb.Append(k).Append('=').AppendLine((values[k] ?? "").Replace("\r", "").Replace("\n", " "));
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

        // ---- Defaults by card --------------------------------------------------------------

        /// Series S under about 11.5 GB of video memory, or when it is not known (larp's README:
        /// Series S for 6-12 GB cards); Series X above.
        public static string ConsoleFor(Hardware hw)
        {
            return hw.VramGb >= 11.5 ? "series-x" : "series-s";
        }

        /// The first start of this version (or "Recommended for my PC"): larp's defaults, the
        /// console by the card. `keepConsole`: a console already chosen stays.
        public void ApplyDefaultsFor(Hardware hw, bool keepConsole)
        {
            if (!keepConsole || (Console != "series-s" && Console != "series-x") || !Has("Console")) Console = ConsoleFor(hw);
            FrameRate = 60;
            StreamBudget = 0;
            Intro = false;
            Set("LarpDefaultsFor", hw.GpuName + " " + hw.VramGb.ToString("0") + " GB");
        }
    }
}
