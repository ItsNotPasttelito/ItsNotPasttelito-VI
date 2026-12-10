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
        internal static bool Writable { get { return !LarpVersions.Active.StartsWith("custom:"); } }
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
            string mods = Path.Combine(larp, "mods"), dir = Folder(mods);
            LarpVersions.PlainPath(larp);
            Directory.CreateDirectory(dir);
            LarpVersions.PlainTree(dir);
            if (Game.AnyGameRunning()) throw new IOException(L.T("El juego está abierto.", "The game is open."));
            bool fresh = !File.Exists(Path.Combine(dir, "settings.ini"));
            // Each file of the package over the old one (through a temporary beside it); the player's files stay.
            string src = Path.Combine(x, "vicex");
            foreach (string f in Directory.GetFiles(src, "*", SearchOption.AllDirectories))
            {
                string rel = f.Substring(src.Length + 1);
                string to = Path.Combine(dir, rel);
                if ((rel.Equals("settings.ini", StringComparison.OrdinalIgnoreCase) || rel.Equals("vicex.log", StringComparison.OrdinalIgnoreCase)) && File.Exists(to)) continue;
                Directory.CreateDirectory(Path.GetDirectoryName(to));
                File.Copy(f, to + ".new", true);
                if (File.Exists(to)) File.Replace(to + ".new", to, null); else File.Move(to + ".new", to);
            }
            File.Copy(Path.Combine(x, "vicex.dll"), Path.Combine(dir, KeptLoader), true);
            // The first time: keys that clash with nothing (ViceX's F5 is larp's on-foot key).
            if (fresh) File.WriteAllText(Path.Combine(dir, "settings.ini"),
                "# ViceX settings. You can edit this file while the game is closed.\nmenu.open_key=" + DefaultKey + "\nmenu.pad_open=" + DefaultPad + "\n", new UTF8Encoding(false));
            File.WriteAllText(Path.Combine(dir, Stamp), tag);
            // On already: the new loader at the top too.
            if (File.Exists(Path.Combine(mods, "vicex.dll"))) File.Copy(Path.Combine(dir, KeptLoader), Path.Combine(mods, "vicex.dll"), true);
        }

        /// Before each start: what larp\mods holds matches the switches. ViceX on: its loader at the top. Kerosene
        /// off with ViceX on: ViceHook (which loads Kerosene) set aside as ViceHook.dll.off. Never in a custom larp.
        internal static void Sync(Settings s)
        {
            if (!Writable) return;
            string mods = Game.ModsDir;
            if (!Directory.Exists(mods)) return;
            LarpVersions.PlainPath(mods);
            bool vicex = s.Get("ViceX", "0") == "1" && Installed(mods);
            string top = Path.Combine(mods, "vicex.dll"), kept = Path.Combine(Folder(mods), KeptLoader);
            if (vicex)
            {
                if (!File.Exists(top) || Updater.Sha256Of(top) != Updater.Sha256Of(kept)) File.Copy(kept, top, true);
            }
            else if (File.Exists(top) && File.Exists(kept) && Updater.Sha256Of(top) == Updater.Sha256Of(kept)) File.Delete(top);

            string hook = Path.Combine(mods, "ViceHook.dll"), aside = hook + ".off";
            bool kerosene = s.ModMenu;
            if (kerosene || !vicex)
            {
                // Back in place (and a stale copy beside a newer one, from a menu update, cleared).
                if (File.Exists(aside)) { if (File.Exists(hook)) File.Delete(aside); else File.Move(aside, hook); }
            }
            else if (File.Exists(hook))
            {
                if (File.Exists(aside)) File.Delete(aside);
                File.Move(hook, aside);
            }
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
                foreach (string l in File.ReadAllLines(file))
                {
                    Match m = Regex.Match(l, @"^\s*" + Regex.Escape(key) + @"\s*=\s*(.*?)\s*$");
                    if (m.Success) return m.Groups[1].Value;
                }
            }
            catch (Exception) { }
            return null;
        }

        /// One key=value line changed (or added), the rest of the file as it was.
        internal static void WriteIni(string file, string key, string value, string sep)
        {
            if (Game.AnyGameRunning()) throw new IOException(L.T("Cierra el juego primero: el menú guarda sus ajustes al cerrarse.", "Close the game first: the menu saves its settings as it closes."));
            Directory.CreateDirectory(Path.GetDirectoryName(file));
            LarpVersions.PlainPath(Path.GetDirectoryName(file));
            var lines = File.Exists(file) ? File.ReadAllLines(file).ToList() : new List<string>();
            int at = lines.FindIndex(l => Regex.IsMatch(l, @"^\s*" + Regex.Escape(key) + @"\s*="));
            if (at >= 0) lines[at] = key + sep + value; else lines.Add(key + sep + value);
            File.WriteAllLines(file + ".new", lines, new UTF8Encoding(false));
            if (File.Exists(file)) File.Replace(file + ".new", file, null); else File.Move(file + ".new", file);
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

        // ---- the Mod menu tab: one card per menu (name, state, key, switch), then updates and credits ----

        void ModMenuTab()
        {
            string mods = Game.ModsDir;
            bool can = ViceX.Writable;
            Header(L.T("Mod menus (experimental)", "Mod menus (experimental)"));
            Note(L.T("Trucos para el modo historia. Apagados no se carga nada y el juego va igual que siempre. Puedes usar uno o los dos (los dos a la vez es más experimental).",
                     "Cheats for story mode. Off, nothing is loaded and the game runs as always. You can use one or both (both at once is more experimental)."), null);
            ProfileModNote();
            // Not greyed: the switch must stay usable to turn the menu off. Only said.
            if (!LarpOptions.Active.HasEnv("LARP_NO_MODS"))
                Note(string.Format(L.T("Aviso: larp {0} no tiene el interruptor de mods del launcher; puede que el mod menu no se pueda apagar con esta versión.",
                                       "Note: larp {0} has no launcher mods switch; the mod menu may not turn off with this version."), Game.LarpVersion), null).Foreground = new SolidColorBrush(Orange);

            // Kerosene.
            CheckBox kSwitch = null;
            kSwitch = Toggle(s.ModMenu, v =>
            {
                if (!v) { s.ModMenu = false; SaveQuietly(); ShowSummary(); return; }
                if (s.ModMenu) return;
                AskModMenuOn(() => { s.ModMenu = true; s.ModMenuPlayNotice = true; SaveQuietly(); ShowSummary(); },
                             () => { kSwitch.IsChecked = false; });
            });
            Button kBox = KeyBox(ViceX.KeroseneKey(mods), k => PickKey("kerosene", k));
            kBox.IsEnabled = can && Game.HasModMenu;
            StackPanel kBody = MenuCard("Kerosene", Game.HasModMenu
                    ? new[] { Badge(L.T("Recomendado", "Recommended"), Green), Badge(L.T("Incluido", "Included"), Color.FromRgb(0x5B, 0xB8, 0xFF)) }
                    : new[] { Badge(L.T("No está", "Missing"), Orange) },
                L.T("Armas, vehículos, personaje, teletransporte, noclip, clima y más. El menú está en inglés.", "Weapons, vehicles, character, teleport, noclip, weather and more. The menu is in English."),
                kBox, kSwitch);
            Muted(kBody, Game.HasModMenu
                ? L.T("Mando: RB + cruceta izquierda  ·  F11: noclip", "Pad: RB + d-pad left  ·  F11: noclip")
                : L.T("Esta instalación no trae el mod menu (falta larp\\mods\\ViceHook.dll o plugins\\Kerosene.asi). Activado o no, no se carga nada.",
                      "This install has no mod menu (larp\\mods\\ViceHook.dll or plugins\\Kerosene.asi is missing). On or off, nothing is loaded."));
            if (Game.HasModMenu) KeroseneTools(kBody, can);

            // ViceX.
            string tag = ViceX.InstalledTag(mods);
            bool installed = ViceX.Installed(mods);
            CheckBox vSwitch = null;
            vSwitch = Toggle(s.Get("ViceX", "0") == "1" && can, v =>
            {
                if (!v) { s.Set("ViceX", "0"); SaveQuietly(); ShowSummary(); BuildSettingsLater(); return; }
                if (s.Get("ViceX", "0") == "1") return;
                AskViceXOn(() => { s.Set("ViceX", "1"); SaveQuietly(); ShowSummary(); BuildSettingsLater(); }, () => { vSwitch.IsChecked = false; });
            });
            vSwitch.IsEnabled = can;
            Button vBox = KeyBox(ViceX.OpenKeys[ViceX.GetIndex(mods, "menu.open_key", ViceX.DefaultKey, ViceX.OpenKeys.Length)], k => PickKey("vicex", k));
            vBox.IsEnabled = can && installed;
            Border vBadge = !can ? Badge(L.T("No con versión personalizada", "Not with a custom version"), Orange)
                          : installed ? Badge(L.T("Instalado ", "Installed ") + (tag.Length > 0 ? tag : "?"), Green)
                          : Badge(L.T("Se descarga al activarlo", "Downloaded when turned on"), Color.FromRgb(0xB9, 0xA6, 0xE8));
            StackPanel vBody = MenuCard("ViceX", new[] { vBadge },
                L.T("Otro trainer, de Draco, con más de 180 opciones. Se maneja con el teclado numérico: 8/2 mover, 4/6 cambiar, 5 elegir, 0 atrás.",
                    "Another trainer, by Draco, with 180+ options. Use the number pad: 8/2 move, 4/6 change, 5 select, 0 back."),
                vBox, vSwitch);
            if (!can) Muted(vBody, L.T("El launcher no escribe en una versión personalizada de larp, así que ahí no se puede usar.", "The launcher does not write to a custom larp version, so it cannot be used there."));
            else if (!installed && s.Get("ViceX", "0") == "1") Muted(vBody, L.T("Esta versión de larp aún no lo tiene: se descarga al pulsar Jugar.", "This larp version does not have it yet: it is downloaded when you press Play."));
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
                    rb.Checked += (x, e) => { try { ViceX.SetIndex(mods, "menu.pad_open", value); } catch (Exception ex) { Message("ViceX", ex.Message); } };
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

            Note(L.T("Para cambiar la tecla de un menú, pulsa su cuadro y luego la tecla nueva. Solo valen F1-F4, F11, F12, Inicio, Fin, Insert y similares: las letras las usa el juego y estos menús no admiten combinaciones.",
                     "To change a menu's key, click its box, then the new key. Only F1-F4, F11, F12, Home, End, Insert and the like work: letters are the game's and these menus take no combinations."), null);

            Header(L.T("Actualizaciones", "Updates"));
            Switch(L.T("Buscar actualizaciones de los mod menus al jugar", "Check for mod menu updates on play"),
                   L.T("Kerosene y ViceX desde sus páginas oficiales (y ViceHook desde la nuestra). Siempre pregunta antes de instalar y conserva tus ajustes; si un Kerosene nuevo no arranca, vuelve solo al anterior.",
                       "Kerosene and ViceX from their official pages (and ViceHook from ours). It always asks before installing and keeps your settings; if a new Kerosene does not start, the previous one comes back by itself."),
                   s.Get("ModMenuAutoUpdates", "1") == "1", v => { s.Set("ModMenuAutoUpdates", v ? "1" : "0"); SaveQuietly(); });

            Header(L.T("Créditos y archivos", "Credits and files"));
            Note(L.T("Kerosene (ACDevkit/Kerosene, MIT): el de sus versiones oficiales, comprobado con su SHA-256. ViceHook (0x000NULL/vicehook, MIT): compilado por nosotros desde su código, para que cargue el menú desde larp\\mods\\plugins. Sus ajustes y su registro (ViceHook.log) quedan en larp\\mods del launcher.",
                     "Kerosene (ACDevkit/Kerosene, MIT): from its official releases, checked against its SHA-256. ViceHook (0x000NULL/vicehook, MIT): built by us from its source, so it loads the menu from larp\\mods\\plugins. Their settings and log (ViceHook.log) stay in the launcher's larp\\mods."), null);
            Note(L.T("ViceX (Draco, git.gtahub.st/Draco/ViceX-Larp) es de su autor, todos los derechos reservados: el launcher solo lo descarga de su página por ti y lo comprueba con su SHA-256. Sus ajustes y registro (vicex.log) quedan en larp\\mods\\vicex.",
                     "ViceX (Draco, git.gtahub.st/Draco/ViceX-Larp) belongs to its author, all rights reserved: the launcher only downloads it from its page for you and checks it against its SHA-256. Its settings and log (vicex.log) stay in larp\\mods\\vicex."), null);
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
            right.Children.Add(new TextBlock { Text = L.T("Tecla", "Key"), Foreground = (Brush)w.FindResource("Muted"), FontSize = 12, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0) });
            key.Margin = new Thickness(0, 0, 14, 0);
            right.Children.Add(key);
            right.Children.Add(sw);
            Grid.SetColumn(right, 1);
            head.Children.Add(right);
            body.Children.Add(head);
            var t = new TextBlock { Text = text, Margin = new Thickness(0, 8, 0, 0) };
            t.Style = (Style)w.FindResource("Note");
            body.Children.Add(t);
            settingsBody.Children.Add(new Border
            {
                Child = body, CornerRadius = new CornerRadius(12), Padding = new Thickness(18, 14, 16, 12), Margin = new Thickness(0, 6, 0, 10),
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
            if (!ViceX.Writable || !VersionIdle()) { if (failed != null) failed(); return; }
            string larp = Game.LarpDir, mods = Game.ModsDir;
            versionBusy = true;
            Task.Run(() => ViceX.Latest()).ContinueWith(t => w.Dispatcher.BeginInvoke(new Action(() =>
            {
                versionBusy = false;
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
            if (!VersionIdle()) { if (failed != null) failed(); return; }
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
            if (s.Get("ViceX", "0") != "1" || !ViceX.Writable) { Launch(); return; }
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
