// ItsNotPasttelito VI - what each larp version takes at its start, read from that version itself:
// the options of `larp.exe run --help` (name, value, possible values, larp's own description) and whether
// larp.exe knows the LARP_* variables the launcher sets. Settings a version does not take are not passed
// (an option larp does not know would stop it) and show greyed; options the launcher has no setting of
// its own for (a new version's) show in Settings > Game > "Options of larp X", from larp's help.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace Pasttelito
{
    internal static class LarpOptions
    {
        internal sealed class Option
        {
            internal string Name;        // "stream-budget"
            internal string Value;       // "MB", "TAG"; null: an on/off switch
            internal string[] Choices;   // [possible values: ...], or null
            internal string Default;     // [default: ...], or null
            internal string Help;        // larp's words (English)
        }

        internal sealed class Caps
        {
            internal bool Known;         // the help was read (else everything is passed as before)
            internal DateTime Retry;     // not read: asked again after this (UTC)
            internal List<Option> Options = new List<Option>();
            internal HashSet<string> Env = new HashSet<string>();
            internal bool Preload = true;   // larp's LARP_PRELOAD ("Make shaders" opens the game, makes them and leaves)
            internal bool Prepare;          // else its own prepare-shaders command (Vodka and its family)...
            internal bool PrepareModes;      // full, balanced and fast advertised by prepare-shaders
            internal bool Balanced;         // ...with --prepare-mode balanced
            internal bool Has(string option) { return !Known || Options.Any(o => o.Name == option); }
            internal bool HasEnv(string name) { return !Known || Env.Contains(name); }
            internal Option Get(string option) { return Options.FirstOrDefault(o => o.Name == option); }
        }

        /// The options the launcher already has a setting of its own for, or that are not for players.
        internal static readonly string[] Own = { "console", "stream-budget", "execute", "help", "strict", "unimplemented" };
        /// The LARP_* variables the launcher sets for a setting (the rest it sets are paths, always taken).
        internal static readonly string[] OwnEnv = { "LARP_FRAME_RATE", "LARP_DISPLAY_MODE", "LARP_NO_MODS" };

        static readonly Dictionary<string, Caps> seen = new Dictionary<string, Caps>(StringComparer.OrdinalIgnoreCase);

        /// What the larp.exe in that larp folder takes (read once per larp.exe: its path, size and date).
        internal static Caps For(string larpDir)
        {
            string exe = Engines.ExeIn(larpDir);
            string key;
            try
            {
                var f = new FileInfo(exe);
                if (!f.Exists) return new Caps();
                key = f.FullName + "|" + f.Length + "|" + f.LastWriteTimeUtc.Ticks;
            }
            catch (Exception) { return new Caps(); }
            Caps c;
            lock (seen) if (seen.TryGetValue(key, out c) && (c.Known || DateTime.UtcNow < c.Retry)) return c;
            c = Read(exe);   // outside the lock: a slow larp.exe holds nobody else up
            // Only what was read is kept: a help that did not come (a busy disk, an antivirus) is asked again next time.
            if (!c.Known) c.Retry = DateTime.UtcNow.AddMinutes(1);
            lock (seen) seen[key] = c;
            return c;
        }

        /// Reads the larp in use in the background (at start, after a change of version), so the
        /// settings and PLAY find it ready.
        internal static void Warm()
        {
            string dir = Game.LarpDir;
            System.Threading.Tasks.Task.Factory.StartNew(() => { try { For(dir); } catch (Exception) { } });
        }

        internal static Caps Active { get { return For(Game.LarpDir); } }

        /// The same of a program just unpacked (Engines.Install): not kept, and given longer (an antivirus looks at it first).
        internal static Caps Ask(string exe) { return Read(exe, 30000); }

        static Caps Read(string exe) { return Read(exe, 3000); }

        static Caps Read(string exe, int ms)
        {
            var c = new Caps();
            string help = Help(exe, "run --help", ms);
            if (help == null || help.IndexOf("--execute", StringComparison.Ordinal) < 0) return c;
            c.Options = Parse(help);
            try
            {
                byte[] data = File.ReadAllBytes(exe);
                foreach (string name in OwnEnv)
                    if (Contains(data, Encoding.ASCII.GetBytes(name))) c.Env.Add(name);
                c.Preload = Contains(data, Encoding.ASCII.GetBytes("preload done, leaving"));
            }
            catch (Exception) { return c; }
            if (!c.Preload)
            {
                string prepare = Help(exe, "prepare-shaders --help", ms) ?? "";
                c.Prepare = prepare.Contains("LARP_CACHE_DIR/shaders");
                c.Balanced = prepare.Contains("--prepare-mode") && prepare.Contains("balanced");
                c.PrepareModes = c.Balanced && prepare.Contains("full") && prepare.Contains("fast");
            }
            c.Known = c.Options.Count > 0;
            return c;
        }

        static string Help(string exe, string arguments, int ms)
        {
            try
            {
                var psi = new ProcessStartInfo(exe, arguments)
                {
                    UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true,
                    WorkingDirectory = Path.GetDirectoryName(exe), StandardOutputEncoding = Encoding.UTF8
                };
                // Nothing of the launcher's: larp prints its help in English, whatever the environment says.
                foreach (string k in psi.EnvironmentVariables.Keys.Cast<string>().Where(k => k.StartsWith("LARP_", StringComparison.OrdinalIgnoreCase)).ToList())
                    psi.EnvironmentVariables.Remove(k);
                using (var p = Process.Start(psi))
                {
                    var err = p.StandardError.ReadToEndAsync();
                    var output = p.StandardOutput.ReadToEndAsync();
                    // Up to ms in all (and a second), the reading included (a child process holding the output open does not hold us).
                    var all = System.Threading.Tasks.Task.WhenAll(output, err);
                    if (!p.WaitForExit(ms) || !all.Wait(1000)) { try { p.Kill(); } catch (Exception) { } return null; }
                    return output.Result + "\n" + err.Result;
                }
            }
            catch (Exception) { return null; }
        }

        /// The "Options:" of clap's help: `      --name <VALUE>  Text [default: x] [possible values: a, b]`,
        /// a long text going on in the lines under it.
        internal static List<Option> Parse(string help)
        {
            var list = new List<Option>();
            Option last = null;
            bool inOptions = false;
            foreach (string raw in help.Replace("\r", "").Split('\n'))
            {
                if (raw.StartsWith("Options:")) { inOptions = true; continue; }
                if (!inOptions) continue;
                if (raw.Length > 0 && !char.IsWhiteSpace(raw[0])) break;
                Match m = Regex.Match(raw, @"^\s{2,}(?:-[A-Za-z], )?--([a-z0-9][a-z0-9-]*)(?: <([A-Za-z_]+)>)?(?:\s+(.*))?$");
                if (m.Success)
                {
                    last = new Option { Name = m.Groups[1].Value, Value = m.Groups[2].Success ? m.Groups[2].Value : null, Help = m.Groups[3].Value.Trim() };
                    list.Add(last);
                }
                else if (last != null && raw.Trim().Length > 0) last.Help = (last.Help + " " + raw.Trim()).Trim();
            }
            foreach (Option o in list)
            {
                Match pv = Regex.Match(o.Help, @"\[possible values: ([^\]]+)\]");
                if (pv.Success) o.Choices = pv.Groups[1].Value.Split(',').Select(x => x.Trim()).Where(x => Regex.IsMatch(x, @"^[A-Za-z0-9._-]+$")).ToArray();
                Match df = Regex.Match(o.Help, @"\[default: ([^\]]+)\]");
                if (df.Success) o.Default = df.Groups[1].Value.Trim();
                o.Help = Regex.Replace(o.Help, @"\s*\[(possible values|default): [^\]]+\]", "").Trim();
            }
            return list;
        }

        internal static bool Contains(byte[] data, byte[] what)
        {
            for (int i = 0; i <= data.Length - what.Length; i++)
            {
                if (data[i] != what[0]) continue;
                int j = 1;
                while (j < what.Length && data[i + j] == what[j]) j++;
                if (j == what.Length) return true;
            }
            return false;
        }

        // ---- The options a player set in "Options of larp X" (settings.ini `LarpFlag.<name>`) -------------

        /// A value larp may take on its command line: plain words and numbers only (no quotes, spaces or dashes first).
        internal static bool Valid(Option o, string v)
        {
            if (string.IsNullOrEmpty(v)) return false;
            if (o.Value == null) return v == "1";
            if (o.Choices != null && o.Choices.Length > 0) return o.Choices.Contains(v);
            if (o.Value == "MB" || o.Value == "N" || o.Value == "MS" || o.Value == "GB") return Regex.IsMatch(v, @"^[0-9]{1,7}$");
            return Regex.IsMatch(v, @"^[A-Za-z0-9][A-Za-z0-9._:-]{0,39}$");
        }

        /// The extra options for the command line: set, valid, and taken by this larp.
        internal static string Extra(Settings s, Caps caps)
        {
            var b = new StringBuilder();
            if (!caps.Known) return "";
            foreach (Option o in caps.Options)
            {
                if (Own.Contains(o.Name) || (o.Name == "card-budget" && Engines.Active == Engines.Vodka && s.Has("Vk.cardBudget"))) continue;
                string v = s.Get("LarpFlag." + o.Name, "");
                if (!Valid(o, v)) continue;
                b.Append(" --").Append(o.Name);
                if (o.Value != null) b.Append(' ').Append(v);
            }
            return b.ToString();
        }

        internal static void Test(string larpDir)
        {
            Caps c = For(larpDir);
            Console.WriteLine("known=" + c.Known + " preload=" + c.Preload + " prepare=" + c.Prepare + (c.Balanced ? " (balanced)" : "") + " env=" + string.Join(",", c.Env.ToArray()));
            foreach (Option o in c.Options)
                Console.WriteLine("--" + o.Name + (o.Value != null ? " <" + o.Value + ">" : "") + (o.Choices != null ? " {" + string.Join("|", o.Choices) + "}" : "")
                                  + (o.Default != null ? " default=" + o.Default : "") + (Own.Contains(o.Name) ? " [own]" : "") + " : " + o.Help);
        }
    }
}
