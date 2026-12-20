// ItsNotPasttelito VI - Settings > Folders and help > "Start over": the game's settings back to larp's
// own (what larp's package starts with: options.ini and launch.ps1), and clearing the launcher's data, the
// saves kept or not. Only ever inside <home> (%LOCALAPPDATA%\ItsNotPasttelito or PASTTELITO_HOME): never the
// launcher's folder, the game, larp's folders or anything through a link. What could matter to the player
// (settings, saves, their backups) goes to the Recycle Bin; what can be made or downloaded again
// (shader cache, logs, downloaded larp versions) is deleted.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows;
using Microsoft.VisualBasic.FileIO;

namespace Pasttelito
{
    internal static class DataReset
    {
        /// larp's own start: frame_rate 60 and stream_budget default (options.ini), no --console (Series X,
        /// or what F10 chose), no intro (launch.ps1 without -Intro), the display mode larp keeps (F10), and
        /// none of larp's extra options. The launcher's own (language, look, mod menu, versions) stay.
        internal static void LarpDefaults(Settings s)
        {
            s.Console = "series-x";
            s.FrameRate = 60;
            s.StreamBudget = 0;
            s.Intro = false;
            s.Fullscreen = Engines.Active == Engines.Vodka;   // (off, Vodka is told to open in a window: its own is the full screen)
            s.RemovePrefix("LarpFlag.");
            s.RemovePrefix("Vk.");
            s.Remove("VodkaInt8");
            s.Remove("LarpDefaultsFor");
        }

        /// The settings F10 saves (resolution, upscaler, frame gen...): data\<title>\settings.ini, to the Recycle Bin.
        /// Every profile's (larp's defaults are for all), and the data folder of before profiles if it is there.
        internal static int ClearGameMenuSettings()
        {
            int n = 0;
            Profiles.Revision++;
            var places = new List<string> { Path.Combine(Game.LarpHome, "data") };
            string root = Profiles.Root;
            if (Directory.Exists(root) && !Linked(root))
                for (int i = 1; i <= 5; i++)
                {
                    string dir = Path.Combine(root, i.ToString());
                    if (Directory.Exists(dir) && !Linked(dir)) places.Add(Path.Combine(dir, "data"));
                }
            foreach (string data in places)
            {
                if (!Directory.Exists(data) || Linked(data)) continue;
                foreach (string title in Directory.GetDirectories(data))
                {
                    if (Linked(title)) continue;
                    // Every engine's (Engines.Handover keeps each one's as settings.<engine>.ini).
                    foreach (string f in Directory.GetFiles(title, "settings*.ini"))
                    {
                        if (!System.Text.RegularExpressions.Regex.IsMatch(Path.GetFileName(f), @"^settings(\.(larp|vodka|c[0-9]{1,4}))?\.ini$") || Linked(f)) continue;
                        Recycle(f, false);
                        n++;
                    }
                }
            }
            return n;
        }

        internal sealed class Report
        {
            internal List<string> Recycled = new List<string>(), Deleted = new List<string>(), Kept = new List<string>(), Failed = new List<string>();
        }

        static readonly string[] SaveParts = { "saves", "storage", "save-backups", "saves.replaced", "storage.replaced" };

        /// Clears <home>: everything of the launcher's, the saves (data\<title>\saves, storage,
        /// save-backups) and their backups (copias-partidas, the old VIctory folder) kept unless `saves`; the
        /// same for every profile (profiles\<n>\data and copias-partidas, with its profile.ini and avatar).
        internal static Report Wipe(bool saves)
        {
            if (Game.AnyGameRunning()) throw new IOException(L.T("El juego está abierto.", "The game is open."));
            string home = Path.GetFullPath(Settings.Home).TrimEnd('\\');
            if (home.Length <= 3 || !Directory.Exists(home)) throw new IOException(L.T("No hay datos que borrar.", "There is no data to clear."));
            if (Linked(home)) throw new IOException(L.T("La carpeta de datos es un enlace: no se toca.", "The data folder is a link: it is not touched."));
            // Never a folder that holds the launcher, the game, or another program's data.
            foreach (string other in new[] { Game.LauncherDir, Game.VictoryNvidiaHome, Game.LarpDefaultHome, LarpVersions.Bundled })
                if (!string.IsNullOrEmpty(other) && (Game.IsInside(other, home) || Game.IsInside(home, other)))
                    throw new IOException(L.T("La carpeta de datos contiene o está dentro de otra carpeta: no se toca. ", "The data folder holds or is inside another folder: it is not touched. ") + other);

            // (Nor the game or a version of the player's own, wherever they are.)
            if (File.Exists(Settings.FilePath)) File.ReadAllText(Settings.FilePath);   // (unreadable: nothing is cleared, as where the game is would not be known)
            Settings now = Settings.Load();
            foreach (string other in new[] { now.GameDir }.Concat(now.Keys.Where(k => k.StartsWith("LarpCustom.", StringComparison.OrdinalIgnoreCase)).Select(k => now.RawGet(k, ""))))
                if (!string.IsNullOrEmpty(other) && Path.IsPathRooted(other) && (Game.IsInside(other, home) || Game.IsInside(home, other)))
                    throw new IOException(L.T("La carpeta de datos contiene o está dentro de otra carpeta: no se toca. ", "The data folder holds or is inside another folder: it is not touched. ") + other);
            // A restore cut short has the player's saves under another name: back in their place first.
            foreach (string data in new[] { Path.Combine(home, "larp", "data") }.Concat(Enumerable.Range(1, 5).Select(i => Path.Combine(home, "profiles", i.ToString(), "data"))).Where(Directory.Exists))
            {
                try { LarpVersions.PlainPath(data); } catch (IOException) { continue; }   // (through a link: left as it is below)
                SaveTools.Recover(data);
                if (!saves && SaveTools.Pending(data))
                    throw new IOException(L.T("Una restauración de partidas quedó a medias y no se pudo recuperar: no se borra nada. ", "A restore of saves was cut short and could not be put back: nothing is cleared. ") + data);
            }

            // Saves kept: so are the profiles, so the "set up your profile" screen is not asked again, and the
            // one in use stays in use (the rest of settings.ini goes, as newly installed).
            var carried = new Dictionary<string, string>();
            if (!saves)
            {
                Settings before = Settings.Load();
                foreach (string k in new[] { "ProfileSetupDone", "Profile" })
                    if (before.RawHas(k)) carried[k] = before.RawGet(k, "");
            }
            var r = new Report();
            foreach (string entry in Directory.GetFileSystemEntries(home))
            {
                string name = Path.GetFileName(entry);
                if (Linked(entry)) { r.Kept.Add(entry + " (link)"); continue; }
                if (name.Equals("larp", StringComparison.OrdinalIgnoreCase) && Directory.Exists(entry)) { WipeLarp(entry, saves, r); continue; }
                if (name.Equals("profiles", StringComparison.OrdinalIgnoreCase) && Directory.Exists(entry) && !saves) { WipeProfiles(entry, r); continue; }
                bool keep = !saves && (name.Equals("copias-partidas", StringComparison.OrdinalIgnoreCase) || name.Equals("victory", StringComparison.OrdinalIgnoreCase)
                                       || name.Equals("partidas-de-perfiles-eliminados", StringComparison.OrdinalIgnoreCase));
                if (keep) { r.Kept.Add(entry); continue; }
                bool rebuildable = name.Equals("larp-versions", StringComparison.OrdinalIgnoreCase) || name.Equals("engines", StringComparison.OrdinalIgnoreCase) || name.Equals("logs", StringComparison.OrdinalIgnoreCase);
                if (rebuildable && !KeepMods(entry, r)) { r.Kept.Add(entry); continue; }
                Remove(entry, !rebuildable, r);
            }
            if (carried.Count > 0 && !File.Exists(Settings.FilePath) && Directory.Exists(Profiles.Root))
            {
                try
                {
                    Settings after = Settings.Load();
                    foreach (var kv in carried) after.RawSet(kv.Key, kv.Value);
                    after.Save();
                    r.Kept.Add(Settings.FilePath + " (" + string.Join(", ", carried.Keys.ToArray()) + ")");
                }
                catch (Exception e) { r.Failed.Add(Settings.FilePath + ": " + e.Message); }
            }
            return r;
        }

        /// The versions' mods folders go to the Recycle Bin before the engines are deleted (mods the player added, or their
        /// settings left after removing one, are not downloaded again). False: one could not, so its engine stays.
        static bool KeepMods(string dir, Report r)
        {
            try
            {
                if (!Directory.Exists(dir) || HasLinkInside(dir)) return true;   // (with a link inside, Remove leaves it)
                // The keys the player chose for Vodka are settings too.
                string keys = Path.Combine(dir, "vodka", "bindings.ini");
                if (File.Exists(keys)) { Remove(keys, true, r); if (File.Exists(keys)) return false; }
                foreach (string mods in Directory.GetDirectories(dir, "mods", System.IO.SearchOption.AllDirectories).OrderBy(d => d.Length).ToList())
                {
                    if (!Directory.Exists(mods)) continue;   // (went with one above)
                    Remove(mods, true, r);
                    if (Directory.Exists(mods)) return false;
                }
                return true;
            }
            catch (Exception e) { r.Failed.Add(dir + ": " + e.Message); return false; }
        }

        internal static void WipeLarp(string larp, bool saves, Report r)
        {
            foreach (string entry in Directory.GetFileSystemEntries(larp))
            {
                string name = Path.GetFileName(entry);
                if (Linked(entry)) { r.Kept.Add(entry + " (link)"); continue; }
                bool backups = name.Equals("save-backups", StringComparison.OrdinalIgnoreCase);
                if (DataFolder(entry) && !saves) { WipeData(entry, r); continue; }
                if (backups && !saves) { r.Kept.Add(entry); continue; }
                // cache and logs: made again; data (with the saves): to the Recycle Bin.
                Remove(entry, backups || DataFolder(entry), r);
            }
        }

        /// data, and data-online and the like: another way of playing, with saves of its own.
        static bool DataFolder(string path)
        {
            string name = Path.GetFileName(path);
            return Directory.Exists(path) && (name.Equals("data", StringComparison.OrdinalIgnoreCase) || name.StartsWith("data-", StringComparison.OrdinalIgnoreCase));
        }

        /// Everything in a data folder but the saves (data\<title>\saves, storage, save-backups).
        static void WipeData(string data, Report r)
        {
            foreach (string d in Directory.GetFileSystemEntries(data))
            {
                if (Linked(d)) { r.Kept.Add(d + " (link)"); continue; }
                if (!Directory.Exists(d)) { Remove(d, true, r); continue; }
                foreach (string part in Directory.GetFileSystemEntries(d))
                {
                    if (Linked(part)) { r.Kept.Add(part + " (link)"); continue; }
                    if (SaveParts.Any(p => Path.GetFileName(part).Equals(p, StringComparison.OrdinalIgnoreCase))) r.Kept.Add(part);
                    else Remove(part, true, r);
                }
            }
        }

        /// The saves kept: each profile keeps who it is (profile.ini, avatar.png), its saves (data, as WipeData)
        /// and its backups (copias-partidas); the rest of it to the Recycle Bin. (With the saves: `profiles`
        /// goes whole to the Recycle Bin, as larp\data does.)
        internal static void WipeProfiles(string root, Report r)
        {
            foreach (string entry in Directory.GetFileSystemEntries(root))
            {
                if (Linked(entry)) { r.Kept.Add(entry + " (link)"); continue; }
                // (.migrating: a migration under way goes on at the next start.)
                if (!Directory.Exists(entry)) { r.Kept.Add(entry); continue; }
                foreach (string part in Directory.GetFileSystemEntries(entry))
                {
                    string name = Path.GetFileName(part);
                    if (Linked(part)) { r.Kept.Add(part + " (link)"); continue; }
                    if (DataFolder(part)) { WipeData(part, r); continue; }
                    if (name.Equals("profile.ini", StringComparison.OrdinalIgnoreCase) || name.Equals("avatar.png", StringComparison.OrdinalIgnoreCase)
                        || name.Equals("copias-partidas", StringComparison.OrdinalIgnoreCase) || name.Equals("save-backups", StringComparison.OrdinalIgnoreCase)) { r.Kept.Add(part); continue; }
                    Remove(part, true, r);
                }
            }
        }

        static void Remove(string path, bool recycle, Report r)
        {
            try
            {
                bool folder = Directory.Exists(path);
                if (folder && HasLinkInside(path)) { r.Kept.Add(path + " (a link inside)"); return; }
                if (recycle) { Recycle(path, folder); r.Recycled.Add(path); }
                else
                {
                    if (folder) Directory.Delete(path, true); else File.Delete(path);
                    r.Deleted.Add(path);
                }
            }
            catch (Exception e) { r.Failed.Add(path + ": " + e.Message); }
        }

        static void Recycle(string path, bool folder)
        {
            if (folder) FileSystem.DeleteDirectory(path, UIOption.OnlyErrorDialogs, RecycleOption.SendToRecycleBin);
            else FileSystem.DeleteFile(path, UIOption.OnlyErrorDialogs, RecycleOption.SendToRecycleBin);
        }

        static bool Linked(string path)
        {
            try { return (File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0; }
            catch (Exception) { return true; }
        }

        static bool HasLinkInside(string dir)
        {
            var stack = new Stack<string>();
            stack.Push(dir);
            while (stack.Count > 0)
            {
                string d = stack.Pop();
                foreach (string e in Directory.GetFileSystemEntries(d))
                {
                    if (Linked(e)) return true;
                    if (Directory.Exists(e)) stack.Push(e);
                }
            }
            return false;
        }
    }

    public sealed partial class Ui
    {
        void AskLarpDefaults()
        {
            if (!CanChangeVersion()) return;
            Ask(L.T("¿Restablecer los ajustes del juego?", "Reset the game's settings?"),
                L.T("Los ajustes del juego vuelven a como los trae el motor: Series X (o la consola elegida en F10), 60 FPS, presupuesto de texturas del juego, sin vídeo de introducción, el modo de pantalla guardado, y sin opciones extra.\n\n" +
                    "Tus partidas, el idioma, el aspecto del launcher, el mod menu y tus versiones instaladas no cambian.",
                    "The game's settings go back to the engine's own: Series X (or the console chosen in F10), 60 FPS, the game's texture budget, no intro video, the display mode the engine keeps, and no extra options.\n\n" +
                    "Your saves, the language, the launcher's look, the mod menu and your installed versions do not change."),
                L.T("Restablecer", "Reset"), L.T("Cancelar", "Cancel"),
                () =>
                {
                    bool menu = dialogCheck.IsChecked == true;
                    if (!CanChangeVersion()) return;   // (the game was opened while the question was up)
                    try { if (!menu && s.Console == "series-x") ProConsole.Apply(s, s.Copy(), "series-x", hw, null); }   // (PS5 Pro's own F10 detail goes back to the player's)
                    catch (Exception e) { Message(L.T("No se pudieron restablecer los ajustes de F10", "F10's settings could not be reset"), e.Message); return; }
                    DataReset.LarpDefaults(s);
                    int n = 0;
                    string failed = null;
                    try { if (menu) { n = DataReset.ClearGameMenuSettings(); s.RemovePrefix("ProBefore."); } }
                    catch (Exception e) { failed = e.Message; }
                    SaveQuietly();
                    Refresh();
                    BuildSettingsLater();
                    if (failed != null) { Message(L.T("No se pudieron restablecer los ajustes de F10", "F10's settings could not be reset"), failed); return; }
                    Message(L.T("Ajustes restablecidos", "Settings reset"),
                            L.T("Los ajustes del juego son ahora los del motor.", "The game's settings are now the engine's own.")
                            + (menu ? (n > 0 ? L.T(" Los de F10 se han movido a la Papelera: el motor vuelve a los suyos al abrir el juego.", " F10's went to the Recycle Bin: the engine goes back to its own when the game opens.")
                                             : L.T(" No había ajustes de F10 guardados.", " There were no F10 settings saved.")) : ""));
                }, null);
            dialogCheck.Content = L.T("También los ajustes del menú F10 (resolución, DLSS/FSR, frame gen…) de todos tus perfiles y motores: van a la Papelera",
                                      "Also the F10 menu's settings (resolution, DLSS/FSR, frame gen…) of all your profiles and engines: to the Recycle Bin");
            dialogCheck.Visibility = Visibility.Visible;
        }

        void AskWipe()
        {
            if (!CanChangeVersion()) return;
            Ask(L.T("Borrar los datos del launcher", "Clear the launcher's data"),
                L.T("Se borra todo lo que el launcher guarda en tu PC: sus ajustes, los de F10, la caché de shaders, los registros y las versiones de larp descargadas. El launcher se reinicia como recién instalado.\n\n" +
                    "¿Qué hacemos con tus partidas guardadas?",
                    "Everything the launcher keeps on your PC is cleared: its settings, F10's, the shader cache, the logs and the downloaded larp versions. The launcher restarts as newly installed.\n\n" +
                    "What about your saves?"),
                L.T("Conservar mis partidas", "Keep my saves"), L.T("Borrar también las partidas", "Clear the saves too"),
                () => ConfirmWipe(false), () => ConfirmWipe(true));
            dialogEscNothing = true;   // Esc closes it: never "clear the saves too"
        }

        void ConfirmWipe(bool saves)
        {
            // Asked from the first question's answer: shown once that one has closed.
            w.Dispatcher.BeginInvoke(new Action(() =>
            {
                string home = Settings.Home;
                Ask(saves ? L.T("¿Borrar todo, partidas incluidas?", "Clear everything, saves included?") : L.T("¿Borrar todo menos las partidas?", "Clear everything but the saves?"),
                    (saves
                        ? L.T("Se borran también tus partidas y sus copias de seguridad. Van a la Papelera de reciclaje: puedes recuperarlas desde allí mientras no la vacíes.",
                              "Your saves and their backups are cleared too. They go to the Recycle Bin: you can get them back from there until you empty it.")
                        : L.T("Tus partidas y sus copias de seguridad se quedan tal cual.", "Your saves and their backups stay as they are."))
                    + L.T("\n\nAjustes y mods → Papelera. Caché de shaders, registros y versiones descargadas → se borran (se vuelven a crear o descargar).\nNo se toca: el juego, la carpeta del launcher ni nada fuera de ",
                          "\n\nSettings and mods → Recycle Bin. Shader cache, logs and downloaded versions → deleted (made or downloaded again).\nNot touched: the game, the launcher's folder or anything outside ") + home + "." +
                    (s.Keys.Any(k => k.StartsWith(ShaderFolder.Prefix, StringComparison.OrdinalIgnoreCase))
                        ? L.T("\nLas cachés externas se conservan y se olvidan sus rutas.", "\nExternal caches are kept and their locations forgotten.") : ""),
                    saves ? L.T("Borrar todo", "Clear everything") : L.T("Borrar datos", "Clear data"), L.T("Cancelar", "Cancel"),
                    () =>
                    {
                        if (saves && dialogCheck.IsChecked != true)
                        {
                            Message(L.T("No se ha borrado nada", "Nothing was cleared"), L.T("Marca la casilla para confirmar que también se borran tus partidas.", "Tick the box to confirm your saves are cleared too."));
                            return;
                        }
                        Wipe(saves);
                    }, null);
                if (saves)
                {
                    dialogCheck.Content = L.T("Entiendo que mis partidas guardadas también se borran", "I understand my saves are cleared too");
                    dialogCheck.Visibility = Visibility.Visible;
                }
            }));
        }

        void Wipe(bool saves)
        {
            if (!CanChangeVersion()) return;
            DataReset.Report r;
            try { StopPresence(); r = DataReset.Wipe(saves); }
            catch (Exception e) { Message(L.T("No se han borrado los datos", "The data was not cleared"), e.Message); return; }
            if (r.Failed.Count > 0)
                MessageBox.Show(L.T("Algunas cosas no se pudieron borrar (en uso o protegidas):\n\n", "Some things could not be cleared (in use or protected):\n\n")
                                + string.Join("\n", r.Failed.Take(8).ToArray()), "ItsNotPasttelito VI", MessageBoxButton.OK, MessageBoxImage.Warning);
            // Starts again as newly installed; nothing of this one is saved on the way out.
            try { Process.Start(new ProcessStartInfo(Assembly.GetEntryAssembly().Location, "--reset") { UseShellExecute = false }); }
            catch (Exception) { }
            Environment.Exit(0);
        }
    }
}
