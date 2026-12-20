// ItsNotPasttelito VI - "Add mod...": the player's own mods (.zip, .asi, .dll, .lua), put where the engine or ViceHook loads
// them, each with its receipt (SHA-256) beside, so that it can be updated, turned off and taken out without touching anything else.
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

namespace Pasttelito
{
    internal static class UserMods
    {
        internal const string Prefix = ".pasttelito-user-", Suffix = ".sha256", Hook = "ViceHook.dll";
        const int MaxFiles = 20000, MaxFile = 1000 * 1024 * 1024, MaxTotal = 2000 * 1024 * 1024;
        static readonly StringComparer CI = StringComparer.OrdinalIgnoreCase;
        internal static string Warning { get { return L.T("Los mods son programas de terceros. Instala solo los de confianza.",
                                                           "Mods are third-party programs. Only install mods you trust."); } }

        static bool Match(string s, string pattern)
        {
            return Regex.IsMatch(s, pattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        }

        static void Safe(string key)
        {
            if (key.Length > 220 || key.Split('\\').Any(p => p.Length == 0 || p.EndsWith(".") || p.EndsWith(" ") ||
                p.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 || p.Contains("~") ||
                Match(p, @"^(con|prn|aux|nul|conin\$|conout\$|com[0-9¹²³]|lpt[0-9¹²³]) *(?:\.|$)")))
                throw new InvalidDataException(L.T("Ruta no permitida: ", "Unsafe path: ") + key);
        }

        static bool Blocked(string key)
        {
            if (key.Split('\\').Any(p => Match(p, @"^(\.|vicehook|vicex|homestead|kerosene|modmenu-|locations\.sha256|(dlss|fsr|d3d12|mfg|streamline|xess|shader-replace)$)"))) return true;
            string file = Path.GetFileName(key);
            return Match(file, @"\.(exe|bat|cmd|ps1|psm1|vbs|vbe|jse|wsf|hta|msi|com|scr|pif|lnk|url|reg|cpl|sys|off|disabled|sha256|rpf)$") ||
                (Match(file, @"\.dll$") && (Match(file, @"^(sl\.|nvngx|_nvngx|libxess|amd_|ffx_|sdl|vise_|d3d|dxgi|xinput|dinput|version\.|winmm|msvcp|vcruntime|ucrt|api-ms-|kernel32|ntdll|user32|larp|vodka)") ||
                    File.Exists(Path.Combine(Environment.SystemDirectory, file))));
        }

        static bool Entry(string key)
        {
            // ViceHook loads the .asi beside it and those in plugins\, and a Lua mod is a folder with its main.lua (docs/INSTALL.md).
            return Match(key, @"^(?:[^\\]+\.(?:dll|asi)|plugins\\[^\\]+\.asi|scripts\\[^\\]+\\main\.lua)$");
        }

        static IEnumerable<string> Scan(string mods)
        {
            foreach (string sub in new[] { "", "plugins", "scripts" })
            {
                string dir = Path.Combine(mods, sub);
                LarpVersions.PlainPath(dir);
                if (!Directory.Exists(dir)) continue;
                foreach (string path in Directory.GetFiles(dir))
                {
                    string key = Path.Combine(sub, Path.GetFileName(path));
                    if (Match(key, @"\.off$")) key = key.Substring(0, key.Length - 4);
                    if (Entry(key) && !Blocked(key) && !SharedSettings.Linked(path)) yield return key;
                }
                if (sub == "scripts")
                    foreach (string one in Directory.GetDirectories(dir))
                        if (!SharedSettings.Linked(one) && (File.Exists(Path.Combine(one, "main.lua")) || File.Exists(Path.Combine(one, "main.lua.off"))))
                            yield return Path.Combine(sub, Path.GetFileName(one), "main.lua");
            }
        }

        /// Whether one added here is on (they need the engine to load mods). Those only found in the folder do not turn mods on by
        /// themselves: as always, they go with Kerosene, ViceX or Homestead.
        internal static bool Active(string mods, bool hookOnly = false)
        {
            try { return List(mods).Any(i => i.Owned != null && i.On && (!hookOnly || i.Files.Any(k => Entry(k) && !Match(k, @"\.dll$")))); }
            catch (Exception e) { AppLog.Write("Mods: " + e.Message); return false; }
        }

        /// Its name: the file's, or a Lua mod's folder.
        static string NameOf(string key) { return IsLua(key) ? Path.GetFileName(Path.GetDirectoryName(key)) : Path.GetFileName(key); }
        static bool IsLua(string key) { return Match(key, @"\.lua$"); }

        /// What runs Lua mods with Kerosene or with no menu (ViceHook's ViceLua.asi), or ViceMenu, which runs them itself.
        static bool LuaHost(string key) { return Match(key, @"(^|\\)Vice(Lua|Menu)\.asi$"); }
        static bool HasLua(string mods)
        {
            return new[] { "", "plugins" }.Any(d => File.Exists(Path.Combine(mods, d, "ViceLua.asi")) || File.Exists(Path.Combine(mods, d, "ViceMenu.asi")));
        }

        internal static bool NeedsLua(string mods, Item item) { return IsLua(item.Key) && !HasLua(mods); }

        internal sealed class Item
        {
            internal string Key;
            internal string Name { get { return NameOf(Key); } }
            internal ModFiles Owned;
            internal string[] Files;
            internal bool On;
        }

        internal static List<Item> List(string mods)
        {
            var result = new List<Item>();
            var seen = new HashSet<string>(CI);
            LarpVersions.PlainPath(mods);
            if (!Directory.Exists(mods)) return result;
            foreach (string path in Directory.GetFiles(mods, Prefix + "*" + Suffix))
            {
                string name = Path.GetFileName(path);
                if (!name.EndsWith(Suffix, StringComparison.OrdinalIgnoreCase)) throw ModFiles.Conflict(path);
                string primary = name.Substring(Prefix.Length, name.Length - Prefix.Length - Suffix.Length);
                var files = new ModFiles(mods, name);
                foreach (string key in files.Names)
                {
                    Safe(key);
                    if (Blocked(key) || !seen.Add(key)) throw ModFiles.Conflict(path);
                }
                string main = files.Names.FirstOrDefault(k => Entry(k) && CI.Equals(primary, NameOf(k)));
                if (main == null) throw ModFiles.Conflict(path);
                result.Add(new Item { Key = main, Files = files.Names.ToArray(), Owned = files,
                    On = files.Names.Any(k => Entry(k) && (k == main || !LuaHost(k)) && File.Exists(Path.Combine(mods, k))) });
            }
            foreach (string key in Scan(mods))
                if (seen.Add(key)) result.Add(new Item { Key = key, Files = new[] { key }, On = File.Exists(Path.Combine(mods, key)) });
            return result.OrderBy(i => i.Name, CI).ToList();
        }

        // ---- Each profile has its own switches; the files are there once for all. "ModsOn" / "ModsOff" of a profile: keys, "|" between them,
        // each with its engine: what is turned off in Vodka stays on in larp.
        // One installed here is on only in the profiles that turned it on; one the player put in the folder stays as it is until it is switched.

        static HashSet<string> Marks(int profile, string list)
        {
            Settings s = LarpVersions.Config;
            return new HashSet<string>((profile == Profiles.Active ? s.Get(list, "") : Profiles.ValueOf(s, profile, list, "")).Split(new[] { '|' }, StringSplitOptions.RemoveEmptyEntries), CI);
        }

        static void Mark(int profile, string key, bool? on)
        {
            Settings s = LarpVersions.Config;
            foreach (string list in new[] { "ModsOn", "ModsOff" })
            {
                var all = Marks(profile, list);
                if (!(on.HasValue && on.Value == (list == "ModsOn") ? all.Add(key) : all.Remove(key))) continue;
                string name = profile == 0 ? list : "P" + profile.ToString(System.Globalization.CultureInfo.InvariantCulture) + "." + list;
                if (all.Count > 0) s.RawSet(name, string.Join("|", all)); else s.RawRemove(name);
            }
        }

        static string Tag(Item item) { return Engines.Active.Key + ":" + item.Key; }
        static int[] Everyone { get { return Profiles.Active == 0 ? new[] { 0 } : Profiles.All().Select(x => x.Id).ToArray(); } }

        static void Remember(Item item, bool? on, bool added = false)
        {
            string key = Tag(item);
            // (One from before each profile had its own: the others keep it as it was.)
            bool old = item.Owned == null || !added && !Everyone.Any(p => Marks(p, "ModsOn").Contains(key) || Marks(p, "ModsOff").Contains(key));
            foreach (int p in Everyone)
            {
                if (p == Profiles.Active || !on.HasValue) Mark(p, key, on);
                else if (old && !Marks(p, "ModsOn").Contains(key) && !Marks(p, "ModsOff").Contains(key)) Mark(p, key, item.On);
            }
            LarpVersions.Config.Save();
        }

        /// A profile goes: the mods only it had on stay off for the others.
        internal static void Leaving(int profile)
        {
            foreach (string key in Marks(profile, "ModsOn").Concat(Marks(profile, "ModsOff")).ToArray())
                foreach (int p in Everyone)
                    if (p != profile && !Marks(p, "ModsOn").Contains(key) && !Marks(p, "ModsOff").Contains(key)) Mark(p, key, false);
        }

        /// A folder copied from another engine's: without the mods added there (each engine has its own).
        internal static void Strip(string mods)
        {
            foreach (Item item in List(mods).Where(i => i.Owned != null))
                foreach (string file in item.Files.Select(k => Entry(k) ? ViceX.Current(mods, k) : Path.Combine(mods, k)).Concat(new[] { item.Owned.FileName }))
                    if (File.Exists(file)) File.Delete(file);
        }

        /// Part of ViceX.Sync: the mods of the profile in use on, the others off.
        internal static void Apply(ChangeSet changes, string mods)
        {
            List<Item> items;
            try { items = List(mods); }
            catch (Exception e) { AppLog.Write("Mods: " + e.Message); return; }
            var on = Marks(Profiles.Active, "ModsOn");
            var off = Marks(Profiles.Active, "ModsOff");
            // (One installed before each profile had its own stays as it is until it is switched.)
            var known = new HashSet<string>(Everyone.SelectMany(p => Marks(p, "ModsOn").Concat(Marks(p, "ModsOff"))), CI);
            foreach (Item item in items)
            {
                string tag = Tag(item);
                bool want = on.Contains(tag) || (item.Owned == null || !known.Contains(tag)) && item.On && !off.Contains(tag);
                if (want == item.On) continue;
                // (One that cannot be switched, missing or twice there, never keeps the game from starting.)
                try
                {
                    foreach (string key in item.Files.Where(Entry))
                    {
                        string path = ViceX.Current(mods, key), to = Path.Combine(mods, key) + (want ? "" : ".off");
                        if (want) Validate(key, path);
                        if (path != to && File.Exists(to)) throw ModFiles.Conflict(to);
                    }
                }
                catch (Exception e) { AppLog.Write("Mods: " + e.Message); continue; }
                Switch(changes, mods, item, want);
            }
            try { SharedLua(changes, mods); }
            catch (Exception e) { AppLog.Write("Mods: " + e.Message); }
        }

        /// What runs Lua mods may have come with one of them and serve them all: on while any of them is.
        static void SharedLua(ChangeSet changes, string mods)
        {
            List<Item> items = List(mods);
            bool needed = items.Any(i => i.On && IsLua(i.Key));
            foreach (Item item in items.Where(i => i.Owned != null && !LuaHost(i.Key)))
                foreach (string key in item.Files.Where(k => Entry(k) && LuaHost(k)))
                {
                    string path = ViceX.Current(mods, key), to = Path.Combine(mods, key) + (item.On || needed ? "" : ".off");
                    if (path != to && File.Exists(path) && !File.Exists(to)) changes.Move(path, to, ModFiles.Hash(path));
                }
        }

        static void Switch(ChangeSet changes, string mods, Item item, bool on)
        {
            var entries = item.Files.Where(Entry).ToArray();
            if (on) foreach (string key in entries) Validate(key, ViceX.Current(mods, key));
            foreach (string key in entries)
            {
                string path = ViceX.Current(mods, key), to = Path.Combine(mods, key) + (on ? "" : ".off");
                if (path != to && File.Exists(path)) changes.Move(path, to, ModFiles.Hash(path));
            }
        }

        static void Guard(string mods)
        {
            if (Game.AnyGameRunning() || !ViceX.Writable || !Game.SamePath(mods, Game.ModsDir))
                throw new IOException(L.T("Cierra el juego y elige un motor instalado por el launcher.", "Close the game and select a launcher-installed engine."));
            string game = LarpVersions.Config.GameDir;
            if (game.Length != 0 && (Game.IsInside(mods, game) || Game.IsInside(game, mods)))
                throw ModFiles.Conflict(game);
            LarpVersions.PlainPath(mods);
        }

        /// Whether this ViceHook loads the .asi beside it (build-modmenu.ps1). Ours did not until 1.0.17: only those in plugins\.
        static bool Beside(string hook)
        {
            return Encoding.ASCII.GetString(File.ReadAllBytes(hook)).Contains("nor in its plugins folder");
        }

        /// An older ViceHook of ours gives way to this launcher's when there is an .asi beside it, which it would not load.
        internal static void RenewHook(ChangeSet changes, string mods)
        {
            if (LegacyMods.Pair(mods, Hook)) return;
            string current = ViceX.Current(mods, Hook), source = ViceX.Current(LarpVersions.FreshMods, Hook);
            if (!File.Exists(current) || !File.Exists(source) || SharedSettings.Linked(current) || Beside(current) || !Beside(source) || !ViceX.OwnHook(mods)) return;
            if (!List(mods).Any(i => i.Files.Any(k => Match(k, @"^[^\\]+\.asi$")))) return;
            var menu = ModFiles.Legacy(mods, ModFiles.Menu, changes);
            menu.Put(changes, Hook, source, current);
            menu.Text(changes, "vicehook.sha256", menu.Expected(Hook));
            menu.Save(changes);
            AppLog.Write("Mods: ViceHook renewed, it did not load the mods beside it: " + mods);
        }

        // Use the launcher's copy only. Keep its receipt compatible with menu updates.
        internal static void EnsureHook(ChangeSet changes, string mods)
        {
            string current = ViceX.Current(mods, Hook);
            string dest = Path.Combine(mods, Hook);
            if (File.Exists(current))
            {
                if (SharedSettings.Linked(current)) throw ModFiles.Conflict(current);
                if (current == dest) return;
                if (!ViceX.OwnHook(mods)) throw ModFiles.Conflict(current);
                changes.Move(current, dest, ModFiles.Hash(current));
                return;
            }
            string source = ViceX.Current(LarpVersions.FreshMods, Hook);
            if (!File.Exists(source)) throw new IOException(L.T("Falta ViceHook del launcher.", "Launcher ViceHook is missing."));
            Validate(Hook, source);
            var menu = new ModFiles(mods, ModFiles.Menu);
            string marker = Path.Combine(mods, "vicehook.sha256");
            if (File.Exists(marker) && !menu.Matches("vicehook.sha256", marker) &&
                (SharedSettings.Linked(marker) || File.ReadAllText(marker).Trim() != ModFiles.Hash(source))) throw ModFiles.Conflict(marker);
            menu.Put(changes, Hook, source);
            menu.Text(changes, "vicehook.sha256", menu.Expected(Hook));
            menu.Save(changes);
        }

        static void Edit(Action<ChangeSet, string, List<Item>> action)
        {
            string mods = Game.ModsDir;
            Guard(mods);
            ChangeSet.Run(Game.LarpDir, changes =>
            {
                action(changes, mods, List(mods));
                SharedLua(changes, mods);
                if (Active(mods, true)) EnsureHook(changes, mods);
                RenewHook(changes, mods);
                Guard(mods);
            });
        }

        internal static void Change(string name, bool? on)
        {
            Item changed = null;
            Edit((changes, mods, items) =>
            {
                var matches = items.Where(i => CI.Equals(i.Key, name)).ToArray();
                if (matches.Length == 0) matches = items.Where(i => CI.Equals(i.Name, name)).ToArray();
                if (matches.Length == 0) matches = items.Where(i => CI.Equals(Path.GetFileNameWithoutExtension(i.Name), name)).ToArray();
                if (matches.Length != 1) throw new IOException(L.T("Mod desconocido o ambiguo: ", "Unknown or ambiguous mod: ") + name);
                Item item = changed = matches[0];
                if (!on.HasValue && item.Owned == null) throw ModFiles.Conflict(item.Name);
                if (on.HasValue) { Switch(changes, mods, item, on.Value); return; }
                bool lua = items.Any(i => i != item && i.Owned != null && IsLua(i.Key));
                foreach (string key in item.Files)
                {
                    if (lua && LuaHost(key)) continue;   // (the other Lua mods run with it)
                    string path = Entry(key) ? ViceX.Current(mods, key) : Path.Combine(mods, key);
                    if (item.Owned.Matches(key, path)) changes.Stash(path, item.Owned.Expected(key));
                }
                item.Owned.KeepOnly(new HashSet<string>());
                item.Owned.Save(changes);
            });
            Remember(changed, on);
        }

        static void Validate(string key, string path)
        {
            if (SharedSettings.Linked(path)) throw ModFiles.Conflict(path);
            if (!Match(key, @"\.(dll|asi)$")) return;
            using (var reader = new BinaryReader(File.OpenRead(path)))
            {
                var stream = reader.BaseStream;
                if (stream.Length >= 0x100 && stream.Length <= MaxFile && reader.ReadUInt16() == 0x5a4d)
                {
                    stream.Position = 0x3c;
                    int pe = reader.ReadInt32();
                    if (pe >= 64 && pe <= stream.Length - 264)
                    {
                        stream.Position = pe;
                        bool amd64 = reader.ReadUInt32() == 0x4550 && reader.ReadUInt16() == 0x8664;
                        int sections = reader.ReadUInt16();
                        stream.Position = pe + 20;
                        int size = reader.ReadUInt16(), flags = reader.ReadUInt16();
                        if (amd64 && reader.ReadUInt16() == 0x20b && sections > 0 && sections <= 96 && size >= 112 && (flags & 0x2002) == 0x2002 &&
                            pe + 24 + size + 40 * sections <= stream.Length)
                        {
                            for (int i = 0; i < sections; i++)
                            {
                                stream.Position = pe + 24 + size + 40 * i + 16;
                                if ((long)reader.ReadUInt32() + reader.ReadUInt32() > stream.Length) throw ModFiles.Conflict(key);
                            }
                            return;
                        }
                    }
                }
            }
            throw new InvalidDataException(L.T("Se requiere una DLL PE x64 válida: ", "A valid x64 PE DLL is required: ") + key);
        }

        static InvalidDataException BadZip()
        {
            return new InvalidDataException(L.T("ZIP dañado, cifrado, con enlaces o demasiado grande.", "Damaged, encrypted, linked or oversized ZIP."));
        }

        // Framework ZipArchive does not expose encryption flags. Bound the central
        // directory before materializing entries and check both header copies.
        static List<uint> Headers(Stream stream)
        {
            var r = new BinaryReader(stream);
            int length = (int)Math.Min(stream.Length, 65557);
            stream.Position = stream.Length - length;
            byte[] tail = r.ReadBytes(length);
            int end = length - 22;
            while (end >= 0 && BitConverter.ToUInt32(tail, end) != 0x06054b50) end--;
            if (end < 0 || end + 22 + BitConverter.ToUInt16(tail, end + 20) != length ||
                BitConverter.ToUInt32(tail, end + 4) != 0) throw BadZip();
            int count = BitConverter.ToUInt16(tail, end + 10);
            long start = BitConverter.ToUInt32(tail, end + 16);
            long limit = stream.Length - length + end;
            if (count > MaxFiles || count != BitConverter.ToUInt16(tail, end + 8) ||
                start + BitConverter.ToUInt32(tail, end + 12) != limit) throw BadZip();
            var checksums = new List<uint>();
            for (int i = 0; i < count; i++)
            {
                stream.Position = start;
                if (r.ReadUInt32() != 0x02014b50) throw BadZip();
                stream.Position += 4;
                int flags = r.ReadUInt16(), method = r.ReadUInt16();
                stream.Position += 4;
                checksums.Add(r.ReadUInt32());
                stream.Position += 8;
                int name = r.ReadUInt16(), extra = r.ReadUInt16(), comment = r.ReadUInt16();
                stream.Position += 4;
                uint attr = r.ReadUInt32(), local = r.ReadUInt32(), type = attr >> 28;
                if ((flags & 0x2041) != 0 || (method != 0 && method != 8) || name > 1024 ||
                    (attr & 0x400) != 0 || (type != 0 && type != 4 && type != 8)) throw BadZip();
                byte[] bytes = r.ReadBytes(name);
                start = stream.Position + extra + comment;
                stream.Position = local;
                if (r.ReadUInt32() != 0x04034b50) throw BadZip();
                stream.Position += 2;
                if (r.ReadUInt16() != flags || r.ReadUInt16() != method) throw BadZip();
                stream.Position += 16;
                if (r.ReadUInt16() != name) throw BadZip();
                stream.Position += 2;
                if (!bytes.SequenceEqual(r.ReadBytes(name))) throw BadZip();
            }
            if (start != limit) throw BadZip();
            stream.Position = 0;
            return checksums;
        }

        static uint[] CrcTable()
        {
            var table = new uint[256];
            for (uint i = 0; i < 256; i++)
            {
                uint v = i;
                for (int bit = 0; bit < 8; bit++) v = (v >> 1) ^ ((v & 1) == 0 ? 0u : 0xedb88320u);
                table[i] = v;
            }
            return table;
        }
        static readonly uint[] Crc = CrcTable();

        sealed class Package
        {
            internal readonly Dictionary<string, string> Paths = new Dictionary<string, string>(CI);
            internal readonly List<string> Left = new List<string>();   // what came in it and is not installed
            readonly string stage;
            readonly CancellationToken stop;
            long total;
            internal Package(string dir, CancellationToken token) { stage = dir; stop = token; }

            void Copy(string key, Stream input, long size, uint? expected)
            {
                Safe(key);
                if (Blocked(key)) { Left.Add(key); return; }   // (its final place: a Lua mod's folder takes the .zip's name)
                if (Paths.ContainsKey(key)) throw ModFiles.Conflict(key);
                if (size > MaxFile || (total += size) > MaxTotal || Paths.Count >= MaxFiles) throw BadZip();
                string path = Path.Combine(stage, Paths.Count.ToString());
                using (var output = new FileStream(path, FileMode.CreateNew, FileAccess.Write))
                {
                    byte[] block = new byte[65536];
                    int n;
                    uint crc = uint.MaxValue;
                    while ((n = input.Read(block, 0, block.Length)) > 0)
                    {
                        stop.ThrowIfCancellationRequested();
                        if ((size -= n) < 0) throw BadZip();
                        if (expected.HasValue)
                            for (int i = 0; i < n; i++) crc = Crc[(crc ^ block[i]) & 255] ^ (crc >> 8);
                        output.Write(block, 0, n);
                    }
                    if (size != 0 || (expected.HasValue && ~crc != expected.Value)) throw BadZip();
                }
                Validate(key, path);
                if (Entry(key) && !IsLua(key) && ForVise(path))
                    throw new InvalidDataException(L.T("Es un mod de VISE, otro cargador que este launcher no incluye. Busca la versión para ViceHook, si la tiene: ",
                                                       "This is a VISE mod, another loader that this launcher does not include. Look for its ViceHook version, if it has one: ") + key);
                Paths.Add(key, path);
            }

            /// A plugin of VISE only: it has its entry points and never looks for ViceHook, which would load it and nothing would happen.
            static bool ForVise(string path)
            {
                string text = System.Text.Encoding.GetEncoding(28591).GetString(File.ReadAllBytes(path));
                return text.Contains("vise_plugin_init") && text.IndexOf("ViceHook.dll", StringComparison.OrdinalIgnoreCase) < 0 &&
                       text.IndexOf("V\0i\0c\0e\0H\0o\0o\0k\0", StringComparison.OrdinalIgnoreCase) < 0;
            }

            static void Supported(string key)
            {
                if (Match(key, @"\.rpf$|(^|\\)(update|x64|common\.rpf|dlcpacks|gamefiles|game files|gta6|gta vi)(\\|$)|\.(ytd|yft|ydr|ymap|ytyp|meta)$"))
                    throw new InvalidDataException(L.T("No se admiten RPF ni cambios en los archivos del juego.", "RPF and game file replacements are unsupported."));
            }


            internal void Read(string file)
            {
                file = Path.GetFullPath(file);
                string name = Path.GetFileName(file);
                Supported(name);
                LarpVersions.PlainPath(Path.GetDirectoryName(file));
                if (SharedSettings.Linked(file)) throw ModFiles.Conflict(file);
                if (Match(name, @"\.zip$"))
                {
                    using (var input = File.OpenRead(file))
                    {
                        if (input.Length > MaxTotal) throw BadZip();
                        var checksums = Headers(input);
                        using (var zip = new ZipArchive(input, ZipArchiveMode.Read))
                        {
                            if (checksums.Count != zip.Entries.Count) throw BadZip();
                            var raw = new Dictionary<string, int>(CI);
                            long bytes = 0;
                            for (int i = 0; i < zip.Entries.Count; i++)
                            {
                                var e = zip.Entries[i];
                                string key = e.FullName.Replace('/', '\\');
                                bool dir = key.EndsWith("\\");
                                if (dir) key = key.Substring(0, key.Length - 1);
                                Safe(key);
                                if (e.Length > MaxFile || (bytes += e.Length) > MaxTotal || raw.ContainsKey(key)) throw BadZip();
                                if (dir || Match(key, @"(^|\\)(__MACOSX|[^\\]*\bvictory\b[^\\]*)\\")) continue;
                                Supported(key);
                                if (Blocked(key)) Left.Add(key); else raw.Add(key, i);
                            }
                            foreach (var pair in Layout(raw, Path.GetFileNameWithoutExtension(name)))
                            {
                                var e = zip.Entries[pair.Value];
                                using (var data = e.Open()) Copy(pair.Key, data, e.Length, checksums[pair.Value]);
                            }
                        }
                    }
                }
                else if (Match(name, @"\.(dll|asi)$") && !Blocked(name))
                {
                    using (var data = File.OpenRead(file)) Copy(name, data, data.Length, null);
                    string stem = Path.Combine(Path.GetDirectoryName(file), Path.GetFileNameWithoutExtension(file));
                    foreach (string ext in new[] { ".ini", ".json" })
                        if (File.Exists(stem + ext)) Loose(stem + ext, Path.GetFileName(stem) + ext);
                    if (Directory.Exists(stem)) Data(stem, Path.GetFileName(stem), 0);
                }
                if (!Paths.Keys.Any(Entry)) throw Unknown();
            }

            void Loose(string file, string key)
            {
                Supported(key);
                if (Blocked(key)) { Left.Add(key); return; }
                if (SharedSettings.Linked(file)) throw ModFiles.Conflict(file);
                using (var data = File.OpenRead(file)) Copy(key, data, data.Length, null);
            }

            int visited;
            void Data(string dir, string key, int depth)
            {
                Safe(key);
                if (depth > 24 || SharedSettings.Linked(dir)) throw ModFiles.Conflict(dir);
                foreach (string p in Directory.EnumerateFileSystemEntries(dir))
                {
                    if (++visited > MaxFiles || SharedSettings.Linked(p)) throw BadZip();
                    string child = Path.Combine(key, Path.GetFileName(p));
                    if (Directory.Exists(p)) Data(p, child, depth + 1);
                    else Loose(p, child);
                }
            }

            static InvalidDataException Unknown()
            {
                return new InvalidDataException(L.T("No se reconoce el mod. Elige una DLL, un ASI o un ZIP para larp/Vodka. Los mods de VISE y los que traen su propio instalador no se pueden agregar así.",
                                                     "Unrecognized mod. Choose a DLL, an ASI or a ZIP for larp/Vodka. VISE mods and those with their own installer cannot be added this way."));
            }

            static Dictionary<string, int> Layout(Dictionary<string, int> raw, string zipName)
            {
                // Find the common wrapper from loadable files, ignoring unrelated documentation.
                var binaries = raw.Keys.Where(k => Match(k, @"\.(dll|asi)$|(^|\\)main\.lua$")).ToArray();
                if (binaries.Length == 0) throw Unknown();
                string root = "";
                while (true)
                {
                    string first = binaries[0].Substring(root.Length).Split('\\')[0];
                    string next = root + first + "\\";
                    // (A Lua mod is its folder: it stays, the last one above its main.lua.)
                    if (Match(first, @"^(mods|plugins|scripts|main\.lua)$") || binaries.Any(k => IsLua(k) && k.Split('\\').Length == next.Split('\\').Length) ||
                        !binaries.All(k => k.StartsWith(next, StringComparison.OrdinalIgnoreCase))) break;
                    root = next;
                }
                if (binaries.Any(k => k.Substring(root.Length).StartsWith("mods\\", StringComparison.OrdinalIgnoreCase)))
                    root += "mods\\";
                var result = new Dictionary<string, int>(CI);
                bool onlyLua = binaries.All(IsLua);
                foreach (var pair in raw)
                {
                    if (!pair.Key.StartsWith(root, StringComparison.OrdinalIgnoreCase)) continue;
                    string key = pair.Key.Substring(root.Length);
                    // The rest stays as its author packed it: next to ViceHook.dll, where its instructions say.
                    if (onlyLua && !Match(key, @"^(plugins|scripts)\\"))
                    {
                        if (binaries.Contains(root + "main.lua", CI)) key = Path.Combine(zipName, key);
                        else if (!key.Contains("\\")) continue;
                        key = Path.Combine("scripts", key);
                    }
                    // (Every mod brings a README or a LICENSE of the same name: beside each other they would clash, and no mod reads them.)
                    if (Match(key, @"^(readme|licen[sc]e|copying|third[-_ ]?party|notice|credits|changelog|changes|install|authors)[^\\.]*(\.(txt|md|rst|html?|pdf|rtf|[a-z]{2}(-[a-z]{2})?\.(txt|md)))?$")) continue;
                    if (result.ContainsKey(key)) throw ModFiles.Conflict(key);
                    result.Add(key, pair.Value);
                }
                if (!result.Keys.Any(Entry)) throw Unknown();
                return result;
            }
        }

        /// Returns what came with it and was left out (programs, files of the engine or of the launcher's own mods).
        internal static List<string> Add(string file, CancellationToken stop = default(CancellationToken))
        {
            string target = Game.ModsDir;
            Guard(target);
            string stage = LarpVersions.Stage();
            try
            {
                var package = new Package(stage, stop);
                package.Read(file);
                stop.ThrowIfCancellationRequested();
                Guard(target);
                string added = null;
                Edit((changes, mods, items) =>
                {
                    var paths = package.Paths;
                    // Several Lua mods may bring the same ViceLua.asi: the one that is here stays, and it names none of them.
                    foreach (string key in paths.Keys.Where(LuaHost).ToList())
                    {
                        Item has = items.FirstOrDefault(i => LuaHost(i.Key) || i.Files.Any(LuaHost));
                        if (has == null || !paths.Keys.Any(k => Entry(k) && !LuaHost(k)) || !LuaHost(has.Key) && paths.ContainsKey(has.Key)) continue;
                        paths.Remove(key);
                        package.Left.Add(key);
                    }
                    var entries = paths.Keys.Where(Entry).OrderBy(LuaHost).ThenBy(k => k, CI).ToArray();
                    if (entries.Any(IsLua) && !HasLua(mods) && !items.Any(i => !LuaHost(i.Key) && i.Files.Any(LuaHost)) && !entries.Any(LuaHost))
                        throw new InvalidDataException(L.T("Es un mod Lua. Agrega antes ViceLua.asi, que viene con ViceHook (github.com/0x000NULL/vicehook).",
                                                           "This is a Lua mod. First add ViceLua.asi, which comes with ViceHook (github.com/0x000NULL/vicehook)."));
                    var owners = items.Where(i => entries.Contains(i.Key, CI)).ToArray();
                    if (owners.Length > 1 || owners.Any(i => i.Owned == null)) throw ModFiles.Conflict(owners[0].Key);
                    Item old = owners.SingleOrDefault();
                    // (Another mod of the same name in another folder has that receipt.)
                    if (old == null && File.Exists(Path.Combine(mods, Prefix + NameOf(entries[0]) + Suffix))) throw ModFiles.Conflict(entries[0]);
                    var files = old == null ? new ModFiles(mods, Prefix + NameOf(entries[0]) + Suffix) : old.Owned;
                    bool enabled = old == null || old.On;
                    if (old == null) added = entries[0];
                    var keep = new HashSet<string>(paths.Keys, CI);
                    foreach (string key in files.Names.Where(k => !keep.Contains(k)).ToArray())
                    {
                        string path = Entry(key) ? ViceX.Current(mods, key) : Path.Combine(mods, key);
                        if (files.Matches(key, path)) changes.Stash(path, files.Expected(key));
                    }
                    foreach (var pair in paths)
                    {
                        stop.ThrowIfCancellationRequested();
                        string key = pair.Key, path = Path.Combine(mods, key);
                        if (items.Any(i => i != old && i.Files.Contains(key, CI))) throw ModFiles.Conflict(key);
                        LarpVersions.PlainPath(Path.GetDirectoryName(path));
                        if (Entry(key))
                        {
                            string current = ViceX.Current(mods, key);
                            if (!enabled) path += ".off";
                            if (File.Exists(current) && !CI.Equals(current, path)) throw ModFiles.Conflict(current);
                        }
                        // (Settings the player changed stay, also those left by an earlier removal.)
                        if (Match(key, @"\.(ini|json)$") && File.Exists(path) && !files.Matches(key, path)) continue;
                        files.Put(changes, key, pair.Value, path);
                    }
                    files.KeepOnly(keep);
                    files.Save(changes);
                    stop.ThrowIfCancellationRequested();
                });
                if (added != null) Remember(List(target).First(i => CI.Equals(i.Key, added) || i.Files.Contains(added, CI)), true, true);
                return package.Left;
            }
            finally { LarpVersions.Clean(stage); }
        }
    }

    public sealed partial class Ui
    {
        void UserModAction(Action work)
        {
            if (!ModsIdle()) return;
            try { work(); }
            catch (Exception e) { Message("Mods", e.Message); }
            BuildSettingsLater();
        }

        bool userModsInstalling, userModsClosing;

        async void InstallUserMods(string[] files)
        {
            if (!ModsIdle()) return;
            var errors = new List<string>();
            var left = new List<string>();
            using (var stop = new CancellationTokenSource())
            {
                userModsInstalling = versionBusy = true;
                larpStop = stop;
                try
                {
                    ShowProgress("Mods", L.T("Instalando…", "Installing…"), UserMods.Warning, 0);
                    for (int i = 0; i < files.Length && !stop.IsCancellationRequested; i++)
                    {
                        string file = files[i];
                        compileDetail.Text = Path.GetFileName(file);
                        try { left.AddRange(await Task.Run(() => UserMods.Add(file, stop.Token))); }
                        catch (OperationCanceledException) { break; }
                        catch (Exception e) { errors.Add(Path.GetFileName(file) + " — " + e.Message); }
                        SetProgress((i + 1) * 100 / files.Length);
                    }
                }
                finally
                {
                    larpStop = null;
                    userModsInstalling = versionBusy = false;
                    HideProgress();
                    if (userModsClosing) w.Close();
                    else OpenSettings("modmenu");
                }
            }
            if (userModsClosing) return;
            string text = string.Join("\n", errors.Take(5));
            if (left.Count > 0)
                text += (text.Length > 0 ? "\n\n" : L.T("Mod agregado.\n\n", "Mod added.\n\n"))
                      + L.T("No se copiaron estos archivos (programas, o archivos que ya pone el launcher o el motor). Si el mod los necesita, mira sus instrucciones:\n",
                            "These files were not copied (programs, or files the launcher or the engine already has). If the mod needs them, see its instructions:\n")
                      + string.Join("\n", left.Distinct().Take(8)) + (left.Count > 8 ? "\n…" : "");
            if (text.Length > 0) Message("Mods", text);
        }

        void AddUserMods(string[] files)
        {
            if (files == null || files.Length == 0 || !ModsIdle()) return;
            Action install = () => InstallUserMods(files);
            if (s.Get("UserModsWarned", "0") == "1") install();
            else Ask(L.T("¿Agregar mods?", "Add mods?"), UserMods.Warning, L.T("Instalar", "Install"), L.T("Cancelar", "Cancel"),
                () => { s.Set("UserModsWarned", "1"); SaveQuietly(); install(); }, null);
        }

        void UserModDrop(object sender, DragEventArgs e)
        {
            if (settingsTab != "modmenu" || !ViceX.Writable || !e.Data.GetDataPresent(DataFormats.FileDrop)) return;
            e.Handled = true;
            AddUserMods(e.Data.GetData(DataFormats.FileDrop) as string[]);
        }

        void UserModAdder(bool can)
        {
            settingsBody.AllowDrop = can;
            settingsBody.Drop -= UserModDrop;
            settingsBody.Drop += UserModDrop;
            var row = new WrapPanel();
            row.Children.Add(Act(L.T("Agregar mod...", "Add mod..."), () =>
            {
                if (!ModsIdle()) return;
                var picker = new Microsoft.Win32.OpenFileDialog { Multiselect = true, Filter = "Mods (*.zip, *.asi, *.dll)|*.zip;*.asi;*.dll" };
                if (picker.ShowDialog(w) == true) AddUserMods(picker.FileNames);
            }, can));
            settingsBody.Children.Add(row);
            if (!ViceX.Writable) return;
            Note(L.T("Agrega un .zip, .asi o .dll que hayas descargado, o arrástralo aquí. El launcher lo pone en su sitio, para el motor en uso. Cada perfil enciende los suyos.", "Add a .zip, .asi or .dll you downloaded, or drop it here. The launcher puts it where it goes, for the engine in use. Each profile turns on its own."), null);
        }

        void UserModCards(bool can)
        {
            if (!ViceX.Writable) return;
            try
            {
                foreach (var item in UserMods.List(Game.ModsDir).Where(i => !ModCatalog.Has(i)))
                {
                    var sw = Toggle(item.On, value => UserModAction(() => UserMods.Change(item.Key, value)));
                    sw.IsEnabled = can;
                    var state = item.On ? Badge(L.T("Activado", "On"), Green) : Badge(L.T("Apagado", "Off"), Orange);
                    var source = Badge(item.Owned == null ? L.T("Detectado", "Detected") : L.T("Agregado", "Added"), Green);
                    var body = MenuCard(Path.GetFileNameWithoutExtension(item.Name), new[] { state, source },
                        item.Key + (item.Files.Length > 1 ? string.Format(L.T(" y {0} archivos más", " and {0} more files"), item.Files.Length - 1) : ""), null, sw);
                    if (item.Owned == null && item.On && !(s.ModMenu && Game.HasModMenu) && !ViceX.On(s) && !Homestead.On(s) && !UserMods.Active(Game.ModsDir))
                        Muted(body, L.T("Lo pusiste tú en la carpeta. Se carga cuando Kerosene, ViceX, Homestead u otro mod agregado está activado.",
                                        "You put it in the folder yourself. It loads when Kerosene, ViceX, Homestead or another added mod is on."));
                    if (item.On && UserMods.NeedsLua(Game.ModsDir, item))
                        Muted(body, L.T("No funcionará: es un mod Lua y falta ViceLua.asi (viene con ViceHook) o está apagado.", "It will not work: it is a Lua mod and ViceLua.asi (it comes with ViceHook) is missing or off."));
                    var tools = new WrapPanel { Margin = new Thickness(0, 8, 0, 0) };
                    tools.Children.Add(Act(L.T("Abrir carpeta", "Open folder"), () =>
                        OpenFolder(Path.GetDirectoryName(Path.Combine(Game.ModsDir, item.Key)), false), true));
                    if (item.Owned != null)
                        tools.Children.Add(Act(L.T("Quitar", "Remove"), () => Ask(item.Name,
                            L.T("¿Quitar el mod? Se conservarán los archivos nuevos o modificados.", "Remove this mod? New or modified files will be kept."),
                            L.T("Quitar", "Remove"), L.T("Cancelar", "Cancel"), () => UserModAction(() => UserMods.Change(item.Key, null)), null), can));
                    body.Children.Add(tools);
                }
            }
            catch (Exception e) { Note(e.Message, null); }
        }
    }
}
