// ItsNotPasttelito VI - the launcher's own log (<home>\launcher.log): what it did and when (start, game, profile,
// saves, engine, updates, notices), so a report says what came before a problem. Never the player's Windows
// name (paths under %USERPROFILE% are written that way) nor a profile's name. At 500 KB the file becomes
// launcher.log.1 and a new one begins. Nothing is sent anywhere.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;

namespace Pasttelito
{
    internal static class AppLog
    {
        const long MaxBytes = 500 * 1024;
        static readonly object gate = new object();
        /// Only the launcher itself writes it (not the checking modes: --snapshot, --status...).
        internal static bool On;

        internal static string FilePath { get { return Path.Combine(Settings.Home, "launcher.log"); } }

        internal static void Write(string text)
        {
            if (!On || string.IsNullOrEmpty(text)) return;
            string line = Clean(Regex.Replace(text, @"\s*[\r\n]+\s*", " | "));
            if (line.Length > 600) line = line.Substring(0, 600) + "…";
            line = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture) + "  " + line + "\r\n";
            lock (gate)
                try
                {
                    string f = FilePath, old = f + ".1";
                    Directory.CreateDirectory(Settings.Home);
                    if (File.Exists(f) && SharedSettings.Linked(f)) return;
                    if (File.Exists(f) && new FileInfo(f).Length >= MaxBytes)
                    {
                        if (File.Exists(old)) File.Delete(old);
                        File.Move(f, old);
                    }
                    File.AppendAllText(f, line, new UTF8Encoding(false));
                }
                catch (Exception) { }   // (a log never stops anything)
        }

        internal static void Error(string what, Exception e)
        {
            if (e != null) Write(what + ": " + e.GetType().Name + ": " + e.Message);
        }

        /// A notice shown in the window: its title and text, without the names in quotes (a profile's is the player's).
        internal static void Notice(string title, string text)
        {
            if (!On) return;
            string why = text ?? "";
            // (A file refused at an import: the reason, not the file's path.)
            if ((title == L.T("No se pudo importar", "It could not be imported") || title == L.T("No se puede importar", "It cannot be imported")) && why.IndexOf(": ", StringComparison.Ordinal) > 0) why = why.Substring(0, why.IndexOf(": ", StringComparison.Ordinal));
            // (Nor any other path: an exported zip's name and place are the player's.)
            why = Regex.Replace(why, @"(?:[A-Za-z]:[\\/]|\\\\)[^\r\n]*", "<ruta / path>");
            string t = title + ": " + why;
            t = Regex.Replace(Regex.Replace(t, "«.*»", "«…»", RegexOptions.Singleline), "\".*\"", "\"…\"", RegexOptions.Singleline);   // (first to last: a name may hold one)
            Write("aviso / notice: " + (t.Length > 400 ? t.Substring(0, 400) + "…" : t));
        }

        static Regex user;

        /// The Windows user's folder as %USERPROFILE%, however its slashes are written.
        internal static string Clean(string text)
        {
            if (string.IsNullOrEmpty(text)) return text;
            if (user == null)
            {
                string p = "";
                try { p = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile); } catch (Exception) { }
                string[] parts = p.Split(new[] { '\\', '/' }, StringSplitOptions.RemoveEmptyEntries);
                var b = new StringBuilder();
                foreach (string s in parts) b.Append(b.Length > 0 ? @"[\\/]{1,4}" : "").Append(Regex.Escape(s));
                // (A whole folder name: not C:\Users\Ana inside C:\Users\Anabel.)
                user = parts.Length < 2 ? new Regex("(?!)") : new Regex(b + @"(?![^\\/\s""'<>|:*?,;)\]}])", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
            }
            return user.Replace(text, "%USERPROFILE%");
        }

        /// The newest lines (the previous file's too when this one has just begun).
        internal static List<string> Tail(int count)
        {
            var lines = new List<string>();
            foreach (string f in new[] { FilePath + ".1", FilePath })
                try
                {
                    if (!File.Exists(f) || SharedSettings.Linked(f)) continue;
                    using (var fs = new FileStream(f, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                    using (var r = new StreamReader(fs, Encoding.UTF8))
                    {
                        string l;
                        while ((l = r.ReadLine()) != null) if (l.Length > 0) lines.Add(l);
                    }
                }
                catch (Exception) { }
            if (lines.Count > count) lines.RemoveRange(0, lines.Count - count);
            return lines;
        }
    }
}
