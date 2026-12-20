// ItsNotPasttelito VI - ViceX (Draco's story-mode trainer, git.gtahub.st/Draco/ViceX-Larp), optional, beside
// Kerosene. Downloaded only when the player turns it on, from its one official place (GTA Hub's releases), checked
// against the release's SHA256SUMS.txt. It goes where larp loads mods by itself: larp\mods\vicex.dll (the loader)
// and larp\mods\vicex\ (the trainer, its settings.ini and log). Nothing is injected by the launcher.
// Turned off, the loader at the top of mods is taken away (a copy stays in mods\vicex), so larp loads nothing of it.
// Also: the open keys of both menus (Kerosene's menu_key, ViceX's menu.open_key / menu.pad_open), set from the launcher.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace Pasttelito
{
    internal static class ViceX
    {
        const string Api = "https://git.gtahub.st/api/v1/repos/Draco/ViceX-Larp/releases?limit=30";
        internal const string Page = "https://git.gtahub.st/Draco/ViceX-Larp";
        const string KeptLoader = "vicex.dll.pasttelito";   // the loader's copy, in mods\vicex (larp reads only the top of mods)
        const string Stamp = ".pasttelito-vicex";           // the installed release's tag

        // ViceX's own lists (src/core/Trainer.cpp): menu.open_key and menu.pad_open are indexes into them.
        internal static readonly string[] OpenKeys = { "F4", "F5", "F6", "F7", "F8", "F9", "F10", "F11", "Insert", "Home" };
        internal static readonly string[] PadOpen = { "RB + right", "LB + RB", "Off" };
        internal const int DefaultKey = 9;   // Home: F5-F10 are larp's, F4 and F11 Kerosene's, Insert ViceHook's
        internal const int DefaultPad = 1;   // LB + RB: well apart from Kerosene's RB + d-pad left

        internal sealed class Offer { internal string Tag; internal Version Version; internal Release Zip; internal string SumsUrl; }

        internal static string Folder(string mods) { return Path.Combine(mods, "vicex"); }
        internal static bool Installed(string mods) { return File.Exists(Path.Combine(Folder(mods), "vicex_core.dll")) && File.Exists(Path.Combine(Folder(mods), KeptLoader)); }
        internal static string InstalledTag(string mods)
        {
            try { string f = Path.Combine(Folder(mods), Stamp); return File.Exists(f) ? File.ReadAllText(f).Trim() : ""; }
            catch (Exception) { return ""; }
        }
        internal static bool Writable { get { return Game.HasLarp && !LarpVersions.Active.StartsWith("custom:"); } }
        /// On and in place for the larp in use (a custom larp is never written to: there it is not loaded).
        internal static bool On(Settings s) { return s.Get("ViceX", "0") == "1" && Writable && Installed(Game.ModsDir); }

        /// The newest stable ViceX for larp: a "v1.2.3" release with ViceX-payload-<v>.zip and SHA256SUMS.txt.
        internal static Offer Latest()
        {
            object[] rows = (object[])new JavaScriptSerializer { MaxJsonLength = 8000000 }.DeserializeObject(Download(Api));
            Offer best = null;
            foreach (Dictionary<string, object> row in rows)
            {
                string tag = Updater.Str(row, "tag_name");
                Match m = Regex.Match(tag, @"^v(\d+\.\d+\.\d+)$");
                if (!m.Success || object.Equals(row["prerelease"], true) || object.Equals(row["draft"], true)) continue;
                Version v;
                if (!Version.TryParse(m.Groups[1].Value, out v)) continue;
                string zipUrl = null, sums = null; long size = 0;
                foreach (Dictionary<string, object> a in (object[])row["assets"])
                {
                    string name = Updater.Str(a, "name"), url = Updater.Str(a, "browser_download_url");
                    if (!url.StartsWith("https://git.gtahub.st/Draco/ViceX-Larp/releases/download/", StringComparison.Ordinal)) continue;
                    if (name == "ViceX-payload-" + m.Groups[1].Value + ".zip") { zipUrl = url; size = Convert.ToInt64(a["size"]); }
                    if (name == "SHA256SUMS.txt") sums = url;
                }
                if (zipUrl == null || sums == null || size <= 0) continue;
                if (best == null || v > best.Version)
                    best = new Offer { Tag = tag, Version = v, SumsUrl = sums,
                        Zip = new Release { Tag = tag, ZipUrl = zipUrl, ZipName = "ViceX-payload-" + m.Groups[1].Value + ".zip", ZipSize = size } };
            }
            return best;
        }

        static string Download(string url)
        {
            using (var c = Updater.Client()) return c.DownloadString(url);
        }

        /// Is `offer` newer than what this larp has (or does it have none)?
        internal static bool Newer(Offer offer, string mods)
        {
            if (offer == null) return false;
            if (!Installed(mods)) return true;
            Match m = Regex.Match(InstalledTag(mods), @"^v(\d+\.\d+\.\d+)$");
            Version have;
            return !m.Success || !Version.TryParse(m.Groups[1].Value, out have) || have < offer.Version;
        }

        /// Downloads, checks and puts ViceX in larp\mods\vicex, keeping its settings, profiles and log.
        internal static void Install(Offer offer, string larp, CancellationToken stop, Action<int> progress)
        {
            if (Game.AnyGameRunning()) throw new IOException(L.T("Cierra el juego primero.", "Close the game first."));
            if (!Writable || !Game.SamePath(larp, Game.LarpDir)) throw new InvalidOperationException(L.T("ViceX no se instala en una versión personalizada de larp.", "ViceX is not installed into a custom larp version."));
            string sums = Download(offer.SumsUrl);
            Match h = Regex.Match(sums, @"(?m)^([a-fA-F0-9]{64})\s+\*?" + Regex.Escape(offer.Zip.ZipName) + @"\s*$");
            if (!h.Success) throw new InvalidDataException(L.T("La versión de ViceX no trae su SHA-256.", "The ViceX release has no SHA-256 for it."));
            offer.Zip.Sha256 = h.Groups[1].Value.ToLowerInvariant();
            string stage = LarpVersions.Stage();
            try
            {
                string zip = Path.Combine(stage, "vicex.part"), x = Path.Combine(stage, "new");
                LarpVersions.Fetch(offer.Zip, zip, stop, progress);
                LarpVersions.Extract(zip, x, stop);
                // Only what a ViceX payload has: vicex.dll at the top and the vicex folder.
                var top = Directory.GetFileSystemEntries(x).Select(Path.GetFileName).ToList();
                if (!File.Exists(Path.Combine(x, "vicex.dll")) || !File.Exists(Path.Combine(x, @"vicex\vicex_core.dll")) ||
                    top.Any(n => !n.Equals("vicex.dll", StringComparison.OrdinalIgnoreCase) && !n.Equals("vicex", StringComparison.OrdinalIgnoreCase)))
                    throw new InvalidDataException(L.T("Paquete de ViceX incompleto o desconocido.", "Incomplete or unknown ViceX package."));
                stop.ThrowIfCancellationRequested();
                Place(x, larp, offer.Tag);
            }
            finally { try { LarpVersions.Clean(stage); } catch (Exception) { } }
        }

        static void Place(string x, string larp, string tag)
        {
            string mods = Path.Combine(larp, "mods");
            LarpVersions.PlainTree(x);
            MenuUpdate.Commit(larp, changes =>
            {
                var owned = ModFiles.Legacy(mods, ModFiles.VX, changes);
                if (!LegacyMods.Reconcile(changes, mods, "vicex.dll", owned))
                    throw new IOException(L.T("Se conservan vicex.dll y vicex.dll.off. Revisa las copias antes de actualizar.",
                                              "Keeping vicex.dll and vicex.dll.off. Check both copies before updating."));
                string oldTop = Current(mods, "vicex.dll"), kept = Path.Combine(mods, LoaderKey);
                if (File.Exists(oldTop) && (!File.Exists(kept) || ModFiles.Hash(oldTop) != ModFiles.Hash(kept)) &&
                    !owned.Matches("vicex.dll", oldTop)) throw ModFiles.Conflict(oldTop);
                string src = Path.Combine(x, "vicex");
                foreach (string file in Directory.GetFiles(src, "*", SearchOption.AllDirectories))
                {
                    string key = file.Substring(x.Length + 1);
                    if (key.Equals(@"vicex\settings.ini", StringComparison.OrdinalIgnoreCase) ||
                        key.Equals(@"vicex\vicex.log", StringComparison.OrdinalIgnoreCase)) continue;
                    owned.Put(changes, key, file);
                }
                string ini = ViceXIni(mods);
                if (!File.Exists(ini)) changes.Put(changes.Text(
                    "# ViceX settings. You can edit this file while the game is closed.\nmenu.open_key=" + DefaultKey + "\nmenu.pad_open=" + DefaultPad + "\n"), ini, null);
                string loader = Path.Combine(x, "vicex.dll");
                owned.Put(changes, LoaderKey, loader);
                string top = Current(mods, "vicex.dll");
                if (!File.Exists(top)) top += ".off";
                owned.Put(changes, "vicex.dll", loader, top);
                owned.Text(changes, Path.Combine("vicex", Stamp), tag);
                owned.Save(changes);
            });
        }

        static readonly string LoaderKey = Path.Combine("vicex", KeptLoader);

        internal static bool Present(string dir, string name)
        {
            string path = Path.Combine(dir, name);
            return File.Exists(path) || File.Exists(path + ".off");
        }

        internal static string Current(string dir, string name)
        {
            string path = Path.Combine(dir, name);
            if (!File.Exists(path + ".off")) return path;
            if (File.Exists(path)) throw new IOException(L.T("Hay dos copias. Revisa ", "Two copies found. Check ") + path + " / " + name + ".off");
            return path + ".off";
        }

        static void SetEnabled(ChangeSet changes, string mods, string name, bool on, ModFiles files)
        {
            string from = Current(mods, name), to = Path.Combine(mods, name) + (on ? "" : ".off");
            if (!File.Exists(from)) return;
            if (from == to && (!on || name != "homestead.dll")) return;
            if (name == "homestead.dll")
            {
                if (!files.Matches(name, from)) throw ModFiles.Conflict(from);
            }
            else if (!files.Accept(name, from)) { AppLog.Write(ModFiles.Conflict(from).Message); return; }
            if (from != to) changes.Move(from, to, files.Expected(name) ?? ModFiles.Hash(from));
        }

        internal static bool OwnHook(string mods)
        {
            try
            {
                string hook = Current(mods, "ViceHook.dll");
                string hash = Path.Combine(mods, "vicehook.sha256");
                var menu = new ModFiles(mods, ModFiles.Menu);
                if (!File.Exists(hook)) return false;
                if (LegacyMods.Known("ViceHook.dll", ModFiles.Hash(hook))) return true;
                if (!menu.Accept("ViceHook.dll", hook)) return false;
                if (File.Exists(hash))
                    return !SharedSettings.Linked(hash) && File.ReadAllText(hash).Trim() == ModFiles.Hash(hook);
                return menu.Matches("ViceHook.dll", hook) || Regex.IsMatch(MenuUpdate.Installed(mods), MenuUpdate.StampPattern);
            }
            catch (Exception) { return false; }
        }

        internal static bool KeepHome(string mods, bool enabled)
        {
            const string key = "homestead.dll";
            string path = Path.Combine(mods, key);
            if (LegacyMods.Pair(mods, key)) return true;
            if (enabled || !File.Exists(path)) return false;
            try { return !new ModFiles(mods, Homestead.Manifest).Matches(key, path); }
            catch (IOException) { return true; }
            catch (UnauthorizedAccessException) { return true; }
        }

        internal static void Sync(Settings s, Action save = null)
        {
            if (!Writable) { if (save != null) save(); return; }
            if (Game.AnyGameRunning()) throw new IOException(L.T("Cierra el juego primero.", "Close the game first."));
            string mods = Game.ModsDir;
            ChangeSet.Run(Game.LarpDir, changes =>
            {
                bool h = Homestead.On(s), k = s.ModMenu && Game.HasModMenu, vicex = On(s);
                if (h) Homestead.CheckDuplicates(Game.LarpDir);
                if (!Directory.Exists(mods)) return;
                UserMods.Apply(changes, mods);
                bool needsHook = UserMods.Active(mods, true);
                if (needsHook) UserMods.EnsureHook(changes, mods);
                UserMods.RenewHook(changes, mods);
                SyncLegacy(changes, mods, k, h || needsHook, vicex);
                if (KeepHome(mods, s.HomesteadOn))
                    AppLog.Write(L.T("Se conserva la DLL ajena o duplicada de Homestead en ",
                                     "Keeping the external or duplicate Homestead DLL in ") + mods);
                else if (h || File.Exists(Path.Combine(mods, "homestead.dll")))
                    SetEnabled(changes, mods, "homestead.dll", h, new ModFiles(mods, Homestead.Manifest));
                if (Game.AnyGameRunning()) throw new IOException(L.T("Cierra el juego primero.", "Close the game first."));
            }, save, true);
        }

        internal static void SyncLegacy(ChangeSet changes, string mods, bool k, bool h, bool vicex)
        {
            var vx = ModFiles.Legacy(mods, ModFiles.VX, changes, true);
            if (vx != null && Installed(mods) && LegacyMods.Reconcile(changes, mods, "vicex.dll", vx))
            {
                string kept = Path.Combine(mods, LoaderKey), top = Current(mods, "vicex.dll");
                if (vx.Accept(LoaderKey, kept) && vx.Accept(@"vicex\vicex_core.dll", Path.Combine(mods, @"vicex\vicex_core.dll")))
                {
                    if (vicex && !File.Exists(top)) changes.Put(kept, top, null);
                    else if (vicex && vx.Matches("vicex.dll", top) && LegacyMods.Known("vicex.dll", vx.Expected("vicex.dll")) &&
                             ModFiles.Hash(top) != ModFiles.Hash(kept))
                    {
                        vx.Put(changes, "vicex.dll", kept, top);
                        vx.Save(changes);
                    }
                    if (File.Exists(top) && ModFiles.Hash(top) == ModFiles.Hash(kept))
                        SetEnabled(changes, mods, "vicex.dll", vicex, vx);
                }
            }
            var menu = ModFiles.Legacy(mods, ModFiles.Menu, changes, true);
            if (menu == null) return;
            if (LegacyMods.Reconcile(changes, mods, ModFiles.Asi, menu) && Game.HasModMenu)
                SetEnabled(changes, mods, ModFiles.Asi, k, menu);
            if (!LegacyMods.Reconcile(changes, mods, "ViceHook.dll", menu)) return;
            if (OwnHook(mods) || (Game.HasModMenu && menu.Expected("ViceHook.dll") == null &&
                                  !File.Exists(Path.Combine(mods, "vicehook.sha256"))))
                SetEnabled(changes, mods, "ViceHook.dll", k || h, menu);
        }

        // ---- keys ----

        static string ViceXIni(string mods) { return Path.Combine(Folder(mods), "settings.ini"); }
        internal static string KeroseneIni(string mods) { return Path.Combine(mods, @"plugins\Kerosene\settings.ini"); }

        internal static int GetIndex(string mods, string key, int fallback, int count)
        {
            string v = ReadIni(ViceXIni(mods), key);
            int n;
            return int.TryParse(v, NumberStyles.None, CultureInfo.InvariantCulture, out n) && n >= 0 && n < count ? n : fallback;
        }
        internal static void SetIndex(string mods, string key, int value) { WriteIni(ViceXIni(mods), key, value.ToString(CultureInfo.InvariantCulture), "="); }

        /// Kerosene's menu key as it would take it ("auto": F4 under larp).
        internal static string KeroseneKey(string mods)
        {
            string v = ReadIni(KeroseneIni(mods), "menu_key");
            return string.IsNullOrEmpty(v) || v.Equals("auto", StringComparison.OrdinalIgnoreCase) ? "F4" : v;
        }
        internal static void SetKeroseneKey(string mods, string name) { WriteIni(KeroseneIni(mods), "menu_key", name, "="); }
        /// Kerosene's other shortcuts (clean, ghost, noclip): the launcher writes them out before each start
        /// (Kerosene.EnsureKeys: F3, F1, F11 unless the player chose others), so "auto" is read as those.
        internal static string[] KeroseneOthers(string mods)
        {
            string[] keys = { "clean_key", "ghost_key", "noclip_key" }, auto = { "F3", "F1", "F11" };
            var r = new string[3];
            for (int i = 0; i < 3; i++)
            {
                string v = ReadIni(KeroseneIni(mods), keys[i]);
                r[i] = string.IsNullOrEmpty(v) || v.Equals("auto", StringComparison.OrdinalIgnoreCase) ? auto[i] : v;
            }
            return r;
        }

        internal static string ReadIni(string file, string key)
        {
            try
            {
                if (!File.Exists(file)) return null;
                ModFiles.Hash(file);
                return IniValue(File.ReadAllLines(file), key);
            }
            catch (Exception) { return null; }
        }

        internal static string IniValue(IEnumerable<string> lines, string key)
        {
            foreach (string line in lines)
            {
                Match m = Regex.Match(line, @"^\s*" + Regex.Escape(key) + @"\s*=\s*(.*?)\s*$");
                if (m.Success) return m.Groups[1].Value;
            }
            return null;
        }

        internal static void SetLine(List<string> lines, string key, string value, string sep)
        {
            int at = lines.FindIndex(l => Regex.IsMatch(l, @"^\s*" + Regex.Escape(key) + @"\s*="));
            if (at >= 0) lines[at] = key + sep + value; else lines.Add(key + sep + value);
        }

        /// One key=value line changed (or added), the rest of the file as it was.
        internal static void WriteIni(string file, string key, string value, string sep)
        {
            EditIni(file, lines => SetLine(lines, key, value, sep));
        }

        internal static void EditIni(string file, Action<List<string>> edit)
        {
            if (Game.AnyGameRunning()) throw new IOException(L.T("Cierra el juego primero: el menú guarda sus ajustes al cerrarse.", "Close the game first: the menu saves its settings as it closes."));
            string mods = Game.ModsDir;
            if (!Writable || (!Game.SamePath(file, ViceXIni(mods)) && !Game.SamePath(file, KeroseneIni(mods))))
                throw ModFiles.Conflict(file);
            LarpVersions.PlainPath(Path.GetDirectoryName(file));
            string before = File.Exists(file) ? ModFiles.Hash(file) : null;
            string[] original = before == null ? new string[0] : File.ReadAllLines(file);
            var lines = original.ToList();
            edit(lines);
            if (lines.SequenceEqual(original)) return;
            MenuUpdate.Commit(Game.LarpDir, changes =>
            {
                changes.Put(changes.Text(string.Join("\r\n", lines) + "\r\n"), file, before);
            });
        }

        /// The name a menu uses for a pressed key (null: none of the ones the menus take).
        internal static string KeyName(Key k)
        {
            if (k >= Key.F1 && k <= Key.F12) return "F" + (k - Key.F1 + 1);
            switch (k)
            {
                case Key.Home: return "Home";
                case Key.End: return "End";
                case Key.PageUp: return "Page Up";
                case Key.PageDown: return "Page Down";
                case Key.Delete: return "Delete";
                case Key.Insert: return "Insert";
                case Key.Multiply: return "Num *";
                case Key.Divide: return "Num /";
                case Key.Subtract: return "Num -";
                case Key.Add: return "Num +";
                case Key.Scroll: return "Scroll Lock";
                case Key.Pause: return "Pause";
            }
            return null;
        }

        /// Who already uses a key while playing with larp and the menus (null: free).
        internal static string KeyTaken(string name, string forWhom, string keroseneKey, string[] keroseneOthers, string vicexKey, bool kerosene, bool vicex)
        {
            bool other = keroseneOthers.Any(k => k.Equals(name, StringComparison.OrdinalIgnoreCase));
            switch (name)
            {
                case "F5": return L.T("larp (modo a pie)", "larp (on-foot mode)");
                case "F6": return L.T("larp (captura del ratón)", "larp (mouse capture)");
                case "F7": return L.T("larp (primera persona)", "larp (first person)");
                case "F8": return L.T("larp (cámara del vehículo)", "larp (vehicle camera)");
                case "F9": return L.T("larp (panel de rendimiento)", "larp (performance panel)");
                case "F10": return L.T("larp (ajustes)", "larp (settings)");
                case "Insert": if (kerosene) return L.T("ViceHook (recargar)", "ViceHook (reload)"); break;
            }
            if (name.Equals(CatalogMod.CarsKey(Game.ModsDir), StringComparison.OrdinalIgnoreCase)) return "Persistent Cars";
            if (forWhom == "vicex" && kerosene)
            {
                if (name == keroseneKey) return L.T("Kerosene (abrir el menú)", "Kerosene (open the menu)");
                if (other) return L.T("Kerosene (sus atajos)", "Kerosene (its shortcuts)");
            }
            if (forWhom == "kerosene")
            {
                // (official Kerosene keeps F2 under larp, for GIMZZY's build: picked, it would fall back to larp's F5)
                if (name == "F2") return L.T("Kerosene (la reserva bajo larp para soltar el ratón en la versión de GIMZZY)", "Kerosene (it keeps it under larp for the mouse release in GIMZZY's build)");
                if (vicex && name == vicexKey) return L.T("ViceX (abrir el menú)", "ViceX (open the menu)");
                if (other) return L.T("Kerosene (sus otros atajos)", "Kerosene (its other shortcuts)");
            }
            return null;
        }
    }

    public sealed partial class Ui
    {
        Button recording;          // the key box waiting for a key
        Action<Key> recorded;

        /// A small box with the key; pressed, it waits for the next key (Esc: leave it).
        Button KeyBox(string current, Action<Key> picked)
        {
            Button b = SmallButton(current, null);
            b.MinWidth = 86;
            b.Padding = new Thickness(12, 5, 12, 5);
            b.FontSize = 13;
            b.ToolTip = L.T("Pulsa aquí y luego la tecla que quieras para abrir el menú", "Click here, then the key you want to open the menu with");
            b.Click += (x, e) =>
            {
                if (recording != null) recording.Content = recording.Tag;
                b.Tag = b.Content;
                b.Content = L.T("Pulsa una tecla…", "Press a key…");
                recording = b;
                recorded = picked;
                b.Focus();
            };
            return b;
        }

        /// Called from the window's PreviewKeyDown: true when a key box took the key.
        bool RecordKey(KeyEventArgs e)
        {
            if (recording == null) return false;
            Key k = e.Key == Key.System ? e.SystemKey : e.Key;
            e.Handled = true;
            Button b = recording;
            Action<Key> done = recorded;
            recording = null; recorded = null;
            b.Content = b.Tag;
            if (k != Key.Escape) done(k);
            return true;
        }

        sealed class ModEntry
        {
            internal string Name, Setting, Credit, Page, Description, Info, Version, Notice;
            internal bool Installed, Available;
            internal Button Key;
            internal Action Enable;
            internal Action<StackPanel> Tools;
        }

        void SetMod(string setting, bool value)
        {
            string old = s.Get(setting, "0");
            bool notice = s.ModMenuPlayNotice;
            try
            {
                if (!VersionIdle()) throw new IOException(L.T("Espera a que termine la operación y cierra el juego.", "Wait for the operation to finish and close the game."));
                s.Set(setting, value ? "1" : "0");
                if (setting == "ModMenu" && value) s.ModMenuPlayNotice = true;
                ViceX.Sync(s, s.Save);
                ShowSummary();
            }
            catch (Exception e)
            {
                s.Set(setting, old);
                s.ModMenuPlayNotice = notice;
                Message(L.T("No se pudo cambiar el mod", "Could not change the mod"), e.Message);
            }
            BuildSettingsLater();
        }

        bool ModsIdle()
        {
            if (VersionIdle()) return true;
            Message("Mods", L.T("Espera a que termine la operación y cierra el juego.", "Wait for the operation to finish and close the game."));
            return false;
        }

        void ModMenuTab()
        {
            string mods = Game.ModsDir;
            bool can = ViceX.Writable && VersionIdle();
            Note(L.T("Solo para el modo historia. Combinar mods puede provocar fallos.", "Story mode only. Combining mods may cause crashes."), null);
            ProfileModNote();
            if (!LarpOptions.Active.HasEnv("LARP_NO_MODS"))
                Note(string.Format(L.T("Aviso: {0} no tiene el interruptor de mods del launcher. Puede cargar otros mods.",
                                       "Note: {0} has no launcher mods switch. It may load other mods."), Engines.ActiveLabel), null).Foreground = new SolidColorBrush(Orange);

            var entries = new[] {
                new ModEntry {
                    Name = "Kerosene", Setting = "ModMenu", Credit = "ACDevkit · MIT", Page = Kerosene.Page,
                    Description = L.T("Cambia vehículos, armas y clima.", "Change vehicles, weapons and weather."),
                    Info = L.T("Menú en inglés con teletransporte, personaje y más. Mando: RB + cruceta izquierda. F11: noclip.",
                               "English menu with teleport, character options and more. Pad: RB + d-pad left. F11: noclip."),
                    Installed = Game.HasModMenu, Available = Game.HasLarp && (ViceX.Writable || Game.HasModMenu), Version = Kerosene.InstalledTag(mods),
                    Notice = Game.HasModMenu ? L.T("Recomendado · Incluido", "Recommended · Included") :
                        L.T("Falta ViceHook.dll o plugins\\Kerosene.asi. No se cargará Kerosene.", "Missing ViceHook.dll or plugins\\Kerosene.asi. Kerosene will not load."),
                    Key = KeyBox(ViceX.KeroseneKey(mods), k => PickKey("kerosene", k)),
                    Enable = () => AskModMenuOn(() => SetMod("ModMenu", true), BuildSettingsLater),
                    Tools = body => { if (Game.HasModMenu) KeroseneTools(body, can); }
                },
                new ModEntry {
                    Name = "ViceX", Setting = "ViceX", Credit = "Draco · ©", Page = ViceX.Page,
                    Description = L.T("Más de 180 trucos con teclado numérico.", "180+ cheats using the number pad."),
                    Info = L.T("Teclado numérico: 8/2 mover, 4/6 cambiar, 5 elegir, 0 atrás. Todos los derechos reservados.",
                               "Number pad: 8/2 move, 4/6 change, 5 select, 0 back. All rights reserved."),
                    Installed = ViceX.Installed(mods), Available = ViceX.Writable, Version = ViceX.InstalledTag(mods),
                    Key = KeyBox(ViceX.OpenKeys[ViceX.GetIndex(mods, "menu.open_key", ViceX.DefaultKey, ViceX.OpenKeys.Length)], k => PickKey("vicex", k)),
                    Enable = () => AskViceXOn(() => SetMod("ViceX", true), BuildSettingsLater),
                    Tools = body => ViceXTools(body, mods, can, ViceX.Installed(mods))
                },
                new ModEntry {
                    Name = "Homestead", Setting = "Homestead", Credit = "svnvs · © 2026", Page = Homestead.Page,
                    Description = L.T("Compra casas, coloca muebles y adopta mascotas.", "Buy homes, place furniture and adopt pets."),
                    Info = L.T("Actívalo con el juego cerrado. Requiere la versión Xbox Series 1.0.2.1. Al apagarlo se conservan tus datos. Uso personal gratuito. No redistribuyas sus archivos.",
                               "Enable with the game closed. Requires Xbox Series build 1.0.2.1. Your data stays when disabled. Free for personal play. Do not redistribute its files."),
                    Installed = Homestead.Installed(mods), Available = ViceX.Writable, Version = Homestead.Tag(mods), Notice = Homestead.Warning,
                    Enable = AskHomesteadOn,
                    Tools = body => body.Children.Add(Act(L.T("Buscar actualización", "Check for update"), () => CheckHomestead(false, false), can))
                }
            };
            var top = new WrapPanel { Margin = new Thickness(0, 4, 0, 4) };
            top.Children.Add(Act(modsChecking ? L.T("Buscando…", "Checking…") : L.T("Buscar actualizaciones", "Check for updates"), CheckAllMods, can && !modsChecking));
            settingsBody.Children.Add(top);
            Note(L.T("Busca versiones nuevas de los mods que tienes activados y te las ofrece.", "Looks for new versions of the mods you have on and offers them."), null);
            SubHeader(L.T("MENÚS Y CASAS", "MENUS AND HOMES"));
            foreach (ModEntry entry in entries) ModCard(entry, can);
            SubHeader(L.T("MÁS MODS", "MORE MODS"));
            Note(L.T("De la comunidad. Se descargan al activarlos y cada perfil enciende los suyos.", "From the community. Downloaded when turned on, and each profile turns on its own."), null);
            CatalogCards(can);
            SubHeader(L.T("TUS MODS", "YOUR MODS"));
            UserModAdder(can);
            UserModCards(can);
            ModMenuNotes();
        }

        void ModCard(ModEntry entry, bool can)
        {
            bool selected = s.Get(entry.Setting, "0") == "1" && entry.Available;
            bool active = selected && entry.Installed;
            var state = active ? Badge(L.T("Activado", "On"), Green) : Badge(L.T("Apagado", "Off"), Color.FromRgb(0xB9, 0xA6, 0xE8));
            var version = entry.Installed ? Badge(entry.Version.Length > 0 ? entry.Version : L.T("Versión desconocida", "Unknown version"), Color.FromRgb(0x5B, 0xB8, 0xFF))
                                           : Badge(L.T("Sin instalar", "Not installed"), Orange);
            CheckBox sw = Toggle(selected, value =>
            {
                if (!ModsIdle()) { BuildSettingsLater(); return; }
                if (value) entry.Enable(); else SetMod(entry.Setting, false);
            });
            sw.IsEnabled = entry.Available && VersionIdle();
            if (entry.Key != null) entry.Key.IsEnabled = can && entry.Installed;
            StackPanel body = MenuCard(entry.Name, new[] { state, version }, entry.Description, entry.Key, sw);
            if (entry.Notice != null) Muted(body, entry.Notice);
            if (!entry.Available) Muted(body, Game.HasLarp ? L.T("No disponible en versiones personalizadas.", "Unavailable with custom versions.")
                                                              : L.T("Primero elige y descarga un motor en Ajustes > Motor del juego.", "First choose and download an engine in Settings > Game engine."));
            else if (!entry.Installed && entry.Setting != "ModMenu")
                Muted(body, selected ? L.T("Pendiente de instalación al jugar.", "Installation pending on play.") :
                                       L.T("Se descarga al activarlo.", "Downloaded when enabled."));
            var links = new WrapPanel { Margin = new Thickness(0, 8, 0, 0) };
            Button credit = Act(entry.Credit + " ↗", () => OpenLink(entry.Page), true);
            credit.Margin = new Thickness(0);
            links.Children.Add(credit);
            var details = new StackPanel { Visibility = Visibility.Collapsed };
            Muted(details, entry.Info);
            entry.Tools(details);
            Button more = null;
            more = Act(L.T("Más info", "More info"), () =>
            {
                bool show = details.Visibility != Visibility.Visible;
                details.Visibility = show ? Visibility.Visible : Visibility.Collapsed;
                more.Content = show ? L.T("Menos info", "Less info") : L.T("Más info", "More info");
            }, true);
            more.Margin = new Thickness(8, 0, 0, 0);
            links.Children.Add(more);
            body.Children.Add(links);
            body.Children.Add(details);
        }

        void ViceXTools(StackPanel vBody, string mods, bool can, bool installed)
        {
            var tools = new WrapPanel { Margin = new Thickness(0, 8, 0, 0) };
            if (installed)
            {
                tools.Children.Add(new TextBlock { Text = L.T("Mando:", "Pad:"), Foreground = (Brush)w.FindResource("Sub"), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 8) });
                int pad = ViceX.GetIndex(mods, "menu.pad_open", ViceX.DefaultPad, ViceX.PadOpen.Length);
                string[][] pads = { new[] { "RB + derecha", "RB + right" }, new[] { "LB + RB", "LB + RB" }, new[] { "Apagado", "Off" } };
                for (int i = 0; i < pads.Length; i++)
                {
                    int value = i;
                    var rb = new RadioButton { Content = L.T(pads[i][0], pads[i][1]), GroupName = "vicexPad", IsChecked = pad == i, IsEnabled = can, FontSize = 12.5, Padding = new Thickness(10, 4, 10, 4) };
                    rb.Style = (Style)w.FindResource("Pill");
                    rb.Checked += (x, e) => { try { if (!ModsIdle()) return; ViceX.SetIndex(mods, "menu.pad_open", value); } catch (Exception ex) { Message("ViceX", ex.Message); } };
                    tools.Children.Add(rb);
                }
                tools.Children.Add(new Border { Width = 10 });
            }
            Button upd = Act(L.T("Buscar actualización", "Check for update"), () => CheckViceX(null), can);
            upd.Margin = new Thickness(0, 0, 8, 8);
            tools.Children.Add(upd);
            Button page = Act(L.T("Página de ViceX", "ViceX's page"), () => OpenLink(ViceX.Page), true);
            page.Margin = new Thickness(0, 0, 8, 8);
            tools.Children.Add(page);
            vBody.Children.Add(tools);
        }

        void ModMenuNotes()
        {

            Note(L.T("Para cambiar la tecla de un menú, pulsa su cuadro y luego la tecla nueva. Solo valen F1-F4, F11, F12, Inicio, Fin, Insert y similares: las letras las usa el juego y estos menús no admiten combinaciones.",
                     "To change a menu's key, click its box, then the new key. Only F1-F4, F11, F12, Home, End, Insert and the like work: letters are the game's and these menus take no combinations."), null);

            Header(L.T("Actualizaciones", "Updates"));
            Switch(L.T("Buscar actualizaciones de mods al jugar", "Check for mod updates on play"),
                   L.T("Los mods activados, desde sus páginas oficiales (y ViceHook desde la nuestra). Siempre pregunta antes de instalar y conserva tus ajustes; si un Kerosene nuevo no arranca, vuelve solo al anterior.",
                       "The mods that are on, from their official pages (and ViceHook from ours). It always asks before installing and keeps your settings; if a new Kerosene does not start, the previous one comes back by itself."),
                   s.Get("ModMenuAutoUpdates", "1") == "1", v => { s.Set("ModMenuAutoUpdates", v ? "1" : "0"); SaveQuietly(); });

            Header(L.T("Créditos y archivos", "Credits and files"));
            Note(L.T("Kerosene (ACDevkit/Kerosene, MIT) se verifica con SHA-256. ViceHook (0x000NULL/vicehook, MIT) carga los plugins. Carpeta de mods y ViceHook.log:\n",
                     "Kerosene (ACDevkit/Kerosene, MIT) is verified with SHA-256. ViceHook (0x000NULL/vicehook, MIT) loads the plugins. Mods and ViceHook.log folder:\n") + Game.ModsDir, null);
            Note(L.T("ViceX (Draco, git.gtahub.st/Draco/ViceX-Larp), todos los derechos reservados. Ajustes y vicex.log:\n",
                     "ViceX (Draco, git.gtahub.st/Draco/ViceX-Larp), all rights reserved. Settings and vicex.log:\n") + ViceX.Folder(Game.ModsDir), null);
        }

        CheckBox Toggle(bool value, Action<bool> set)
        {
            var cb = new CheckBox { IsChecked = value, VerticalAlignment = VerticalAlignment.Center };
            cb.Style = (Style)w.FindResource("Switch");
            cb.Checked += (o, e) => set(true);
            cb.Unchecked += (o, e) => set(false);
            return cb;
        }

        /// A card: name and badge, then the key box and the switch on the right; the text below. Returns its body for more.
        StackPanel MenuCard(string name, Border[] badges, string text, Button key, CheckBox sw)
        {
            var body = new StackPanel();
            var head = new Grid();
            head.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            head.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            var title = new WrapPanel { VerticalAlignment = VerticalAlignment.Center };
            title.Children.Add(new TextBlock { Text = name, FontSize = 17, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 0, 10, 0), VerticalAlignment = VerticalAlignment.Center });
            foreach (Border b in badges) { b.Margin = new Thickness(0, 0, 6, 0); title.Children.Add(b); }
            head.Children.Add(title);
            var right = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            if (key != null)
            {
                right.Children.Add(new TextBlock { Text = L.T("Tecla", "Key"), Foreground = (Brush)w.FindResource("Muted"), FontSize = 12, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0) });
                key.Margin = new Thickness(0, 0, 14, 0);
                right.Children.Add(key);
            }
            right.Children.Add(sw);
            Grid.SetColumn(right, 1);
            head.Children.Add(right);
            body.Children.Add(head);
            var t = new TextBlock { Text = text, Margin = new Thickness(0, 8, 0, 0) };
            t.Style = (Style)w.FindResource("Note");
            body.Children.Add(t);
            settingsBody.Children.Add(new Border
            {
                Child = body, CornerRadius = new CornerRadius(12), Padding = new Thickness(18, 11, 16, 10), Margin = new Thickness(0, 4, 0, 7),
                Background = new SolidColorBrush(Color.FromArgb(0x22, 0xFF, 0xFF, 0xFF)), BorderThickness = new Thickness(1),
                BorderBrush = (Brush)w.FindResource("Line")
            });
            return body;
        }

        void Muted(Panel into, string text)
        {
            var t = new TextBlock { Text = text, FontSize = 12, Margin = new Thickness(0, 4, 0, 0), TextWrapping = TextWrapping.Wrap, Foreground = (Brush)w.FindResource("Muted") };
            into.Children.Add(t);
        }

        void PickKey(string who, Key k)
        {
            if (!ModsIdle()) return;
            string mods = Game.ModsDir;
            string name = ViceX.KeyName(k);
            bool vOn = s.Get("ViceX", "0") == "1";
            string kKey = ViceX.KeroseneKey(mods);
            string vKey = ViceX.OpenKeys[ViceX.GetIndex(mods, "menu.open_key", ViceX.DefaultKey, ViceX.OpenKeys.Length)];
            string allowed = who == "vicex" ? "F4, F11, Insert, Home" : "F1-F4, F11, F12, Home, End, Page Up/Down, Delete, Num * / - +, Scroll Lock, Pause";
            if (k == Key.LeftCtrl || k == Key.RightCtrl || k == Key.LeftShift || k == Key.RightShift || k == Key.LeftAlt || k == Key.RightAlt) name = null;
            if (name == null || (who == "vicex" && Array.IndexOf(ViceX.OpenKeys, name) < 0) || (who == "kerosene" && name == "Insert"))
            {
                Message(L.T("Esa tecla no se puede usar", "That key cannot be used"),
                        L.T("Este menú solo acepta estas teclas (las letras, números y combinaciones las usa el juego): ", "This menu only takes these keys (letters, digits and combinations are the game's): ") + allowed + ".");
                return;
            }
            string taken = ViceX.KeyTaken(name, who, kKey, ViceX.KeroseneOthers(mods), vKey, s.ModMenu, vOn);
            if (name == "Insert" && (Homestead.On(s) || UserMods.Active(mods, true))) taken = L.T("ViceHook (recargar)", "ViceHook (reload)");
            if (taken != null && !(who == "kerosene" && name == kKey) && !(who == "vicex" && name == vKey))
            {
                Message(L.T("Esa tecla ya está en uso", "That key is already in use"), name + L.T(" la usa ", " is used by ") + taken + L.T(". Elige otra: ", ". Choose another: ") + allowed + ".");
                return;
            }
            try
            {
                if (who == "kerosene") ViceX.SetKeroseneKey(mods, name);
                else ViceX.SetIndex(mods, "menu.open_key", Array.IndexOf(ViceX.OpenKeys, name));
                ShowSummary();
            }
            catch (Exception e) { Message(L.T("No se pudo cambiar la tecla", "The key could not be changed"), e.Message); }
            BuildSettingsLater();
        }

        // ---- turning ViceX on ----

        string TwoMenusWarning()
        {
            return L.T("\n\n⚠ Con los dos mod menus activados a la vez (Kerosene y ViceX) es aún más experimental: los dos tocan el juego al mismo tiempo y pueden chocar, dar fallos o cerrar el juego. Si algo va mal, deja solo uno.",
                       "\n\n⚠ With both mod menus on at once (Kerosene and ViceX) it is even more experimental: both change the game at the same time and may clash, fail or close the game. If something goes wrong, keep only one.");
        }

        void AskViceXOn(Action yes, Action no)
        {
            string text = L.T("ViceX es un trainer de la comunidad (de Draco), en pruebas:\n\n• Algunas opciones aún no se han probado en el juego y una que falle puede congelarlo.\n• \"Make it mine\" y el perfil criminal cambian tu partida: el launcher guarda una copia de tus partidas al jugar.\n• Solo modo historia.\n• Se descarga de git.gtahub.st/Draco/ViceX-Larp (su única descarga oficial) y se comprueba con su SHA-256.",
                              "ViceX is a community trainer (by Draco), in testing:\n\n• Some options have not been tried in the game yet and one that fails can freeze it.\n• \"Make it mine\" and the criminal profile change your save: the launcher backs up your saves when you play.\n• Story mode only.\n• It is downloaded from git.gtahub.st/Draco/ViceX-Larp (its one official download) and checked against its SHA-256.")
                        + (s.ModMenu ? TwoMenusWarning() : "");
            Ask(L.T("¿Activar ViceX?", "Turn on ViceX?"), text, L.T("Activar", "Turn on"), L.T("No activar", "Don't turn on"),
                () =>
                {
                    if (ViceX.Installed(Game.ModsDir)) { yes(); return; }
                    CheckViceX(yes, no);
                }, no);
            dialogEscNothing = false;
        }

        /// Looks for ViceX's newest release; offers it (or installs it when `then` is given: turning it on).
        void CheckViceX(Action then, Action failed = null)
        {
            if (!ModsIdle() || !ViceX.Writable) { if (failed != null) failed(); return; }
            string larp = Game.LarpDir, mods = Game.ModsDir;
            versionBusy = true;
            Task.Run(() => ViceX.Latest()).ContinueWith(t => w.Dispatcher.BeginInvoke(new Action(() =>
            {
                versionBusy = false;
                if (!ModsIdle()) return;
                if (t.IsFaulted || t.Result == null)
                {
                    Message("ViceX", L.T("No se pudo consultar su página: ", "Its page could not be read: ") + (t.IsFaulted ? t.Exception.GetBaseException().Message : L.T("no hay versiones.", "no releases.")));
                    if (failed != null) failed();
                    return;
                }
                ViceX.Offer offer = t.Result;
                if (then == null && !ViceX.Newer(offer, mods)) { Message("ViceX", L.T("Ya tienes la última versión (", "You have the latest version (") + offer.Tag + ")."); return; }
                InstallViceX(offer, larp, then ?? (() => BuildSettingsLater()), failed);
            })));
        }

        void InstallViceX(ViceX.Offer offer, string larp, Action done, Action failed)
        {
            if (!ModsIdle()) { if (failed != null) failed(); return; }
            versionBusy = true;
            larpStop = new CancellationTokenSource();
            CancellationTokenSource stop = larpStop;
            ShowProgress(L.T("Instalando ViceX ", "Installing ViceX ") + offer.Tag, L.T("Descargando ViceX…", "Downloading ViceX…"),
                         L.T("Se comprueba con su SHA-256. Tus ajustes de ViceX se conservan.", "It is checked against its SHA-256. Your ViceX settings are kept."), offer.Zip.ZipSize);
            Task.Factory.StartNew(() => ViceX.Install(offer, larp, stop.Token, n => w.Dispatcher.BeginInvoke(new Action(() => SetProgress(n >= 100 ? 99 : n)))))
                .ContinueWith(t => w.Dispatcher.BeginInvoke(new Action(() =>
                {
                    versionBusy = false;
                    larpStop = null;
                    HideProgress();
                    bool cancelled = stop.IsCancellationRequested;
                    stop.Dispose();
                    if (cancelled || t.IsFaulted)
                    {
                        if (t.IsFaulted) Message(L.T("No se pudo instalar ViceX", "ViceX could not be installed"), t.Exception.GetBaseException().Message);
                        if (failed != null) failed();
                        return;
                    }
                    done();
                })));
        }

        /// PLAY with ViceX on: a newer ViceX is offered first (5 s at most), then the game.
        async void CheckViceXAndPlay()
        {
            if (s.Get("ViceX", "0") != "1" || !ViceX.Writable || LegacyMods.UnknownPair(Game.ModsDir, "vicex.dll")) { Launch(); return; }
            // On, but this larp has no ViceX yet (another larp version: each keeps its own mods): it is fetched first.
            if (!ViceX.Installed(Game.ModsDir)) { CheckViceX(() => Launch(), () => Launch()); return; }
            if (s.Get("ModMenuAutoUpdates", "1") == "0") { Launch(); return; }
            if (!VersionIdle()) return;
            string larp = Game.LarpDir, mods = Game.ModsDir;
            versionBusy = true;
            ViceX.Offer offer = null;
            try
            {
                Task<ViceX.Offer> check = Task.Run(() => ViceX.Latest());
                if (await Task.WhenAny(check, Task.Delay(5000)) == check && !check.IsFaulted) offer = check.Result;
                else { Task late = check.ContinueWith(t => { if (t.IsFaulted) t.Exception.Handle(e => true); }); }
            }
            catch (Exception) { }
            finally { versionBusy = false; }
            if (!w.IsVisible || !VersionIdle() || !Game.SamePath(larp, Game.LarpDir)) return;
            if (!ViceX.Newer(offer, mods) || s.Get("ViceXSkip", "") == offer.Tag) { Launch(); return; }
            Ask(L.T("Hay una versión nueva de ViceX", "A new version of ViceX is out"),
                string.Format(L.T("ViceX {0} está en su página oficial. Se descarga, se comprueba con su SHA-256 y se instala conservando tus ajustes de ViceX.", "ViceX {0} is on its official page. It is downloaded, checked against its SHA-256 and installed keeping your ViceX settings."), offer.Tag),
                L.T("Actualizar y jugar", "Update and play"), L.T("Jugar sin actualizar", "Play without updating"),
                () => InstallViceX(offer, larp, () => Launch(), null),
                () => { if (dialogCheck.IsChecked == true) { s.Set("ViceXSkip", offer.Tag); SaveQuietly(); } Launch(); });
            dialogCheck.Content = L.T("No volver a preguntar por esta versión", "Don't ask again for this version");
            dialogCheck.Visibility = Visibility.Visible;
        }
    }
}
