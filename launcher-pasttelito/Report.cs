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

        /// The report's file (beside the logs).
        public static string FileFor(Settings s) { return Path.Combine(s.LogDir, "informe-para-compartir.txt"); }

        /// victory's crash log of the newest title folder (data\<title>\crashes.log), or null.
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

        /// Whether victory wrote a crash since `since`.
        public static bool CrashedSince(Settings s, DateTime since)
        {
            string f = CrashLog(s);
            return f != null && since > DateTime.MinValue && File.GetLastWriteTime(f) >= since.AddSeconds(-2);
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
                        l = l.TrimEnd('\r');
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
        public static string Make(Settings s, Hardware hw, string version, string consoleLog)
        {
            var o = new StringBuilder();
            o.AppendLine("ItsNotPasttelito VI " + version + " - informe del último inicio / last start report");
            if (hw != null)
                o.AppendLine(string.Format("GPU: {0} | {1:0.#} GB | driver {2} | RAM {3:0} GB | Windows build {4}",
                                           hw.GpuName, hw.VramGb, hw.DriverVersion, hw.RamGb, hw.WindowsBuild));
            o.AppendLine("Ajustes / settings: " + s.Console + " | DLSS " + s.Dlss + " | frame gen " + s.FrameGen + " (" + s.FgType + ") | FPS " + s.Fps);
            o.AppendLine(new string('=', 70));

            string crash = CrashLog(s);
            if (crash != null)
            {
                var c = ReadLines(crash);
                // The newest entry: from the last line that begins one ("VIctory:"), at most 80 lines.
                int from = c.Count;
                for (int i = c.Count - 1; i >= 0 && c.Count - i <= 80; i--)
                    if (c[i].StartsWith("VIctory") || c[i].Contains("exception") || c[i].Contains("panic")) { from = i; if (c[i].StartsWith("VIctory")) break; }
                if (from < c.Count)
                {
                    o.AppendLine("== CRASH (" + File.GetLastWriteTime(crash).ToString("yyyy-MM-dd HH:mm:ss") + ", crashes.log) ==");
                    for (int i = from; i < c.Count; i++) o.AppendLine(c[i]);
                    o.AppendLine();
                }
            }

            // One pass over the console log (it can run to tens of MB): its first lines, its last ones,
            // and its warnings and errors, each kind once (the newest of it) with how many times it came.
            var first = new List<string>();
            var last = new Queue<string>();
            long total = 0;
            var count = new Dictionary<string, int>();
            var newest = new Dictionary<string, string>();
            var order = new List<string>();
            try
            {
                using (var fs = new FileStream(consoleLog, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                using (var r = new StreamReader(fs, Encoding.UTF8))
                {
                    string l;
                    while ((l = r.ReadLine()) != null)
                    {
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
            o.AppendLine("== ÚLTIMAS LÍNEAS / LAST LINES (" + Path.GetFileName(consoleLog) + ", " + total + " en total) ==");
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

            o.AppendLine("== INICIO / START ==");
            foreach (string l in first) o.AppendLine(l);

            string text = o.ToString();
            if (text.Length > 60000) text = text.Substring(0, 60000) + "\n…";
            try
            {
                Directory.CreateDirectory(s.LogDir);
                File.WriteAllText(FileFor(s), text, new UTF8Encoding(false));
            }
            catch (Exception) { }
            return text;
        }
    }
}
