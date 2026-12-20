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
                case "FrameRate": return v == "20" || v == "30" || v == "40" || v == "60" || v == "120";
                case "StreamBudget": { long n; return long.TryParse(v, NumberStyles.None, CultureInfo.InvariantCulture, out n) && n >= 0 && n <= 17592186044415L; }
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
                if (m.Success && F10Value(m.Groups[2].Value.Trim()))
                    list.Add(new KeyValuePair<string, string>((section.Length > 0 ? section + "." : "") + m.Groups[1].Value, m.Groups[2].Value.Trim()));
            }
            return list;
        }

        static bool F10Value(string v) { return Regex.IsMatch(v, @"^[A-Za-z0-9 ._:+%/-]{0,40}$"); }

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
                else if (section == "f10" && Regex.IsMatch(k, @"^([a-z0-9_]{1,30}\.)?[a-z0-9_]{1,40}$") && F10Value(v) && !F10Skip.Contains(k.Substring(k.IndexOf('.') + 1))) p.F10.Add(new KeyValuePair<string, string>(k, v));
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
                    Profiles.Revision++;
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
                // (Those Vodka's options add have no section.)
                int dot = kv.Key.IndexOf('.');
                string section = dot < 0 ? "" : kv.Key.Substring(0, dot), key = kv.Key.Substring(dot + 1);
                var same = new Regex(@"^\s*" + Regex.Escape(key) + @"\s*=");
                int head = lines.FindIndex(l => l.TrimStart().StartsWith("["));
                if (dot < 0 || lines.Take(head < 0 ? lines.Count : head).Any(l => same.IsMatch(l)))
                {
                    int there = lines.FindIndex(l => same.IsMatch(l));
                    if (there >= 0) lines[there] = key + " = " + kv.Value; else lines.Insert(0, key + " = " + kv.Value);
                    continue;
                }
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
                    // Made before an import into a profile that had no saves yet: going back is having none again.
                    else if (part == "saves" && Path.GetFileName(Path.GetFullPath(backup).TrimEnd('\\')).Contains("_antes-de-importar") && Directory.Exists(Path.Combine(s.DataDir, Path.GetFileName(title), part)))
                        parts.Add(new KeyValuePair<string, string>("", Path.Combine(s.DataDir, Path.GetFileName(title), part)));
                }
            }
            if (parts.Count == 0) throw new IOException(L.T("Esa copia está vacía.", "That backup is empty."));
            Keep(s, "antes-de-restaurar");
            foreach (var kv in parts) Swap(s, kv.Value, tmp => { if (kv.Key.Length == 0) Directory.CreateDirectory(tmp); else CopyPlain(kv.Key, tmp); });
        }

        /// A zip of the saves (not the settings in storage) to give a friend.
        internal static int Export(Settings s, string zip)
        {
            // (With the game open a save could be copied half before and half after it writes.)
            if (Game.AnyGameRunning()) throw new IOException(L.T("Cierra el juego primero.", "Close the game first."));
            return Export(s.DataDir, zip);
        }

        /// Whether a data folder (the active profile's or another's) has saves to export.
        internal static bool HasSaves(string dataDir)
        {
            try
            {
                string saves = Path.Combine(dataDir, SharedSettings.Title, "saves");
                return Directory.Exists(saves) && !SharedSettings.Linked(saves)
                    && Directory.EnumerateDirectories(saves, "SARC*", SearchOption.AllDirectories).Any(d => Directory.EnumerateFiles(d, "*", SearchOption.AllDirectories).Any());
            }
            catch (Exception) { return false; }
        }

        /// The same zip from any data folder (a profile about to be deleted: Profiles.DeleteKeepingSaves).
        internal static int Export(string dataDir, string zip)
        {
            int n = 0;
            string saves = Path.Combine(dataDir, SharedSettings.Title, "saves");
            if (!HasSaves(dataDir))
                throw new IOException(L.T("Todavía no tienes partidas guardadas.", "You have no saves yet."));
            bool several;
            if (StoryPlayer(saves, out several) == null)   // (what Import would refuse later: not given out as a good copy)
                throw new IOException(L.T("Esta partida está dañada o es de un formato antiguo y la copia no se podría importar después. Abre el juego una vez, ciérralo y vuelve a exportarla.", "This save is damaged or in an old format and the copy could not be imported later. Open the game once, close it and export it again."));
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

        /// <user>/<scid>/<Name>~<hash>/v<N>/<file>: how every PC emulator of this family keeps a save (Victory, Mandy,
        /// larp, Vodka...), with whatever folders come before it in a zip.
        static readonly Regex Container = new Regex(@"^(?<before>(?:[^/]+/)*?)(?<rel>[0-9A-Fa-f]{16}/[0-9A-Fa-f]{8}(?:-[0-9A-Fa-f]{4}){3}-[0-9A-Fa-f]{12}/(?<name>[A-Za-z0-9_.\-]{1,64})~[0-9A-Fa-f]{16}/v[0-9]{1,18}/(?<file>[A-Za-z0-9_.\-]+(?:/[A-Za-z0-9_.\-]+){0,2}))$");

        /// The files a save zip brings, each with its place ("<title>/saves/..."): one exported with the launcher (its
        /// manifest: nothing but saves allowed), or another emulator's or tool's (only the saves in it are taken, the
        /// rest - notes, pictures - left out). Throws with what to tell otherwise.
        static List<KeyValuePair<ZipArchiveEntry, string>> Plan(ZipArchive z, out string date)
        {
            date = "";
            var list = new List<KeyValuePair<ZipArchiveEntry, string>>();
            long total = 0;
            var m = z.GetEntry(Manifest);
            if (m != null)
            {
                using (var r = new StreamReader(m.Open()))
                {
                    var head = new char[16 * 1024];   // (ours is five lines: a huge one is never unpacked whole)
                    int got = r.ReadBlock(head, 0, head.Length);
                    if (got == head.Length) throw new IOException(L.T("Formato de partida desconocido.", "Unknown save format."));
                    string text = new string(head, 0, got);
                    if (!Regex.IsMatch(text, @"(?m)^format = 1\r?$")) throw new IOException(L.T("Formato de partida desconocido.", "Unknown save format."));
                    Match d = Regex.Match(text, @"(?m)^date = ([0-9: -]{10,16})\r?$");
                    if (d.Success) date = d.Groups[1].Value;
                }
                foreach (var e in z.Entries)
                {
                    if (e.FullName == Manifest || e.FullName.EndsWith("/")) continue;
                    if (!SafeEntry(e.FullName)) throw new IOException(L.T("La partida trae un archivo que no es de partida: ", "The save holds a file that is not a save's: ") + e.FullName);
                    if (!e.FullName.StartsWith(SharedSettings.Title + "/", StringComparison.OrdinalIgnoreCase)) throw new IOException(L.T("Esa partida es de otro juego.", "That save is another game's."));
                    list.Add(new KeyValuePair<ZipArchiveEntry, string>(e, SharedSettings.Title + e.FullName.Substring(8)));
                }
            }
            else
            {
                string from = null;
                bool ps5 = false;
                foreach (var e in z.Entries)
                {
                    string name = e.FullName.Replace('\\', '/');
                    if (name.IndexOf("sdimg_", StringComparison.OrdinalIgnoreCase) >= 0) ps5 = true;
                    Match c = Container.Match(name);
                    if (name.EndsWith("/") || !c.Success) continue;
                    string before = c.Groups["before"].Value, rel = SharedSettings.Title + "/saves/" + c.Groups["rel"].Value;
                    Match other = Regex.Match(before, "(?:^|/)([0-9A-Fa-f]{8})/saves/$", RegexOptions.IgnoreCase);
                    if (other.Success && !other.Groups[1].Value.Equals(SharedSettings.Title, StringComparison.OrdinalIgnoreCase))
                        throw new IOException(L.T("Esa partida es de otro juego.", "That save is another game's."));
                    if (from == null) from = before;
                    else if (!from.Equals(before, StringComparison.OrdinalIgnoreCase))
                        throw new IOException(L.T("Ese .zip trae varias partidas a la vez. Descomprímelo y elige la carpeta de la que quieras usar.", "That .zip holds several saves at once. Unzip it and choose the folder of the one you want."));
                    if (!SafeEntry(rel)) throw new IOException(L.T("La partida trae un archivo que no es de partida: ", "The save holds a file that is not a save's: ") + e.FullName);
                    list.Add(new KeyValuePair<ZipArchiveEntry, string>(e, rel));
                }
                if (list.Count == 0)
                    throw new IOException(ps5 ? FromPs5
                        : L.T("En ese .zip no hay una partida que el launcher reconozca. Valen las exportadas con el launcher y las de otros emuladores de PC (Victory, Mandy, larp, Vodka…).",
                              "That .zip holds no save the launcher knows. Those exported with the launcher and those of other PC emulators work (Victory, Mandy, larp, Vodka…)."));
                if (!WholeSave(list.Select(kv => kv.Value)))
                    throw new IOException(L.T("Ese .zip no trae ninguna partida de la historia completa (puede estar cortado). Vuelve a exportarla.", "That .zip holds no whole story save (it may be cut short). Export it again."));
            }
            // (Twice the same place, in any case: known before anything is replaced.)
            if (list.Select(kv => kv.Value).Distinct(StringComparer.OrdinalIgnoreCase).Count() != list.Count)
                throw new IOException(L.T("Ese .zip trae el mismo archivo dos veces: está mal hecho. Vuelve a exportar la partida.", "That .zip holds the same file twice: it was badly made. Export the save again."));
            foreach (var kv in list)
            {
                total += kv.Key.Length;
                if (list.Count > MaxFiles || total > MaxBytes) throw new IOException(L.T("La partida es demasiado grande.", "The save is too big."));
            }
            if (list.Count == 0) throw new IOException(L.T("La partida está vacía.", "The save is empty."));
            return list;
        }

        /// Whether those files ("<title>/saves/...") hold at least one whole story save: its data, its header and its manifest.
        static bool WholeSave(IEnumerable<string> rels)
        {
            return rels.Where(v => Regex.IsMatch(v, "^[0-9A-F]{8}/saves/[0-9A-F]{16}/" + Story.Scid + "/SARC[0-9]{4}~[0-9A-F]{16}/v[0-9]+/", RegexOptions.IgnoreCase))
                       .GroupBy(v => Regex.Match(v, "^.*?/v[0-9]+(?=/)", RegexOptions.IgnoreCase).Value, StringComparer.OrdinalIgnoreCase)
                       .Any(g => new[] { "0", "1", "manifest" }.All(f => g.Contains(g.Key + "/" + f, StringComparer.OrdinalIgnoreCase)));
        }

        /// A zip opened to read, or a plain message when it is not one or is cut short.
        static ZipArchive Open(string zip)
        {
            var st = new FileStream(zip, FileMode.Open, FileAccess.Read, FileShare.Read);
            try { return new ZipArchive(st, ZipArchiveMode.Read); }
            catch (Exception)
            {
                st.Dispose();
                throw new IOException(L.T("Ese archivo está dañado o no es un .zip. Vuelve a descargarlo o a exportar la partida.", "That file is damaged or is not a .zip. Download it again or export the save again."));
            }
        }

        static string FromPs5
        {
            get
            {
                return L.T("Es una partida de PS5 sin convertir y el launcher no puede usarla así. Conviértela antes con GTA6 Save to Anything (elige Victory como destino) e importa aquí el .zip que crea.",
                           "It is a PS5 save that has not been converted, which the launcher cannot use. Convert it first with GTA6 Save to Anything (choose Victory as the destination) and import the .zip it makes here.");
            }
        }

        /// What a save zip holds (checked: only saves, sizes), its date when it says it.
        internal static string Check(string zip, out int files)
        {
            string date;
            using (var z = Open(zip)) files = Plan(z, out date).Count;
            return date;
        }

        internal static bool SafeEntry(string name)
        {
            if (!Regex.IsMatch(name, @"^[0-9A-Fa-f]{8}/saves/[A-Za-z0-9_~.\- /]+$")) return false;
            foreach (string seg in name.Split('/')) if (seg.Length == 0 || seg == "." || seg == ".." || seg.EndsWith(".") || seg.EndsWith(" ")) return false;
            return true;
        }

        /// The zip's saves replace the profile's (its own copied first, to restore whenever). The game settings (storage) stay.
        internal static void Import(Settings s, string zip)
        {
            Ready(s);
            using (var z = Open(zip))
            {
                string date;
                var plan = Plan(z, out date);
                if (!WholeSave(plan.Select(kv => kv.Value))) throw new IOException(L.T("Ese .zip no trae ninguna partida de la historia completa.", "That .zip holds no whole story save."));
                Keep(s, "antes-de-importar");
                foreach (string title in plan.Select(kv => kv.Value.Substring(0, 8)).Distinct(StringComparer.OrdinalIgnoreCase).ToList())
                {
                    string target = Path.Combine(s.DataDir, title, "saves");
                    Swap(s, target, tmp =>
                    {
                        string root = Path.GetFullPath(tmp) + "\\";
                        foreach (var kv in plan)
                        {
                            if (!kv.Value.StartsWith(title + "/saves/", StringComparison.OrdinalIgnoreCase)) continue;
                            string to = Path.GetFullPath(Path.Combine(tmp, kv.Value.Substring(title.Length + 7).Replace('/', '\\')));
                            if (!to.StartsWith(root, StringComparison.OrdinalIgnoreCase)) throw new IOException(kv.Value);
                            Directory.CreateDirectory(Path.GetDirectoryName(to));
                            kv.Key.ExtractToFile(to, false);
                        }
                        Settle(target, tmp);
                    });
                }
            }
        }

        /// The player of a saves folder whose story the game could open: the one the engines use when it has one,
        /// else the only other that does. Null: none, or several (`several` says which).
        internal static string StoryPlayer(string saves, out bool several)
        {
            several = false;
            if (!Directory.Exists(saves)) return null;
            var with = Directory.GetDirectories(saves).Where(u =>
            {
                string box = Path.Combine(u, Story.Scid);
                return Regex.IsMatch(Path.GetFileName(u), "^[0-9A-Fa-f]{16}$") && Directory.Exists(box) && Directory.GetDirectories(box, "SARC*~*").Any(Story.Whole);
            }).ToList();
            string ours = with.FirstOrDefault(u => Path.GetFileName(u) == Story.Player);
            several = ours == null && with.Count > 1;
            return ours ?? (with.Count == 1 ? with[0] : null);
        }

        /// Imported saves made ready, before they take the place of the profile's: they hold a story the game can open
        /// (else nothing is replaced), under the player the engines use, and what the profile has beside its story
        /// (Player, SettingsProfileSettings: the game's own settings) goes on with it when they bring no whole one.
        static void Settle(string current, string next)
        {
            bool several;
            string from = StoryPlayer(next, out several);
            if (from == null)
                throw new IOException(several
                    ? L.T("Ahí hay partidas de varios jugadores. Elige la carpeta del jugador que quieras usar.", "There are saves of several players there. Choose the folder of the player you want to use.")
                    : L.T("Esa partida está incompleta o dañada y el juego no podría abrirla: no se cambió nada. Vuelve a exportarla.", "That save is incomplete or damaged and the game could not open it: nothing was changed. Export it again."));
            string player = Path.Combine(next, Story.Player);
            foreach (string other in Directory.GetDirectories(next)) if (!other.Equals(from, StringComparison.OrdinalIgnoreCase)) DeletePlain(other);
            if (!from.Equals(player, StringComparison.OrdinalIgnoreCase)) Directory.Move(from, player);

            string mine = Path.Combine(current, Story.Player, Story.Scid), to = Path.Combine(player, Story.Scid);
            if (!Directory.Exists(mine)) return;
            LarpVersions.PlainTree(mine);
            foreach (string box in Directory.GetDirectories(mine))
            {
                string name = Path.GetFileName(box), there = Path.Combine(to, name);
                if (name.IndexOf('~') < 1 || name.StartsWith("SARC", StringComparison.OrdinalIgnoreCase) || Story.Current(box) == null) continue;
                if (Directory.Exists(there) && Story.Current(there) != null) continue;
                if (Directory.Exists(there)) DeletePlain(there);
                CopyPlain(box, there);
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
                // Without "saves": the player's folder itself (0009000000000001), or the one holding it.
                if (found.Count == 0 && IsPlayer(dir))
                {
                    string above = Path.GetFileName(Path.GetDirectoryName(Path.GetDirectoryName(dir) ?? "") ?? "");   // (<title>\saves\<player>)
                    found[parent.Equals("saves", StringComparison.OrdinalIgnoreCase) && isTitle(above) ? above.ToUpperInvariant() : SharedSettings.Title] = dir;
                }
                else if (found.Count == 0 && Directory.GetDirectories(dir).Any(IsPlayer)) found[SharedSettings.Title] = dir;
                if (found.Count == 0 && Directory.GetFileSystemEntries(dir, "sdimg_*").Length > 0) throw new IOException(FromPs5);
            }
            // (Only this game's: another title's saves in the same data folder are left alone.)
            if (found.Count > 0)
            {
                string only;
                if (!found.TryGetValue(SharedSettings.Title, out only)) throw new NoSavesException(L.T("Esa partida es de otro juego.", "That save is another game's."));
                found = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) { { SharedSettings.Title, only } };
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
                int from = BaseOf(saves).Length + 1;
                var rels = new List<string>();
                foreach (string f in SaveFiles(saves))
                {
                    string rel = kv.Key + "/saves/" + f.Substring(from).Replace('\\', '/');
                    rels.Add(rel);
                    if (!SafeEntry(rel)) throw new IOException(L.T("La carpeta trae un archivo que no es de partida: ", "The folder holds a file that is not a save's: ") + f);
                    total += new FileInfo(f).Length;
                    files++;
                    if (files > MaxFiles || total > MaxBytes) throw new IOException(L.T("La partida es demasiado grande.", "The save is too big."));
                }
                if (!WholeSave(rels))
                    throw new IOException(L.T("Esa carpeta no trae ninguna partida de la historia completa.", "That folder holds no whole story save."));
            }
            if (files == 0) throw new IOException(L.T("La partida está vacía.", "The save is empty."));
            return found;
        }

        /// <16 digits>\<scid>\<Name>~<hash>: a player's folder of saves.
        static bool IsPlayer(string dir)
        {
            return Regex.IsMatch(Path.GetFileName(dir) ?? "", "^[0-9A-Fa-f]{16}$") && !SharedSettings.Linked(dir)
                && Directory.GetDirectories(dir).Any(d => !SharedSettings.Linked(d) && Directory.GetDirectories(d, "SARC*~*").Length > 0);
        }

        /// Where the places of a folder's saves begin: a player's own folder counts from the one it is in.
        static string BaseOf(string saves)
        {
            string up = Path.GetDirectoryName(saves);
            return (IsPlayer(saves) && up != null ? up : saves).TrimEnd('\\');
        }

        /// The files of a saves folder (never through a link). A player's own folder: only that one, not any beside it.
        /// One with another name: only the players' folders in it. It stops as soon as there are too many
        /// (a big folder chosen by mistake is not gone through whole).
        static List<string> SaveFiles(string saves)
        {
            var dirs = new Stack<string>(IsPlayer(saves) || Path.GetFileName(saves).Equals("saves", StringComparison.OrdinalIgnoreCase) ? new[] { saves } : Directory.GetDirectories(saves).Where(IsPlayer).ToArray());
            LarpVersions.PlainPath(saves);
            var files = new List<string>();
            int seen = 0;
            while (dirs.Count > 0)
                foreach (FileSystemInfo e in new DirectoryInfo(dirs.Pop()).EnumerateFileSystemInfos())
                {
                    if (++seen > 2 * MaxFiles) throw new IOException(L.T("La partida es demasiado grande.", "The save is too big."));
                    if ((e.Attributes & FileAttributes.ReparsePoint) != 0) throw new IOException(L.T("Carpeta enlazada: ", "Linked folder: ") + e.FullName);
                    if ((e.Attributes & FileAttributes.Directory) != 0) dirs.Push(e.FullName);
                    else if (files.Count >= MaxFiles) throw new IOException(L.T("La partida es demasiado grande.", "The save is too big."));
                    else files.Add(e.FullName);
                }
            return files;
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
                // (Never past the player's folder it was in: the one beside it is someone else's.)
                if (Regex.IsMatch(Path.GetFileName(dir), "^[0-9A-Fa-f]{16}$")) throw;
                for (int up = 0; d != null && up < 8; up++, d = Path.GetDirectoryName(d))
                {
                    string n = Path.GetFileName(d);
                    if (!n.Equals("saves", StringComparison.OrdinalIgnoreCase) && !Regex.IsMatch(n, "^([0-9A-Fa-f]{8}|[0-9A-Fa-f]{16})$")) continue;
                    try { FolderSaves(s, d, out files); return d; }
                    catch (NoSavesException) { if (n.Length == 16) break; }   // (a folder that only looks like one: 20261209)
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
                string target = Path.Combine(s.DataDir, kv.Key, "saves");
                Swap(s, target, tmp =>
                {
                    foreach (string f in SaveFiles(from))
                    {
                        string to = Path.Combine(tmp, f.Substring(BaseOf(from).Length + 1));
                        Directory.CreateDirectory(Path.GetDirectoryName(to));
                        using (var src = new FileStream(f, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                        using (var dst = new FileStream(to, FileMode.CreateNew, FileAccess.Write))
                            src.CopyTo(dst);
                    }
                    Settle(target, tmp);
                });
            }
        }

        /// A swap cut short (the PC turned off between its two moves): the previous saves back in place
        /// before the game starts. (Called before each start.)
        internal static void Recover(Settings s) { Recover(s.DataDir); }

        internal static void Recover(string dataDir)
        {
            try
            {
                if (!Directory.Exists(dataDir) || SharedSettings.Linked(dataDir)) return;
                foreach (string title in Directory.GetDirectories(dataDir).Where(d => !SharedSettings.Linked(d)))
                    foreach (string part in new[] { "saves", "storage" })
                    {
                        string full = Path.Combine(title, part), old = full + ".replaced";
                        if (Directory.Exists(old) && !Directory.Exists(full) && !SharedSettings.Linked(old)) Directory.Move(old, full);
                    }
            }
            catch (Exception) { }
        }

        /// Whether Recover left saves out of their place.
        internal static bool Pending(string dataDir)
        {
            return Directory.Exists(dataDir) && Directory.GetDirectories(dataDir).Any(t => Directory.Exists(Path.Combine(t, "saves.replaced")) && !Directory.Exists(Path.Combine(t, "saves")));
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
            string url = e.Url != null && e.Url.StartsWith("https://github.com/larp-more-better/", StringComparison.Ordinal) ? e.Url : null;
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
                    try { SaveTools.Restore(s, b.Dir); ShowStory(); Message(L.T("Copia restaurada", "Backup restored"), L.T("Listo: la verás al abrir el juego.", "Done: you will see it when the game opens.")); }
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
                        d.FileName + "\n\n" + string.Format(L.T("{0} archivos. Tu amigo la abre con Ajustes → Carpetas y ayuda → Importar partida.", "{0} files. Your friend opens it with Settings → Folders and help → Import save."), n));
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
            ImportSave(d.FileName);
        }

        void ImportSave(string picked)
        {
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

        /// "Save imported": the profile it went into, and the story of the save now in it.
        void ImportedCard(PlayerProfile into)
        {
            Message(L.T("Partida importada", "Save imported"),
                    (into == null ? "" : string.Format(L.T("Está en el perfil «{0}». ", "It is in the profile \"{0}\". "), into.Name)) + L.T("La verás al abrir el juego.", "You will see it when the game opens."));
            Story st = Story.Of(s.DataDir);
            if (st != null) DialogExtra().Children.Add(StoryCard(st));
        }

        void ConfirmImport(string file, string date, int files, Action import)
        {
            // Which profile it goes into, said before and after (it is always the one in use).
            PlayerProfile into = CurrentProfile();
            string where = into == null ? "" : string.Format(L.T("Entra en el perfil: «{0}» (el que estás usando).", "It goes into the profile \"{0}\" (the one in use)."), into.Name)
                + (ProfileList().Count > 1 ? L.T(" Para ponerla en otro, cancela y cambia antes de perfil.", " To put it in another one, cancel and switch profile first.") : "") + "\n\n";
            Ask(L.T("¿Usar esta partida?", "Use this save?"),
                where + (Directory.Exists(file) ? L.T("Carpeta: ", "Folder: ") + file : Path.GetFileName(file)) + (date.Length > 0 ? " (" + date + ")" : "") + "\n\n"
                + L.T("Sus partidas sustituyen a las tuyas (el juego guarda todas las ranuras juntas: no se pueden mezclar sin estropearlas). Las tuyas se guardan antes en una copia (\"antes de importar una\") que no se borra sola: para volver, Restaurar una copia.\n\nSi trae sus propios ajustes del juego, se usan esos; si no, se quedan los tuyos.",
                      "Their saves replace yours (the game keeps every slot together: they cannot be mixed without breaking them). Yours are kept first in a backup (\"before importing one\") that is never deleted by itself: to go back, Restore a backup.\n\nIf it brings its own game settings, those are used; if not, yours stay."),
                L.T("Usar esta partida", "Use this save"), L.T("Cancelar", "Cancel"),
                () =>
                {
                    try
                    {
                        import();
                        AppLog.Write("partida importada / save imported: perfil / profile " + Profiles.Active + ", " + files + " archivos / files");
                        ShowStory();
                        ImportedCard(into);
                    }
                    catch (Exception e) { Message(L.T("No se pudo importar", "It could not be imported"), e.Message); }
                    BuildSettingsLater();
                }, null);
        }
    }
}
