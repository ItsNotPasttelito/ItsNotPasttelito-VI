using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;

namespace Pasttelito
{
    internal static class LegacyMods
    {
        const string Core = @"vicex\vicex_core.dll", Loader = @"vicex\vicex.dll.pasttelito";
        internal static readonly HashSet<string> Published = ReadCatalog();

        static HashSet<string> ReadCatalog()
        {
            var result = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            using (var stream = typeof(LegacyMods).Assembly.GetManifestResourceStream("Pasttelito.legacy"))
            {
                if (stream == null) return result;
                using (var reader = new StreamReader(stream))
                {
                    string line;
                    while ((line = reader.ReadLine()) != null)
                        if (Regex.IsMatch(line, @"^[0-9a-f]{64} .+$")) result.Add(line);
                }
            }
            return result;
        }

        internal static bool IsLegacy(string manifest)
        {
            string name = Path.GetFileName(manifest);
            return name == ModFiles.Menu || name == ModFiles.VX;
        }

        internal static IEnumerable<string> Keys(string manifest)
        {
            if (manifest == ModFiles.VX) return new[] { Core, Loader, "vicex.dll" };
            return new[] { "ViceHook.dll", ModFiles.Asi, @"plugins\.kerosene-anterior\Kerosene.asi" };
        }

        internal static bool Known(string key, string hash)
        {
            if (key == Loader) key = "vicex.dll";
            if (key == @"plugins\.kerosene-anterior\Kerosene.asi") key = ModFiles.Asi;
            return Published.Contains(hash + " " + key);
        }

        internal static bool Pair(string mods, string key)
        {
            string path = Path.Combine(mods, key);
            return File.Exists(path) && File.Exists(path + ".off");
        }

        internal static bool UnknownPair(string mods, string key, ModFiles files = null)
        {
            if (!Pair(mods, key)) return false;
            try
            {
                if (files == null) files = new ModFiles(mods, key == "vicex.dll" ? ModFiles.VX : ModFiles.Menu);
                string path = Path.Combine(mods, key);
                foreach (string copy in new[] { path, path + ".off" })
                {
                    string hash = ModFiles.Hash(copy);
                    if (files.Expected(key) != hash && !Known(key, hash)) return true;
                }
                return false;
            }
            catch (IOException) { return true; }
            catch (UnauthorizedAccessException) { return true; }
        }

        internal static bool Reconcile(ChangeSet changes, string mods, string key, ModFiles files)
        {
            string active = Path.Combine(mods, key), off = active + ".off";
            if (!Pair(mods, key)) return true;
            if (UnknownPair(mods, key, files))
            {
                AppLog.Write(L.T("Se conservan ambas copias sin cambios: ", "Keeping both copies unchanged: ") + active + " / " + off);
                return false;
            }
            string hash = ModFiles.Hash(off);
            if (files.Expected(key) != hash && !Known(key, hash)) return false;
            changes.Stash(off, hash);
            return true;
        }
    }
}
