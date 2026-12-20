using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace Pasttelito
{
    // Logical names omit .off. Legacy snapshots are concurrency guards, not proof of origin.
    internal sealed class ModFiles
    {
        internal const string Asi = @"plugins\Kerosene.asi";
        internal const string Menu = ".pasttelito-menu.sha256";
        internal const string VX = ".pasttelito-vicex.sha256";
        readonly string root, manifest;
        internal string FileName { get { return manifest; } }
        string original;
        readonly Dictionary<string, string> hashes = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        internal IEnumerable<string> Names { get { return hashes.Keys; } }

        internal static IOException Conflict(string path)
        {
            return new IOException(L.T("Archivo sin verificar o modificado. Se conserva. Revísalo antes de continuar:\n",
                                       "Unverified or modified file preserved. Check it before continuing:\n") + path);
        }

        internal static string Hash(string path)
        {
            LarpVersions.PlainPath(Path.GetDirectoryName(path));
            if ((File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0) throw Conflict(path);
            return Updater.Sha256Of(path);
        }

        internal ModFiles(string mods, string name)
        {
            root = mods;
            manifest = Path.Combine(root, name);
            LarpVersions.PlainPath(root);
            if (!File.Exists(manifest)) return;
            original = Hash(manifest);
            foreach (string line in File.ReadAllLines(manifest))
            {
                if (!Regex.IsMatch(line, @"\A[a-f0-9]{64} .+\z")) throw Conflict(manifest);
                string key = line.Substring(65);
                if (key.Contains(':') || key.Contains('/') || key.Split('\\').Any(p => p.Length == 0 || p.EndsWith(".") || p.EndsWith(" ")) ||
                    hashes.ContainsKey(key)) throw Conflict(manifest);
                hashes.Add(key, line.Substring(0, 64));
            }
            if (Hash(manifest) != original || hashes.Count == 0) throw Conflict(manifest);
        }

        /// A list that cannot be read (in use, or damaged): its mods are left as they are, on or off.
        internal static bool Unreadable(string mods, string name)
        {
            if (!File.Exists(Path.Combine(mods, name))) return false;
            try { new ModFiles(mods, name); return false; }
            catch (IOException) { return true; }
            catch (UnauthorizedAccessException) { return true; }
        }

        internal string Expected(string key)
        {
            string value;
            return hashes.TryGetValue(key, out value) ? value : null;
        }

        internal void Snapshot(string key, string path)
        {
            if (File.Exists(path)) hashes[key] = Hash(path);
        }

        // Intentional 1.0.14 compatibility: accept a single unrecorded legacy
        // binary even if manually replaced. An old stamp does not prove ownership.
        // Put snapshots it for rollback. Duplicate copies require separate checks.
        internal bool Accept(string key, string path)
        {
            if (!File.Exists(path)) return true;
            string actual = Hash(path);
            return Expected(key) == null || Expected(key) == actual || LegacyMods.Known(key, actual);
        }

        internal static ModFiles Legacy(string mods, string name, ChangeSet changes, bool syncing = false)
        {
            ModFiles files;
            try { files = new ModFiles(mods, name); }
            catch (IOException e) { if (!syncing) throw; AppLog.Write(e.Message); return null; }
            catch (UnauthorizedAccessException e) { if (!syncing) throw; AppLog.Write(e.Message); return null; }
            bool changed = false;
            foreach (string key in LegacyMods.Keys(name))
            {
                if (LegacyMods.UnknownPair(mods, key, files)) continue;
                string path = Path.Combine(mods, key);
                if (!File.Exists(path)) path += ".off";
                if (!File.Exists(path)) continue;
                string hash = Hash(path);
                if (files.Expected(key) == hash || !LegacyMods.Known(key, hash)) continue;
                files.hashes[key] = hash;
                changed = true;
            }
            if (changed)
            {
                // Snapshot launcher metadata alongside verified binaries. Never
                // infer binary provenance from the text of a version stamp.
                var markers = name == VX ? new[] { @"vicex\.pasttelito-vicex" } :
                    new[] { MenuUpdate.Marker, Kerosene.OfficialStamp, "locations.sha256",
                            ".kerosene-pending", ".kerosene-failed", @"plugins\.kerosene-anterior\tag.txt",
                            @"plugins\.kerosene-anterior\version.txt", @"plugins\.kerosene-anterior\locations.sha256" };
                foreach (string marker in markers)
                    if (files.Expected(marker) == null) files.Snapshot(marker, Path.Combine(mods, marker));
                string hook = files.Expected("ViceHook.dll");
                if (hook != null && LegacyMods.Known("ViceHook.dll", hook) &&
                    !File.Exists(Path.Combine(mods, "vicehook.sha256")))
                    files.Text(changes, "vicehook.sha256", hook);
                files.Save(changes);
            }
            return files;
        }

        internal void KeepOnly(HashSet<string> current)
        {
            // Retire obsolete entries without touching the corresponding files.
            foreach (string key in hashes.Keys.Where(k => !current.Contains(k)).ToArray()) hashes.Remove(key);
        }

        internal bool Matches(string key, string path)
        {
            return Expected(key) != null && File.Exists(path) && Hash(path) == Expected(key);
        }

        internal void Put(ChangeSet changes, string key, string source, string path = null, bool optional = false)
        {
            path = path ?? Path.Combine(root, key);
            if (optional && File.Exists(path) && !Matches(key, path))
            {
                AppLog.Write(L.T("Se conserva el archivo personalizado: ", "Keeping customized file: ") + path);
                return;
            }
            if (LegacyMods.IsLegacy(manifest) && Expected(key) == null && File.Exists(path))
                Snapshot(key, path);
            hashes[key] = changes.Put(source, path, Expected(key));
        }

        internal void Text(ChangeSet changes, string key, string text)
        {
            Put(changes, key, changes.Text(text));
        }

        internal void Remove(ChangeSet changes, string key)
        {
            string path = Path.Combine(root, key);
            if (Expected(key) == null && LegacyMods.IsLegacy(manifest)) Snapshot(key, path);
            if (File.Exists(path)) changes.Stash(path, Expected(key));
            hashes.Remove(key);
        }

        internal void Save(ChangeSet changes)
        {
            if (hashes.Count == 0)
            {
                if (original != null) changes.Stash(manifest, original);
                original = null;
                return;
            }
            original = changes.Put(changes.Text(string.Join("\r\n", hashes.Select(pair => pair.Value + " " + pair.Key))), manifest, original);
        }
    }

    // No overwrite moves. Keep the displaced bytes on the same volume and verify
    // them again after the move. An interrupted transaction blocks further writes.
    internal sealed class ChangeSet
    {
        const string Prefix = ".pasttelito-pending-";
        readonly string journal, history;
        readonly Stack<Action> undo = new Stack<Action>();
        int count;

        ChangeSet(string dir)
        {
            string id = Guid.NewGuid().ToString("N");
            journal = Path.Combine(dir, Prefix + id);
            history = Path.Combine(dir, ".pasttelito-history-" + id);
        }

        internal static void Check(string dir)
        {
            LarpVersions.PlainPath(dir);
            if (!Directory.Exists(dir)) return;
            foreach (string pending in Directory.GetFileSystemEntries(dir, Prefix + "*"))
                throw new IOException(L.T("Operación interrumpida. Revisa el respaldo antes de continuar:\n",
                                          "Interrupted operation. Review the backup before continuing:\n") + pending);
        }

        internal static void Run(string dir, Action<ChangeSet> work, Action save = null, bool preferences = false)
        {
            MenuUpdate.Recover(dir);
            var changes = new ChangeSet(dir);
            try
            {
                work(changes);
                if (save != null)
                {
                    if (preferences) changes.SavePreferences(save);
                    else save();
                }
                changes.Finish();
            }
            catch (Exception error)
            {
                bool failed = false;
                while (changes.undo.Count != 0)
                    try { changes.undo.Pop()(); } catch (Exception) { failed = true; }
                if (failed) throw new IOException(error.Message + L.T("\nReversión incompleta. Revisa ", "\nIncomplete rollback. Check ") + changes.journal);
                try { changes.Finish(); }
                catch (Exception e) { throw new IOException(error.Message + "\n" + e.Message + "\n" + changes.journal); }
                throw;
            }
        }

        void SavePreferences(Action save)
        {
            string path = Settings.FilePath;
            LarpVersions.PlainPath(Settings.Home);
            string before = File.Exists(path) ? ModFiles.Hash(path) : null;
            string backup = path + "." + Guid.NewGuid().ToString("N") + ".bak";
            if (before != null)
            {
                File.Copy(path, backup);
                if (ModFiles.Hash(backup) != before) throw ModFiles.Conflict(path);
            }
            string after = null;
            undo.Push(delegate
            {
                string current = File.Exists(path) ? ModFiles.Hash(path) : null;
                if (current == before) return;
                if (current != after) throw ModFiles.Conflict(path);
                if (before == null) File.Delete(path);
                else if (current == null) File.Move(backup, path);
                else File.Replace(backup, path, null);
            });
            preferenceBackup = backup;
            try { save(); }
            finally { after = File.Exists(path) ? ModFiles.Hash(path) : null; }
        }

        string preferenceBackup;

        void Finish()
        {
            // The atomic rename is the completion marker. Never purge backups here.
            if (Directory.Exists(journal)) Directory.Move(journal, history);
            if (preferenceBackup != null)
                try { File.Delete(preferenceBackup); } catch (IOException) { } catch (UnauthorizedAccessException) { }
        }

        string Slot()
        {
            Directory.CreateDirectory(journal);
            return Path.Combine(journal, (++count).ToString());
        }

        internal string Text(string value)
        {
            string file = Slot();
            using (var writer = new StreamWriter(new FileStream(file, FileMode.CreateNew, FileAccess.Write))) writer.Write(value);
            return file;
        }

        internal void Move(string from, string to, string expected)
        {
            if (expected == null || ModFiles.Hash(from) != expected) throw ModFiles.Conflict(from);
            LarpVersions.PlainPath(Path.GetDirectoryName(to));
            Directory.CreateDirectory(Path.GetDirectoryName(to));
            Directory.CreateDirectory(journal);
            File.AppendAllText(Path.Combine(journal, "moves.txt"), from + "\t" + to + "\t" + expected + "\r\n");
            File.Move(from, to);
            undo.Push(delegate
            {
                LarpVersions.PlainPath(Path.GetDirectoryName(from));
                if (ModFiles.Hash(to) != expected) throw ModFiles.Conflict(to);
                File.Move(to, from);
            });
            if (ModFiles.Hash(to) != expected) throw ModFiles.Conflict(to);
        }

        internal void Stash(string path, string expected)
        {
            Move(path, Slot(), expected);
        }

        internal string Put(string source, string path, string expected)
        {
            string hash = ModFiles.Hash(source);
            if (hash == expected && File.Exists(path) && ModFiles.Hash(path) == hash) return hash;
            string temp = Slot();
            File.Copy(source, temp);
            if (ModFiles.Hash(temp) != hash) throw ModFiles.Conflict(source);
            if (File.Exists(path)) Stash(path, expected);
            Move(temp, path, hash);
            return hash;
        }
    }
}
