// ItsNotPasttelito VI - play time, larp's release notes, settings to share (export/import) and saves
// (restore a backup, export one, import a friend's). Everything stays inside <home> (%LOCALAPPDATA%\ItsNotPasttelito
// or PASTTELITO_HOME): never through a link, never over the saves without a backup of them first.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;

namespace Pasttelito
{
    // ---- Settings to share ------------------------------------------------------------------------------

    internal static class SharedSettings
    {
        internal const string Title = "7952987A";
        // The launcher's own, the same on any PC. (Not: the language, the game folder, larp versions and the
        // package for the card, the mod menu - it has its own warning - nor anything of this PC.)
        static readonly string[] LauncherKeys = { "MovingArt", "MinimizeOnPlay", "Priority", "LarpAutoUpdates", "ModMenuAutoUpdates" };
        static readonly string[] GameKeys = { "Console", "FrameRate", "StreamBudget", "Intro", "Fullscreen" };
        // F10's that depend on this PC's screen or the player's language: not shared.
        static readonly string[] F10Skip = { "resolution", "language" };

        // (The active profile's. Each profile's per-profile keys, P<n>.*, are never shared: only the keys listed above.)
        internal static string F10File { get { return Path.Combine(Profiles.Data, Title, "settings.ini"); } }

        internal sealed class Pack
        {
            internal Dictionary<string, string> Game = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            internal Dictionary<string, string> Launcher = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            internal List<KeyValuePair<string, string>> F10 = new List<KeyValuePair<string, string>>();   // "section.key" -> value
        }

        static bool ValidValue(string key, string v)
        {
            switch (key)
            {
                case "Console": return v == "series-s" || v == "series-x";
                case "FrameRate": return v == "30" || v == "40" || v == "60";
                case "StreamBudget": { int n; return int.TryParse(v, NumberStyles.None, CultureInfo.InvariantCulture, out n) && n >= 0 && n <= 65536; }
                case "Priority": return v == "normal" || v == "above" || v == "high";
                default:
                    if (key.StartsWith("LarpFlag.", StringComparison.OrdinalIgnoreCase))
                        return Regex.IsMatch(key, @"^LarpFlag\.[a-z][a-z0-9-]{0,40}$") && Regex.IsMatch(v, @"^[A-Za-z0-9._:+-]{0,40}$");
                    return v == "0" || v == "1";
            }
        }

        internal static Pack Collect(Settings s)
        {
            var p = new Pack();
            foreach (string k in GameKeys) if (s.Has(k)) p.Game[k] = s.Get(k, "");
            foreach (string k in s.Keys.Where(k => k.StartsWith("LarpFlag.", StringComparison.OrdinalIgnoreCase))) p.Game[k] = s.Get(k, "");
            foreach (string k in LauncherKeys) if (s.Has(k)) p.Launcher[k] = s.Get(k, "");
            string mine = Engines.F10In(Path.GetDirectoryName(F10File));
            p.F10 = ReadF10(File.Exists(mine) ? mine : F10File).Where(kv => !F10Skip.Contains(kv.Key.Substring(kv.Key.IndexOf('.') + 1))).ToList();
            return p;
        }

        /// larp's settings.ini: "[section]" and "key = value" lines (the comments left out).
        internal static List<KeyValuePair<string, string>> ReadF10(string file)
        {
            var list = new List<KeyValuePair<string, string>>();
            if (!File.Exists(file) || Linked(file)) return list;
            string section = "";
            foreach (string raw in File.ReadAllLines(file))
            {
                string line = raw.Trim();
                Match m = Regex.Match(line, @"^\[([a-z0-9_]{1,30})\]$");
                if (m.Success) { section = m.Groups[1].Value; continue; }
                m = Regex.Match(line, @"^([a-z0-9_]{1,40})\s*=\s*(.*)$");
                if (m.Success && section.Length > 0 && F10Value(m.Groups[2].Value.Trim()))
                    list.Add(new KeyValuePair<string, string>(section + "." + m.Groups[1].Value, m.Groups[2].Value.Trim()));
            }
            return list;
        }

        static bool F10Value(string v) { return Regex.IsMatch(v, @"^[A-Za-z0-9 ._:+-]{0,40}$"); }

        internal static void Write(string file, Pack p, bool game, bool launcher)
        {
            var o = new StringBuilder();
            o.AppendLine("; ItsNotPasttelito VI - ajustes para compartir / settings to share");
            o.AppendLine("; Launcher > Ajustes > General > Importar ajustes / Settings > General > Import settings");
            o.AppendLine("[pasttelito]");
            o.AppendLine("format = 1");
            o.AppendLine("version = " + BuildInfo.Version);
            if (game)
            {
                o.AppendLine("[game]");
                foreach (var kv in p.Game) o.AppendLine(kv.Key + " = " + kv.Value);
                o.AppendLine("[f10]");
                foreach (var kv in p.F10) o.AppendLine(kv.Key + " = " + kv.Value);
            }
            if (launcher)
            {
                o.AppendLine("[launcher]");
                foreach (var kv in p.Launcher) o.AppendLine(kv.Key + " = " + kv.Value);
            }
            File.WriteAllText(file, o.ToString(), new UTF8Encoding(false));
        }

        /// Reads a shared file: only the known keys with valid values (the rest left out, counted in `skipped`).
        internal static Pack Read(string file, out bool hasGame, out bool hasLauncher, out int skipped)
        {
            hasGame = hasLauncher = false;
            skipped = 0;
            var info = new FileInfo(file);
            if (!info.Exists || info.Length > 256 * 1024) throw new IOException(L.T("No es un archivo de ajustes.", "It is not a settings file."));
            var p = new Pack();
            string section = "";
            bool ours = false;
            foreach (string raw in File.ReadAllLines(file))
            {
                string line = raw.Trim();
                if (line.Length == 0 || line.StartsWith(";")) continue;
                Match m = Regex.Match(line, @"^\[([a-z0-9]+)\]$");
                if (m.Success) { section = m.Groups[1].Value; if (section == "game") hasGame = true; if (section == "launcher") hasLauncher = true; continue; }
                m = Regex.Match(line, @"^([A-Za-z0-9_.-]{1,60})\s*=\s*(.*)$");
                if (!m.Success) { skipped++; continue; }
                string k = m.Groups[1].Value, v = m.Groups[2].Value.Trim();
                if (section == "pasttelito") { if (k == "format" && v == "1") ours = true; continue; }
                if (section == "game" && (GameKeys.Contains(k, StringComparer.OrdinalIgnoreCase) || k.StartsWith("LarpFlag.", StringComparison.OrdinalIgnoreCase)) && ValidValue(k, v)) p.Game[k] = v;
                else if (section == "launcher" && LauncherKeys.Contains(k, StringComparer.OrdinalIgnoreCase) && ValidValue(k, v)) p.Launcher[k] = v;
                else if (section == "f10" && Regex.IsMatch(k, @"^[a-z0-9_]{1,30}\.[a-z0-9_]{1,40}$") && F10Value(v) && !F10Skip.Contains(k.Substring(k.IndexOf('.') + 1))) p.F10.Add(new KeyValuePair<string, string>(k, v));
                else skipped++;
            }
            if (!ours) throw new IOException(L.T("No es un archivo de ajustes del launcher.", "It is not a launcher settings file."));
            return p;
        }

        /// Applies what was chosen. F10's go into larp's settings.ini in place (its comments and the rest kept;
        /// the previous one beside it as settings.ini.bak). The game must be closed.
        internal static void Apply(Settings s, Pack p, bool game, bool launcher)
        {
            if (game)
            {
                if (p.F10.Count > 0)
                {
                    if (Game.AnyGameRunning()) throw new IOException(L.T("Cierra el juego antes de importar.", "Close the game before importing."));
                    // (The engine in use has none of its own yet: it starts from the ones there, as Handover does.)
                    string mine = Engines.F10In(Path.GetDirectoryName(F10File));
                    if (!File.Exists(mine) && File.Exists(F10File) && !Linked(F10File)) File.Copy(F10File, mine);
                    WriteF10(mine, p.F10);
                }
                foreach (string k in GameKeys) if (p.Game.ContainsKey(k)) s.Set(k, p.Game[k]);
                s.RemovePrefix("LarpFlag.");
                foreach (var kv in p.Game) if (kv.Key.StartsWith("LarpFlag.", StringComparison.OrdinalIgnoreCase)) s.Set(kv.Key, kv.Value);
                // (LarpDefaultsFor stays: without it the next start applied this card's defaults again and undid
                // the imported frame rate, texture budget and intro.)
            }
            if (launcher) foreach (var kv in p.Launcher) s.Set(kv.Key, kv.Value);
            s.Sanitize();
        }

        internal static void WriteF10(string file, List<KeyValuePair<string, string>> values)
        {
            string dir = Path.GetDirectoryName(file);
            foreach (string d in new[] { Game.LarpHome, Path.GetDirectoryName(Path.GetDirectoryName(dir)), Path.GetDirectoryName(dir), dir, file })
                if ((Directory.Exists(d) || File.Exists(d)) && Linked(d)) throw new IOException(L.T("Carpeta enlazada: ", "Linked folder: ") + d);
            Directory.CreateDirectory(dir);
            var lines = File.Exists(file) ? File.ReadAllLines(file).ToList() : new List<string>();
            foreach (var kv in values)
            {
                string section = kv.Key.Substring(0, kv.Key.IndexOf('.')), key = kv.Key.Substring(section.Length + 1);
                int start = lines.FindIndex(l => l.Trim() == "[" + section + "]");
                if (start < 0) { lines.Add(""); lines.Add("[" + section + "]"); lines.Add(key + " = " + kv.Value); continue; }
                int end = lines.FindIndex(start + 1, l => l.TrimStart().StartsWith("["));
                if (end < 0) end = lines.Count;
                int at = lines.FindIndex(start + 1, end - start - 1, l => Regex.IsMatch(l, @"^\s*" + Regex.Escape(key) + @"\s*="));
                if (at >= 0) lines[at] = key + " = " + kv.Value;
                else lines.Insert(end, key + " = " + kv.Value);
            }
            string tmp = file + ".importing";
            File.WriteAllLines(tmp, lines, new UTF8Encoding(false));
            if (File.Exists(file)) File.Replace(tmp, file, file + ".bak");
            else File.Move(tmp, file);
        }

        internal static bool Linked(string path)
        {
            try { return (File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0; }
            catch (Exception) { return true; }
        }
    }

    // ---- Saves: restore a backup, export, import a friend's ----------------------------------------------

    internal static class SaveTools
    {
        /// The active profile's backups (<home>\profiles\<n>\copias-partidas; without profiles <home>\copias-partidas).
        internal static string Backups { get { return Profiles.Backups; } }
        internal const string Manifest = "pasttelito-partida.txt";
        const long MaxBytes = 1L << 30;   // a save is a few MB: 1 GB is far beyond any
        const int MaxFiles = 20000;

        internal sealed class Backup { internal string Dir, Label; internal DateTime When; internal long Bytes; }

        /// A backup's folder name: "<date>" (before a start), "<date>_antes-de-restaurar", "<date>_antes-de-importar",
        /// with "-2", "-3"... when another one was made in the same second. (A copy under way: ".copiando-...", never listed.)
        internal static readonly Regex BackupName = new Regex(@"^(\d{4}-\d\d-\d\d_\d\d-\d\d-\d\d)(_[a-z-]+?)?(-\d{1,2})?$");
        /// The rotation's ones (made before a start): "<date>" or "<date>-<n>".
        internal static readonly Regex StartBackupName = new Regex(@"^\d{4}-\d\d-\d\d_\d\d-\d\d-\d\d(-\d{1,2})?$");
        /// Oldest to newest by name: the date, then "-2" before "-10".
        internal static string OrderKey(string dir)
        {
            Match m = BackupName.Match(Path.GetFileName(dir));
            if (!m.Success) return Path.GetFileName(dir);
            string n = m.Groups[3].Success ? m.Groups[3].Value.Substring(1) : "1";
            return m.Groups[1].Value + "|" + n.PadLeft(2, '0') + "|" + m.Groups[2].Value;
        }
        static readonly Regex TempName =new Regex(@"^\.copiando-(\d{4}-\d\d-\d\d_\d\d-\d\d-\d\d)-[0-9a-f]{8}$");

        /// A backup made whole or not at all: `fill` copies into a temporary folder beside the others (false: nothing
        /// to copy), which takes its name (`name`, or `name`-2, -3... if taken) only once complete. A copy cut short
        /// (a full disk, the PC turned off) stays a ".copiando-" folder: not listed, not restored, not counted in
        /// the rotation, deleted at a later backup once it is an hour old. Null when there was nothing to copy.
        internal static string MakeBackup(Settings s, string root, string name, Func<string, bool> fill)
        {
            Directory.CreateDirectory(root);
            if (SharedSettings.Linked(root)) throw new IOException(L.T("Carpeta enlazada: ", "Linked folder: ") + root);
            CleanTemps(s, root);
            string tmp = Path.Combine(root, ".copiando-" + DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss", CultureInfo.InvariantCulture) + "-" + Guid.NewGuid().ToString("N").Substring(0, 8));
            bool any;
            try { any = fill(tmp); }
            catch { try { if (Directory.Exists(tmp)) DeletePlain(tmp); } catch (Exception) { } throw; }
            if (!any) { if (Directory.Exists(tmp)) DeletePlain(tmp); return null; }
            for (int i = 1; i < 100; i++)
            {
                string to = Path.Combine(root, name + (i > 1 ? "-" + i.ToString(CultureInfo.InvariantCulture) : ""));
                if (Directory.Exists(to) || File.Exists(to)) continue;
                try { Directory.Move(tmp, to); return to; }
                catch (IOException) { if (!Directory.Exists(to)) throw; }   // taken meanwhile: the next number
            }
            throw new IOException(L.T("Demasiadas copias en el mismo segundo.", "Too many backups in the same second."));
        }

        /// Copies of ours cut short, an hour old or more (a newer one may still be under way). Only our own form.
        static void CleanTemps(Settings s, string root)
        {
            try
            {
                foreach (string d in Directory.GetDirectories(root))
                {
                    Match m = TempName.Match(Path.GetFileName(d));
                    DateTime when;
                    if (!m.Success || !DateTime.TryParseExact(m.Groups[1].Value, "yyyy-MM-dd_HH-mm-ss", CultureInfo.InvariantCulture, DateTimeStyles.None, out when)) continue;
                    if (DateTime.Now - when < TimeSpan.FromHours(1)) continue;
                    Migration.SafeDelete(d, true, s.GameDir);
                }
            }
            catch (Exception) { }
        }

        /// The backups, newest first. "<date>" (before a start), "<date>_antes-de-restaurar", "<date>_antes-de-importar".
        internal static List<Backup> List()
        {
            var list = new List<Backup>();
            if (!Directory.Exists(Backups) || SharedSettings.Linked(Backups)) return list;
            foreach (string d in Directory.GetDirectories(Backups))
            {
                Match m = BackupName.Match(Path.GetFileName(d));
                DateTime when;
                if (!m.Success || SharedSettings.Linked(d) || !DateTime.TryParseExact(m.Groups[1].Value, "yyyy-MM-dd_HH-mm-ss", CultureInfo.InvariantCulture, DateTimeStyles.None, out when)) continue;
                long bytes = 0;
                try { bytes = new DirectoryInfo(d).EnumerateFiles("*", SearchOption.AllDirectories).Sum(f => f.Length); } catch (Exception) { }
                if (bytes == 0) continue;
                string tag = m.Groups[2].Value;
                list.Add(new Backup { Dir = d, When = when, Bytes = bytes,
                    Label = tag == "_antes-de-restaurar" ? L.T("antes de restaurar otra", "before restoring another")
                          : tag == "_antes-de-importar" ? L.T("antes de importar una", "before importing one")
                          : tag == "_antes-de-cambiar-motor" ? L.T("antes de usar otro motor", "before using another engine")
                          : L.T("antes de jugar", "before playing") });
            }
            return list.OrderByDescending(b => OrderKey(b.Dir), StringComparer.Ordinal).ToList();
        }

        /// A copy of the current saves (and storage) kept apart: the 10-backup rotation never deletes these.
        internal static string Keep(Settings s, string why)
        {
            if (!Directory.Exists(s.DataDir)) return null;
            return MakeBackup(s, Backups, DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss", CultureInfo.InvariantCulture) + "_" + why, to =>
            {
                bool any = false;
                foreach (string title in Directory.GetDirectories(s.DataDir))
                    foreach (string part in new[] { "saves", "storage" })
                    {
                        string from = Path.Combine(title, part);
                        if (!Directory.Exists(from) || Directory.GetFileSystemEntries(from).Length == 0) continue;
                        CopyPlain(from, Path.Combine(to, Path.GetFileName(title), part));
                        any = true;
                    }
                return any;
            });
        }

        /// Restores a backup: what it has (saves, storage) replaces the current, after a copy of the current.
        internal static void Restore(Settings s, string backup)
        {
            Ready(s);
            if (!Game.IsInside(backup, Backups) || SharedSettings.Linked(backup)) throw new IOException("not a backup: " + backup);
            // (A copy cut short, ".copiando-...", is not one.)
            if (!BackupName.IsMatch(Path.GetFileName(Path.GetFullPath(backup).TrimEnd('\\')))) throw new IOException("not a backup: " + backup);
            var parts = new List<KeyValuePair<string, string>>();   // from -> to
            foreach (string title in Directory.GetDirectories(backup))
            {
                if (!Regex.IsMatch(Path.GetFileName(title), "^[0-9A-Fa-f]{8}$")) continue;
                foreach (string part in new[] { "saves", "storage" })
                {
                    string from = Path.Combine(title, part);
                    if (Directory.Exists(from) && Directory.GetFileSystemEntries(from).Length > 0)
                        parts.Add(new KeyValuePair<string, string>(from, Path.Combine(s.DataDir, Path.GetFileName(title), part)));
                }
            }
            if (parts.Count == 0) throw new IOException(L.T("Esa copia está vacía.", "That backup is empty."));
            Keep(s, "antes-de-restaurar");
            foreach (var kv in parts) Swap(s, kv.Value, tmp => CopyPlain(kv.Key, tmp));
        }

        /// A zip of the saves (not the settings in storage) to give a friend.
        internal static int Export(Settings s, string zip) { return Export(s.DataDir, zip); }

        /// Whether a data folder (the active profile's or another's) has saves to export.
        internal static bool HasSaves(string dataDir)
        {
            try
            {
                string saves = Path.Combine(dataDir, SharedSettings.Title, "saves");
                return Directory.Exists(saves) && !SharedSettings.Linked(saves) && Directory.EnumerateFiles(saves, "*", SearchOption.AllDirectories).Any();
            }
            catch (Exception) { return false; }
        }

        /// The same zip from any data folder (a profile about to be deleted: Profiles.DeleteKeepingSaves).
        internal static int Export(string dataDir, string zip)
        {
            int n = 0;
            string saves = Path.Combine(dataDir, SharedSettings.Title, "saves");
            if (!Directory.Exists(saves) || SharedSettings.Linked(saves) || Directory.GetFiles(saves, "*", SearchOption.AllDirectories).Length == 0)
                throw new IOException(L.T("Todavía no tienes partidas guardadas.", "You have no saves yet."));
            LarpVersions.PlainTree(saves);
            string tmp = zip + ".tmp";
            if (File.Exists(tmp)) File.Delete(tmp);
            try
            {
                using (var z = ZipFile.Open(tmp, ZipArchiveMode.Create))
                {
                    var m = z.CreateEntry(Manifest);
                    using (var w = new StreamWriter(m.Open(), new UTF8Encoding(false)))
                        w.Write("format = 1\r\ntitle = " + SharedSettings.Title + "\r\ndate = " + DateTime.Now.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture) + "\r\nlauncher = " + BuildInfo.Version + "\r\n");
                    foreach (string f in Directory.GetFiles(saves, "*", SearchOption.AllDirectories))
                    {
                        string rel = SharedSettings.Title + "/saves/" + f.Substring(saves.Length + 1).Replace('\\', '/');
                        using (var src = new FileStream(f, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                        using (var dst = z.CreateEntry(rel, CompressionLevel.Optimal).Open())
                            src.CopyTo(dst);
                        n++;
                    }
                }
            }
            catch
            {
                // (a save in use, a full disk: no half zip left behind)
                try { if (File.Exists(tmp)) File.Delete(tmp); } catch (Exception) { }
                throw;
            }
            if (n == 0) { File.Delete(tmp); throw new IOException(L.T("Todavía no tienes partidas guardadas.", "You have no saves yet.")); }
            if (File.Exists(zip)) File.Delete(zip);
            File.Move(tmp, zip);
            return n;
        }

        /// What a save zip holds (checked: ours, only <title>/saves/..., sizes), its date.
        internal static string Check(string zip, out int files)
        {
            files = 0;
            string date = "";
            using (var z = ZipFile.OpenRead(zip))
            {
                var m = z.GetEntry(Manifest);
                if (m == null) throw new IOException(L.T("No es una partida exportada con el launcher.", "It is not a save exported with the launcher."));
                using (var r = new StreamReader(m.Open()))
                {
                    string text = r.ReadToEnd();
                    if (!Regex.IsMatch(text, @"(?m)^format = 1\r?$")) throw new IOException(L.T("Formato de partida desconocido.", "Unknown save format."));
                    Match d = Regex.Match(text, @"(?m)^date = ([0-9: -]{10,16})\r?$");
                    if (d.Success) date = d.Groups[1].Value;
                }
                long total = 0;
                foreach (var e in z.Entries)
                {
                    if (e.FullName == Manifest) continue;
                    if (e.FullName.EndsWith("/")) continue;
                    if (!SafeEntry(e.FullName)) throw new IOException(L.T("La partida trae un archivo que no es de partida: ", "The save holds a file that is not a save's: ") + e.FullName);
                    total += e.Length;
                    files++;
                    if (files > MaxFiles || total > MaxBytes) throw new IOException(L.T("La partida es demasiado grande.", "The save is too big."));
                }
                if (files == 0) throw new IOException(L.T("La partida está vacía.", "The save is empty."));
            }
            return date;
        }

        internal static bool SafeEntry(string name)
        {
            if (!Regex.IsMatch(name, @"^[0-9A-Fa-f]{8}/saves/[A-Za-z0-9_~.\- /]+$")) return false;
            foreach (string seg in name.Split('/')) if (seg.Length == 0 || seg == "." || seg == ".." || seg.EndsWith(".") || seg.EndsWith(" ")) return false;
            return true;
        }

        /// A friend's saves replace yours (yours copied first, to restore whenever). Your game settings (storage) stay.
        internal static void Import(Settings s, string zip)
        {
            Ready(s);
            int files;
            Check(zip, out files);
            Keep(s, "antes-de-importar");
            using (var z = ZipFile.OpenRead(zip))
            {
                var titles = z.Entries.Where(e => e.FullName != Manifest && !e.FullName.EndsWith("/")).Select(e => e.FullName.Substring(0, 8)).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
                foreach (string title in titles)
                {
                    string target = Path.Combine(s.DataDir, title.ToUpperInvariant(), "saves");
                    Swap(s, target, tmp =>
                    {
                        string root = Path.GetFullPath(tmp) + "\\";
                        foreach (var e in z.Entries)
                        {
                            if (e.FullName == Manifest || e.FullName.EndsWith("/") || !e.FullName.StartsWith(title + "/saves/", StringComparison.OrdinalIgnoreCase)) continue;
                            if (!SafeEntry(e.FullName)) throw new IOException(e.FullName);
                            string to = Path.GetFullPath(Path.Combine(tmp, e.FullName.Substring(title.Length + 7).Replace('/', '\\')));
                            if (!to.StartsWith(root, StringComparison.OrdinalIgnoreCase)) throw new IOException(e.FullName);
                            Directory.CreateDirectory(Path.GetDirectoryName(to));
                            e.ExtractToFile(to, false);
                        }
                    });
                }
            }
        }

        /// The saves in a folder someone copied as it is (not a zip): the game's folder (7952987A), its "saves"
        /// folder, a data folder holding it, or a folder holding "saves". Title → its saves folder; checked like
        /// a zip (only plain files with save names, no links, sizes). Throws with what to tell otherwise.
        internal static Dictionary<string, string> FolderSaves(Settings s, string dir, out int files)
        {
            files = 0;
            dir = Path.GetFullPath(dir);
            if (dir.Length > 3) dir = dir.TrimEnd('\\');   // (a drive's root keeps its \: "C:" alone is C's current folder)
            if (!Directory.Exists(dir)) throw new IOException(L.T("Esa carpeta no existe.", "That folder does not exist."));
            var found = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            Func<string, bool> isTitle = n => Regex.IsMatch(n ?? "", "^[0-9A-Fa-f]{8}$");
            string name = Path.GetFileName(dir), parent = Path.GetFileName(Path.GetDirectoryName(dir) ?? "");
            if (name.Equals("saves", StringComparison.OrdinalIgnoreCase))
                found[isTitle(parent) ? parent.ToUpperInvariant() : SharedSettings.Title] = dir;
            else if (isTitle(name) && Directory.Exists(Path.Combine(dir, "saves")))
                found[name.ToUpperInvariant()] = Path.Combine(dir, "saves");
            else
            {
                foreach (string t in Directory.GetDirectories(dir))
                    if (isTitle(Path.GetFileName(t)) && Directory.Exists(Path.Combine(t, "saves"))) found[Path.GetFileName(t).ToUpperInvariant()] = Path.Combine(t, "saves");
                if (found.Count == 0 && Directory.Exists(Path.Combine(dir, "saves"))) found[SharedSettings.Title] = Path.Combine(dir, "saves");
            }
            if (found.Count == 0)
                throw new NoSavesException(L.T("En esa carpeta no hay partidas. Elige la carpeta de la partida (la que se llama " + SharedSettings.Title + " o la carpeta saves que tiene dentro).",
                                          "There are no saves in that folder. Choose the save's folder (the one named " + SharedSettings.Title + ", or the saves folder inside it)."));
            string mine = Path.GetFullPath(s.DataDir).TrimEnd('\\') + "\\";
            long total = 0;
            foreach (var kv in found)
            {
                string saves = Path.GetFullPath(kv.Value).TrimEnd('\\');
                if ((saves + "\\").StartsWith(mine, StringComparison.OrdinalIgnoreCase))
                    throw new IOException(L.T("Esas son las partidas de este mismo perfil: no hace falta importarlas.", "Those are this profile's own saves: there is no need to import them."));
                LarpVersions.PlainTree(saves);
                foreach (string f in Directory.GetFiles(saves, "*", SearchOption.AllDirectories))
                {
                    string rel = kv.Key + "/saves/" + f.Substring(saves.Length + 1).Replace('\\', '/');
                    if (!SafeEntry(rel)) throw new IOException(L.T("La carpeta trae un archivo que no es de partida: ", "The folder holds a file that is not a save's: ") + f);
                    total += new FileInfo(f).Length;
                    files++;
                    if (files > MaxFiles || total > MaxBytes) throw new IOException(L.T("La partida es demasiado grande.", "The save is too big."));
                }
            }
            if (files == 0) throw new IOException(L.T("La partida está vacía.", "The save is empty."));
            return found;
        }

        /// FolderSaves found nothing there (the only error that lets PickedFolder look further up).
        internal sealed class NoSavesException : IOException { internal NoSavesException(string message) : base(message) { } }

        /// What the import window gave (not a zip): the folder it was in ("This folder") or the one holding the
        /// file picked; if that has no saves, up from there, but only through the save's own folders (one named
        /// saves or like a title, 7952987A), never to any folder above a file picked anywhere. Its folder and files.
        internal static string PickedFolder(Settings s, string picked, out int files)
        {
            string full = Path.GetFullPath(picked);
            string dir = Directory.Exists(full) ? full : Path.GetDirectoryName(full);
            if (dir == null) throw new NoSavesException(L.T("No se encontró una partida ahí.", "No save was found there."));
            try { FolderSaves(s, dir, out files); return dir; }
            catch (NoSavesException)
            {
                string d = Path.GetDirectoryName(dir);
                for (int up = 0; d != null && up < 8; up++, d = Path.GetDirectoryName(d))
                {
                    string n = Path.GetFileName(d);
                    if (!n.Equals("saves", StringComparison.OrdinalIgnoreCase) && !Regex.IsMatch(n, "^[0-9A-Fa-f]{8}$")) continue;
                    try { FolderSaves(s, d, out files); return d; }
                    catch (NoSavesException) { }   // (a folder that only looks like one: 20261209)
                }
                throw;
            }
        }

        /// Like Import, from a folder (FolderSaves): yours kept first, then each title's saves swapped in.
        internal static void ImportFolder(Settings s, string dir)
        {
            Ready(s);
            int files;
            var found = FolderSaves(s, dir, out files);
            Keep(s, "antes-de-importar");
            foreach (var kv in found)
            {
                string from = Path.GetFullPath(kv.Value).TrimEnd('\\');
                Swap(s, Path.Combine(s.DataDir, kv.Key, "saves"), tmp =>
                {
                    foreach (string f in Directory.GetFiles(from, "*", SearchOption.AllDirectories))
                    {
                        string to = Path.Combine(tmp, f.Substring(from.Length + 1));
                        Directory.CreateDirectory(Path.GetDirectoryName(to));
                        using (var src = new FileStream(f, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                        using (var dst = new FileStream(to, FileMode.CreateNew, FileAccess.Write))
                            src.CopyTo(dst);
                    }
                });
            }
        }

        /// A swap cut short (the PC turned off between its two moves): the previous saves back in place
        /// before the game starts. (Called before each start.)
        internal static void Recover(Settings s)
        {
            try
            {
                if (!Directory.Exists(s.DataDir) || SharedSettings.Linked(s.DataDir)) return;
                foreach (string title in Directory.GetDirectories(s.DataDir))
                    foreach (string part in new[] { "saves", "storage" })
                    {
                        string full = Path.Combine(title, part), old = full + ".replaced";
                        if (Directory.Exists(old) && !Directory.Exists(full) && !SharedSettings.Linked(old)) Directory.Move(old, full);
                    }
            }
            catch (Exception) { }
        }

        static void Ready(Settings s)
        {
            if (Game.AnyGameRunning()) throw new IOException(L.T("Cierra el juego primero.", "Close the game first."));
            foreach (string d in new[] { Settings.Home, Game.LarpHome, s.DataDir, Path.GetDirectoryName(s.DataDir), Backups })
                if (Directory.Exists(d) && SharedSettings.Linked(d)) throw new IOException(L.T("Carpeta enlazada: ", "Linked folder: ") + d);
            // A swap cut short first: the backup made next must hold the saves, not miss them.
            Recover(s);
        }

        /// Replaces `target` (a data\<title>\saves or storage) with what `fill` puts in a new folder beside it.
        /// Cut short at any point, the next time finds either the old one or the new one in place.
        internal static void Swap(Settings s, string target, Action<string> fill)
        {
            string dataDir = Path.GetFullPath(s.DataDir).TrimEnd('\\');
            string full = Path.GetFullPath(target);
            string name = Path.GetFileName(full);
            if ((name != "saves" && name != "storage") || !string.Equals(Path.GetDirectoryName(Path.GetDirectoryName(full)), dataDir, StringComparison.OrdinalIgnoreCase))
                throw new IOException("not a save folder: " + target);
            string titleDir = Path.GetDirectoryName(full);
            Directory.CreateDirectory(titleDir);
            if (SharedSettings.Linked(titleDir)) throw new IOException(L.T("Carpeta enlazada: ", "Linked folder: ") + titleDir);
            string tmp = full + ".restoring", old = full + ".replaced";
            // What a cut-short time left: the old one back if it was moved and the new one not yet in place.
            if (Directory.Exists(old) && !Directory.Exists(full)) Directory.Move(old, full);
            foreach (string leftover in new[] { tmp, old }) if (Directory.Exists(leftover)) DeletePlain(leftover);
            if (Directory.Exists(full)) LarpVersions.PlainTree(full);
            fill(tmp);
            if (Directory.Exists(full)) Directory.Move(full, old);
            try { Directory.Move(tmp, full); }
            catch { if (Directory.Exists(old) && !Directory.Exists(full)) Directory.Move(old, full); throw; }
            if (Directory.Exists(old)) DeletePlain(old);
        }

        static void CopyPlain(string from, string to)
        {
            LarpVersions.PlainTree(from);
            Directory.CreateDirectory(to);
            foreach (string f in Directory.GetFiles(from))
                using (var src = new FileStream(f, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                using (var dst = new FileStream(Path.Combine(to, Path.GetFileName(f)), FileMode.CreateNew, FileAccess.Write))
                    src.CopyTo(dst);
            foreach (string d in Directory.GetDirectories(from)) CopyPlain(d, Path.Combine(to, Path.GetFileName(d)));
        }

        static void DeletePlain(string dir)
        {
            LarpVersions.PlainTree(dir);
            foreach (FileInfo f in new DirectoryInfo(dir).EnumerateFiles("*", SearchOption.AllDirectories)) f.IsReadOnly = false;
            Directory.Delete(dir, true);
        }
    }

    // ---- The window's side ------------------------------------------------------------------------------

    public sealed partial class Ui
    {
        DateTime playTick = DateTime.MinValue;
        double playUnsaved, playCarry;
        bool showBackups;

        /// Called every second by the clock: the time the game is open (not the shader making).
        void CountPlayTime(bool gameOpen)
        {
            DateTime now = DateTime.Now;
            if (gameOpen && playTick > DateTime.MinValue)
            {
                double step = Math.Min((now - playTick).TotalSeconds, 5);   // (a sleeping PC is not play)
                // (The part under a second is carried to the next tick: cut off at every tick, about half the time was lost.)
                double total = ParseSeconds(s.Get("PlayedSeconds", "0")) + step + playCarry;
                long whole = (long)total;
                playCarry = total - whole;
                s.Set("PlayedSeconds", whole.ToString(CultureInfo.InvariantCulture));
                s.Set("LastPlayed", now.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture));
                playUnsaved += step;
                if (playUnsaved >= 60) { playUnsaved = 0; try { s.Save(); } catch (Exception) { } }
            }
            else if (!gameOpen && playUnsaved > 0) { playUnsaved = 0; try { s.Save(); } catch (Exception) { } }
            playTick = gameOpen ? now : DateTime.MinValue;
        }

        static CultureInfo Culture() { return new CultureInfo(L.T("es-ES", "en-US")); }

        static double ParseSeconds(string v)
        {
            long n;
            return long.TryParse(v, NumberStyles.None, CultureInfo.InvariantCulture, out n) && n >= 0 ? n : 0;
        }

        /// "12 h 5 min played" (nothing under a minute).
        string PlayTimeText()
        {
            long secs = (long)ParseSeconds(s.Get("PlayedSeconds", "0"));
            if (secs < 60) return "";
            long h = secs / 3600, m = secs % 3600 / 60;
            return (h > 0 ? h + " h " : "") + m + " min" + L.T(" jugados", " played");
        }

        string LastPlayedText()
        {
            DateTime when;
            if (!DateTime.TryParseExact(s.Get("LastPlayed", ""), "yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out when)) return "";
            return L.T("Última vez: ", "Last played: ") + when.ToString(L.T("d 'de' MMMM, HH:mm", "MMMM d, HH:mm"), Culture());
        }

        // ---- larp's release notes ----

        void ShowNotes(LarpVersions.Entry e)
        {
            string text = NotesText(e.Notes);
            if (text.Length == 0) text = L.T("Esta versión no trae notas.", "This release has no notes.");
            string url = e.Url != null && e.Url.StartsWith("https://github.com/larpcity/", StringComparison.Ordinal) ? e.Url : null;
            Ask(L.T("Novedades de larp ", "What's new in larp ") + e.Tag.TrimStart('v', 'V'),
                L.T("(Escritas por larp, en inglés)\n\n", "") + text,
                L.T("Cerrar", "Close"), url != null ? L.T("Ver en GitHub", "Open on GitHub") : null,
                null, url == null ? (Action)null : () => OpenLink(url));
            dialogEscNothing = true;
        }

        /// GitHub's markdown as plain text: headings, quotes, bold, code and links made readable, at most ~6000 characters.
        internal static string NotesText(string md)
        {
            if (string.IsNullOrEmpty(md)) return "";
            var o = new StringBuilder();
            foreach (string raw in md.Replace("\r\n", "\n").Split('\n'))
            {
                string l = raw.TrimEnd();
                l = Regex.Replace(l, @"^(\s*>)+\s?", "");
                if (Regex.IsMatch(l, @"^\s*\[!(NOTE|WARNING|TIP|IMPORTANT|CAUTION)\]\s*$")) { l = "⚠ " + Regex.Match(l, @"\[!(\w+)\]").Groups[1].Value; }
                l = Regex.Replace(l, @"^#{1,6}\s*", "");
                l = Regex.Replace(l, @"!\[[^\]]*\]\([^)]*\)", "");
                l = Regex.Replace(l, @"\[([^\]]+)\]\((https?://[^)]+)\)", "$1");
                l = Regex.Replace(l, @"<[^>]{1,200}>", "");
                l = l.Replace("**", "").Replace("__", "").Replace("`", "");
                l = Regex.Replace(l, @"(?<![\w*])\*([^*\s][^*]*?)\*(?![\w*])", "$1");
                l = Regex.Replace(l, @"^(\s*)[-*+]\s+", "$1• ");
                if (Regex.IsMatch(l, @"^\s*(\|?\s*:?-{3,}:?\s*)+\|?\s*$")) continue;   // a table's ruler
                if (l.Trim().Length == 0 && (o.Length == 0 || o.ToString().EndsWith("\n\n"))) continue;
                o.Append(l).Append('\n');
                if (o.Length > 6000) { o.Append("…\n"); break; }
            }
            return o.ToString().Trim();
        }

        // ---- Settings to share ----

        void ExportSettings()
        {
            Ask(L.T("Exportar ajustes", "Export settings"),
                L.T("Se guarda un archivo pequeño que puedes pasar a un amigo: en su launcher, Ajustes → General → Importar ajustes.\n\n" +
                    "Ajustes del juego: consola, FPS, texturas, intro, pantalla completa, opciones de larp y los del menú F10 (DLSS/FSR, frame gen, calidad…). La resolución y el idioma no se incluyen: dependen de cada PC.\n" +
                    "Ajustes del launcher: fondo animado, minimizar al jugar, prioridad y actualizaciones automáticas.\n\nNo lleva rutas, partidas ni datos de tu PC.",
                    "A small file is saved that you can give a friend: in their launcher, Settings → General → Import settings.\n\n" +
                    "Game settings: console, FPS, textures, intro, full screen, larp's options and the F10 menu's (DLSS/FSR, frame gen, quality…). The resolution and language are left out: they depend on each PC.\n" +
                    "Launcher settings: moving background, minimize while playing, priority and automatic updates.\n\nIt holds no paths, saves or data of your PC."),
                L.T("Guardar archivo…", "Save file…"), L.T("Cancelar", "Cancel"),
                () =>
                {
                    bool game = dialogCheck.IsChecked == true, launcher = dialogCheck2.IsChecked == true;
                    if (!game && !launcher) { Message(L.T("No se ha exportado nada", "Nothing was exported"), L.T("Marca al menos una casilla.", "Tick at least one box.")); return; }
                    var d = new Microsoft.Win32.SaveFileDialog
                    {
                        FileName = L.T("ajustes", "settings") + "-ItsNotPasttelito.ini",
                        Filter = L.T("Ajustes del launcher", "Launcher settings") + " (*.ini)|*.ini",
                        AddExtension = true, OverwritePrompt = true
                    };
                    if (d.ShowDialog(w) != true) return;
                    try
                    {
                        var p = SharedSettings.Collect(s);
                        SharedSettings.Write(d.FileName, p, game, launcher);
                        Message(L.T("Ajustes exportados", "Settings exported"), d.FileName);
                    }
                    catch (Exception e) { Message(L.T("No se pudieron exportar", "They could not be exported"), e.Message); }
                }, null);
            Checks(L.T("Ajustes del juego (gráficos y F10)", "Game settings (graphics and F10)"), true, L.T("Ajustes del launcher", "Launcher settings"), true);
        }

        void ImportSettings()
        {
            if (!CanChangeVersion()) return;
            var d = new Microsoft.Win32.OpenFileDialog { Filter = L.T("Ajustes del launcher", "Launcher settings") + " (*.ini)|*.ini|" + L.T("Todos", "All") + " (*.*)|*.*" };
            if (d.ShowDialog(w) != true) return;
            SharedSettings.Pack p;
            bool hasGame, hasLauncher;
            int skipped;
            try { p = SharedSettings.Read(d.FileName, out hasGame, out hasLauncher, out skipped); }
            catch (Exception e) { Message(L.T("No se puede importar", "It cannot be imported"), e.Message); return; }
            if (!hasGame && !hasLauncher) { Message(L.T("No se puede importar", "It cannot be imported"), L.T("El archivo no trae ajustes.", "The file holds no settings.")); return; }
            Ask(L.T("Importar ajustes", "Import settings"),
                L.T("Del archivo ", "From ") + Path.GetFileName(d.FileName) + ":\n"
                + (hasGame ? L.T("• Ajustes del juego: ", "• Game settings: ") + (p.Game.Count + p.F10.Count) + L.T(" (los de F10 se escriben en larp; el anterior queda como settings.ini.bak)\n", " (F10's are written into larp's; the previous one stays as settings.ini.bak)\n") : "")
                + (hasLauncher ? L.T("• Ajustes del launcher: ", "• Launcher settings: ") + p.Launcher.Count + "\n" : "")
                + (skipped > 0 ? string.Format(L.T("• {0} líneas desconocidas o no válidas se ignoran.\n", "• {0} unknown or invalid lines are ignored.\n"), skipped) : "")
                + L.T("\nTu idioma, tu resolución, tu carpeta del juego, tus versiones de larp y tus partidas no cambian.", "\nYour language, resolution, game folder, larp versions and saves do not change."),
                L.T("Importar", "Import"), L.T("Cancelar", "Cancel"),
                () =>
                {
                    bool game = hasGame && dialogCheck.IsChecked == true, launcher = hasLauncher && dialogCheck2.IsChecked == true;
                    if (!game && !launcher) { Message(L.T("No se ha importado nada", "Nothing was imported"), L.T("Marca al menos una casilla.", "Tick at least one box.")); return; }
                    try
                    {
                        SharedSettings.Apply(s, p, game, launcher);
                        SaveQuietly();
                        Refresh();
                        BuildSettingsLater();
                        Message(L.T("Ajustes importados", "Settings imported"), L.T("Listo. Se aplican la próxima vez que juegues.", "Done. They apply the next time you play."));
                    }
                    catch (Exception e) { Message(L.T("No se pudieron importar", "They could not be imported"), e.Message); }
                }, null);
            Checks(hasGame ? L.T("Ajustes del juego (gráficos y F10)", "Game settings (graphics and F10)") : null, hasGame,
                   hasLauncher ? L.T("Ajustes del launcher", "Launcher settings") : null, hasLauncher);
        }

        /// The dialog's two boxes (null: hidden), after Ask.
        void Checks(string first, bool firstOn, string second, bool secondOn)
        {
            dialogCheck.Visibility = first != null ? Visibility.Visible : Visibility.Collapsed;
            dialogCheck.Content = first; dialogCheck.IsChecked = firstOn;
            dialogCheck2.Visibility = second != null ? Visibility.Visible : Visibility.Collapsed;
            dialogCheck2.Content = second; dialogCheck2.IsChecked = secondOn;
        }

        // ---- Saves ----

        void SaveTools_()
        {
            Header(L.T("Tus partidas", "Your saves"));
            Note(L.T("Restaura una copia de seguridad, o pasa tu partida a un amigo y usa la suya. Antes de restaurar o importar, el launcher guarda una copia de las tuyas (no se borra sola): siempre puedes volver.",
                     "Restore a backup, or give your save to a friend and use theirs. Before restoring or importing, the launcher keeps a copy of yours (never deleted by itself): you can always go back."), null);
            var row = new WrapPanel { Margin = new Thickness(0, 4, 0, 0) };
            row.Children.Add(SmallButton(showBackups ? L.T("Ocultar copias", "Hide backups") : L.T("Restaurar una copia…", "Restore a backup…"), () => { showBackups = !showBackups; BuildSettingsLater(); }));
            row.Children.Add(SmallButton(L.T("Exportar partida…", "Export save…"), ExportSave));
            row.Children.Add(SmallButton(L.T("Importar partida…", "Import save…"), ImportSave));
            settingsBody.Children.Add(row);
            if (!showBackups) return;
            var list = SaveTools.List();
            if (list.Count == 0) { Note(L.T("Aún no hay copias: se hace una cada vez que juegas.", "No backups yet: one is made every time you play."), null); return; }
            foreach (var b in list.Take(30))
            {
                var bb = b;
                Card(b.When.ToString(L.T("d 'de' MMMM yyyy, HH:mm", "MMMM d yyyy, HH:mm"), Culture()), new Border[0],
                     b.Label + " · " + (b.Bytes < 1048576 ? (Math.Max(1, b.Bytes / 1024) + " KB") : string.Format("{0:0.0} MB", b.Bytes / 1048576.0)),
                     new[] { Act(L.T("Restaurar", "Restore"), () => AskRestore(bb), true) }, null);
            }
        }

        void AskRestore(SaveTools.Backup b)
        {
            if (!CanChangeVersion()) return;
            Ask(L.T("¿Restaurar esta copia?", "Restore this backup?"),
                L.T("Tus partidas vuelven a como estaban el ", "Your saves go back to how they were on ") + b.When.ToString(L.T("d 'de' MMMM, HH:mm", "MMMM d, HH:mm"), Culture()) + ".\n\n"
                + L.T("Antes se guarda una copia de las actuales (\"antes de restaurar otra\"), así que puedes deshacerlo.", "A copy of the current ones is kept first (\"before restoring another\"), so you can undo it."),
                L.T("Restaurar", "Restore"), L.T("Cancelar", "Cancel"),
                () =>
                {
                    try { SaveTools.Restore(s, b.Dir); Message(L.T("Copia restaurada", "Backup restored"), L.T("Listo: la verás al abrir el juego.", "Done: you will see it when the game opens.")); }
                    catch (Exception e) { Message(L.T("No se pudo restaurar", "It could not be restored"), e.Message); }
                    BuildSettingsLater();
                }, null);
        }

        void ExportSave()
        {
            var d = new Microsoft.Win32.SaveFileDialog
            {
                FileName = L.T("partida-GTA6-", "save-GTA6-") + DateTime.Now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) + ".zip",
                Filter = "Zip (*.zip)|*.zip", AddExtension = true, OverwritePrompt = true
            };
            if (d.ShowDialog(w) != true) return;
            try
            {
                int n = SaveTools.Export(s, d.FileName);
                Message(L.T("Partida exportada", "Save exported"),
                        d.FileName + "\n\n" + string.Format(L.T("{0} archivos. Tu amigo la abre con Ajustes → Carpetas y ayuda → Importar partida. Tus ajustes del juego no van dentro.", "{0} files. Your friend opens it with Settings → Folders and help → Import save. Your game settings are not in it."), n));
            }
            catch (Exception e) { Message(L.T("No se pudo exportar", "It could not be exported"), e.Message); }
        }

        /// One button, one window for both: a zip exported with the launcher, or the save's folder copied as it is
        /// (go into it and press Open, or pick any file inside it). Which one it is, is told from what was picked.
        void ImportSave()
        {
            if (!CanChangeVersion()) return;
            string here = L.T("Esta carpeta", "This folder");
            var d = new Microsoft.Win32.OpenFileDialog
            {
                Title = L.T("Importar partida: elige el .zip, o entra en la carpeta de la partida y pulsa Abrir",
                            "Import save: choose the .zip, or go into the save's folder and press Open"),
                Filter = L.T("Partida (.zip o carpeta)", "Save (.zip or folder)") + "|*.zip;" + here + "|" + L.T("Todos los archivos", "All files") + " (*.*)|*.*",
                FileName = here, CheckFileExists = false, CheckPathExists = true, ValidateNames = false, DereferenceLinks = true,
            };
            if (d.ShowDialog(w) != true) return;
            string picked = d.FileName;
            try
            {
                if (File.Exists(picked) && string.Equals(Path.GetExtension(picked), ".zip", StringComparison.OrdinalIgnoreCase))
                {
                    int files;
                    string date = SaveTools.Check(picked, out files);
                    ConfirmImport(picked, date, files, () => SaveTools.Import(s, picked));
                    return;
                }
                // A folder: the one it was in ("This folder") or the one holding the file picked (SaveTools.PickedFolder).
                int count;
                string found = SaveTools.PickedFolder(s, picked, out count);
                ConfirmImport(found, "", count, () => SaveTools.ImportFolder(s, found));
            }
            catch (InvalidDataException) { Message(L.T("No se puede importar", "It cannot be imported"), L.T("El archivo no es un .zip válido o está dañado.", "The file is not a valid .zip or it is damaged.")); }
            catch (Exception e) { Message(L.T("No se puede importar", "It cannot be imported"), e.Message); }
        }

        void ConfirmImport(string file, string date, int files, Action import)
        {
            Ask(L.T("¿Usar esta partida?", "Use this save?"),
                (Directory.Exists(file) ? L.T("Carpeta: ", "Folder: ") + file : Path.GetFileName(file)) + (date.Length > 0 ? " (" + date + ")" : "") + "\n\n"
                + L.T("Sus partidas sustituyen a las tuyas (el juego guarda todas las ranuras juntas: no se pueden mezclar sin estropearlas). Las tuyas se guardan antes en una copia (\"antes de importar una\") que no se borra sola: para volver, Restaurar una copia.\n\nTus ajustes del juego no cambian.",
                      "Their saves replace yours (the game keeps every slot together: they cannot be mixed without breaking them). Yours are kept first in a backup (\"before importing one\") that is never deleted by itself: to go back, Restore a backup.\n\nYour game settings do not change."),
                L.T("Usar esta partida", "Use this save"), L.T("Cancelar", "Cancel"),
                () =>
                {
                    try { import(); Message(L.T("Partida importada", "Save imported"), L.T("Listo: la verás al abrir el juego.", "Done: you will see it when the game opens.")); }
                    catch (Exception e) { Message(L.T("No se pudo importar", "It could not be imported"), e.Message); }
                    BuildSettingsLater();
                }, null);
        }
    }
}
