// ItsNotPasttelito VI - a short report of the last start to share when the game closes.
// The console log runs to megabytes, and a chat (Discord) pasted that long keeps it as a file
// whose preview is only its beginning, while the reason for a close is at the end. The report
// puts the end first: the crash log's newest entry, the last lines, the warnings and errors
// (each kind once), then the start's settings, all under about 60 KB.
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace Pasttelito
{
    public static class Report
    {
        const int MaxLine = 400;
        static readonly System.Text.RegularExpressions.Regex Ansi = new System.Text.RegularExpressions.Regex(@"\x1b\[[0-9;]*[A-Za-z]");

        /// The report's file (the launcher's own folder: larp's logs folder holds only larp's logs).
        public static string FileFor(Settings s) { return Path.Combine(Settings.Home, "informe-para-compartir.txt"); }

        /// larp's crash log of the newest title folder (data\<title>\crashes.log), or null.
        public static string CrashLog(Settings s)
        {
            string best = null;
            DateTime at = DateTime.MinValue;
            try
            {
                if (!Directory.Exists(s.DataDir)) return null;
                foreach (string dir in Directory.GetDirectories(s.DataDir))
                {
                    string f = Path.Combine(dir, "crashes.log");
                    if (File.Exists(f) && File.GetLastWriteTime(f) > at) { at = File.GetLastWriteTime(f); best = f; }
                }
            }
            catch (Exception) { }
            return best;
        }

        /// Whether larp wrote a crash since `since`.
        public static bool CrashedSince(Settings s, DateTime since)
        {
            string f = CrashLog(s);
            return f != null && since > DateTime.MinValue && File.GetLastWriteTime(f) >= since.AddSeconds(-2);
        }

        /// The player closed the game's window (X, Alt+F4) in the start since then: larp and its family write it down.
        internal static bool ClosedByPlayer(Settings s, DateTime since)
        {
            if (since == DateTime.MinValue) return false;
            foreach (string f in new[] { Game.PlayLog(s), Game.PlayLogErr(s) })
                try
                {
                    if (!File.Exists(f) || File.GetLastWriteTime(f) < since.AddSeconds(-2)) continue;
                    using (var fs = new FileStream(f, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                    using (var r = new StreamReader(fs, Encoding.UTF8))
                    {
                        string l;
                        while ((l = r.ReadLine()) != null)
                            if (l.Contains("suspending (window closed)") || l.Contains("title: ending (window closed)")) return true;
                    }
                }
                catch (Exception) { }
            return false;
        }

        static List<string> ReadLines(string path)
        {
            var lines = new List<string>();
            try
            {
                using (var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                using (var r = new StreamReader(fs, Encoding.UTF8))
                {
                    string l;
                    while ((l = r.ReadLine()) != null)
                    {
                        l = Ansi.Replace(l.TrimEnd('\r'), "");
                        if (l.Trim().Length == 0) continue;
                        lines.Add(l.Length > MaxLine ? l.Substring(0, MaxLine) + "…" : l);
                    }
                }
            }
            catch (Exception) { }
            return lines;
        }

        /// A warning's or error's kind: the line without its time stamp and numbers.
        static string Kind(string line)
        {
            int at = line.IndexOf(" WARN ");
            if (at < 0) at = line.IndexOf(" ERROR ");
            string rest = at >= 0 ? line.Substring(at) : line;
            var sb = new StringBuilder();
            foreach (char c in rest) { if (!char.IsDigit(c)) sb.Append(c); if (sb.Length >= 90) break; }
            return sb.ToString();
        }

        /// Writes the report of the last start and returns its text.
        public static string Make(Settings s, Hardware hw, string version)
        {
            var o = new StringBuilder();
            o.AppendLine("ItsNotPasttelito VI " + version + " - informe del último inicio / last start report");
            if (hw != null)
                o.AppendLine(string.Format("GPU: {0} | {1:0.#} GB | driver {2} | RAM {3:0} GB | Windows build {4}",
                                           hw.GpuName, hw.VramGb, hw.DriverVersion, hw.RamGb, hw.WindowsBuild));
            if (ShaderFolder.Changed(ShaderFolder.ActiveKey) || ShaderFolder.ActiveKey.StartsWith("custom-"))
                o.AppendLine(L.T("Caché de shaders en ", "Shader cache at ") + s.CacheDir);
            string larp = Game.LarpVersion;
            o.AppendLine(Engines.Active.Name + (Engines.Active.IsLarp ? "" : " [" + Engines.Active.Repo + "]") + " " + (larp.Length > 0 ? larp : "?") + " (" + LarpVersions.Source + ")" + " | " + ProConsole.Name(s) + " | LARP_FRAME_RATE " + s.FrameRateNow
                         + " | stream budget " + (s.StreamBudget > 0 ? s.StreamBudget + " MB" : "default") + (s.Intro ? " | intro" : "")
                         + (s.Fullscreen ? " | full screen" : " | window") + (s.ModMenu && Game.HasModMenu ? " | MOD MENU ON" : ""));
            o.AppendLine(new string('=', 70));

            string crash = CrashLog(s);
            if (crash != null)
            {
                var c = ReadLines(crash);
                // The newest entry: from the last line that begins one ("unix time ..., process ...":
                // crates\larp-loader\src\crash.rs), at most 80 lines.
                int from = c.Count;
                for (int i = c.Count - 1; i >= 0 && c.Count - i <= 80; i--)
                    if (c[i].StartsWith("unix time") || c[i].Contains("exception") || c[i].Contains("panic")) { from = i; if (c[i].StartsWith("unix time")) break; }
                if (from < c.Count)
                {
                    o.AppendLine("== CRASH (" + File.GetLastWriteTime(crash).ToString("yyyy-MM-dd HH:mm:ss") + ", crashes.log) ==");
                    for (int i = from; i < c.Count; i++) o.AppendLine(c[i]);
                    o.AppendLine();
                }
            }

            // One pass over larp's log (play.log, with play.log.err added at its end once larp closes, or still
            // beside it while it runs; it can run to tens of MB): its first lines, its last ones,
            // and its warnings and errors, each kind once (the newest of it) with how many times it came.
            var first = new List<string>();
            var last = new Queue<string>();
            long total = 0;
            var count = new Dictionary<string, int>();
            var newest = new Dictionary<string, string>();
            var order = new List<string>();
            foreach (string logPath in new[] { Game.PlayLog(s), Game.PlayLogErr(s) })
            try
            {
                if (!File.Exists(logPath)) continue;
                using (var fs = new FileStream(logPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                using (var r = new StreamReader(fs, Encoding.UTF8))
                {
                    string l;
                    while ((l = r.ReadLine()) != null)
                    {
                        l = Ansi.Replace(l, "");
                        if (l.Trim().Length == 0) continue;
                        if (l.Length > MaxLine) l = l.Substring(0, MaxLine) + "…";
                        total++;
                        if (first.Count < 25) first.Add(l);
                        last.Enqueue(l);
                        if (last.Count > 120) last.Dequeue();
                        if (l.IndexOf(" WARN ") < 0 && l.IndexOf(" ERROR ") < 0 && l.IndexOf("panic", StringComparison.OrdinalIgnoreCase) < 0) continue;
                        string k = Kind(l);
                        if (!count.ContainsKey(k)) { count[k] = 0; order.Add(k); }
                        count[k]++;
                        newest[k] = l;
                    }
                }
            }
            catch (Exception) { }
            o.AppendLine("== ÚLTIMAS LÍNEAS / LAST LINES (play.log + play.log.err, " + total + " en total) ==");
            foreach (string l in last) o.AppendLine(l);
            o.AppendLine();
            if (order.Count > 0)
            {
                o.AppendLine("== AVISOS Y ERRORES / WARNINGS AND ERRORS (cada tipo una vez) ==");
                int start = Math.Max(0, order.Count - 60);
                for (int i = start; i < order.Count; i++)
                    o.AppendLine((count[order[i]] > 1 ? "(x" + count[order[i]] + ") " : "") + newest[order[i]]);
                o.AppendLine();
            }

            List<string> own = AppLog.Tail(60);
            if (own.Count > 0)
            {
                o.AppendLine("== LAUNCHER (launcher.log) ==");
                foreach (string l in own) o.AppendLine(l);
                o.AppendLine();
            }

            o.AppendLine("== INICIO / START ==");
            foreach (string l in first) o.AppendLine(l);

            // With the mod menu on: the end of its log (ViceHook.log, beside ViceHook.dll).
            string vh = Path.Combine(Game.ModsDir, "ViceHook.log");
            if (s.ModMenu && File.Exists(vh))
            {
                var v = ReadLines(vh);
                o.AppendLine();
                o.AppendLine("== MOD MENU (ViceHook.log, " + v.Count + " líneas / lines) ==");
                o.AppendLine("Kerosene " + Kerosene.Describe(Game.ModsDir) + (Kerosene.LastFailure.Length > 0 ? " | vuelta atrás / rollback: " + Kerosene.LastFailure : ""));
                for (int i = Math.Max(0, v.Count - 40); i < v.Count; i++) o.AppendLine(v[i]);
            }

            // (The paths larp and the launcher write hold the player's Windows name: not to be shared.)
            string text = AppLog.Clean(o.ToString());
            if (text.Length > 60000) text = text.Substring(0, 60000) + "\n…";
            try
            {
                Directory.CreateDirectory(Settings.Home);
                File.WriteAllText(FileFor(s), text, new UTF8Encoding(false));
            }
            catch (Exception) { }
            return text;
        }
    }
}
