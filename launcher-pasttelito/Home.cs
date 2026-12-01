// ItsNotPasttelito VI - our own victory folder (%LOCALAPPDATA%\ItsNotPasttelito\victory): saves,
// shaders, the F1 menu's settings, key bindings, logs, apart from VIctory-NVIDIA's
// %LOCALAPPDATA%\victory, so the two never write the same file. Only the saves are worth bringing
// over (the shaders are made again for any new victory.exe anyway, and the launcher's own settings
// are in its INI): the first time, the player is asked whether to copy them (never moved: VIctory-
// NVIDIA keeps its own); Settings has the same copy for later. NVIDIA's and AMD's downloaded files
// are only read where VIctory-NVIDIA has them (Game.FindStreamline, FindFsr).
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

namespace Pasttelito
{
    public static class OwnHome
    {
        /// Of each title's data folder, what a save is (crates\victory-gpu\src\save_share.rs PARTS)
        /// and the backups an import made; not temp, crashes.log nor import-pending (the other game's own).
        static readonly string[] SaveParts = { "saves", "storage", "save-backups" };

        /// Asked once (copied, or "Not now").
        const string Flag = "OwnFolders";

        public static volatile bool Busy;

        public static string LegacyCache { get { return Path.Combine(Game.LegacyHome, "cache"); } }
        public static string LegacyData { get { return Path.Combine(Game.LegacyHome, "data"); } }
        public static string NewData { get { return Path.Combine(Game.VictoryHome, "data"); } }

        /// VIctory-NVIDIA's saves folder has a save to copy.
        public static bool HasOldSaves()
        {
            try
            {
                if (!Directory.Exists(LegacyData) || Game.SamePath(LegacyData, NewData)) return false;
                foreach (string title in Directory.GetDirectories(LegacyData))
                    if (Directory.Exists(Path.Combine(title, "saves"))) return true;
            }
            catch (Exception) { }
            return false;
        }

        /// The first start of this version: our own folders from now on (an INI naming the old
        /// default ones: ours too; a folder the player chose stays). True: ask about the saves.
        public static bool FirstStart(Settings s)
        {
            if (s.Has(Flag)) return false;
            bool ownData = !s.Has("DataDir") || Game.SamePath(s.Get("DataDir", ""), LegacyData);
            if (s.Has("CacheDir") && Game.SamePath(s.Get("CacheDir", ""), LegacyCache)) s.Remove("CacheDir");
            if (s.Has("DataDir") && Game.SamePath(s.Get("DataDir", ""), LegacyData)) s.Remove("DataDir");
            if (!ownData || !HasOldSaves()) { Done(s); return false; }
            try { s.Save(); } catch (Exception) { }
            return true;
        }

        public static void Done(Settings s)
        {
            s.Set(Flag, "1");
            try { s.Save(); } catch (Exception) { }
        }

        /// A victory.exe running (ours or VIctory-NVIDIA's): its saves may be being written.
        public static bool GameRunning()
        {
            Process[] ps = Process.GetProcessesByName("victory");
            int others = 0, asking = ShaderState.AskingPid;
            // (Not the fingerprint question, which is no game.)
            foreach (Process p in ps) { if (p.Id != asking) others++; p.Dispose(); }
            return others > 0;
        }

        /// Copies VIctory-NVIDIA's saves into ours: each part through a ".copying" folder put in
        /// place when whole, and only where ours has none yet (a save already played here is never
        /// mixed with an old one, nor replaced). Nothing in the old folder is changed. Returns how
        /// many parts were copied and how many kept. Touches no Settings (runs on a task).
        public static int[] CopySaves(string oldData, string newData)
        {
            int copied = 0, kept = 0;
            foreach (string title in Directory.GetDirectories(oldData))
                foreach (string part in SaveParts)
                {
                    string from = Path.Combine(title, part);
                    if (!Directory.Exists(from)) continue;
                    string to = Path.Combine(newData, Path.GetFileName(title), part);
                    if (Directory.Exists(to) && Directory.GetFileSystemEntries(to).Length > 0)
                    {
                        Log("kept " + to + " (already played here)");
                        if (part != "save-backups") kept++;
                        continue;
                    }
                    string tmp = to + ".copying";
                    if (Directory.Exists(tmp)) Directory.Delete(tmp, true);
                    CopyTree(from, tmp);
                    if (Directory.Exists(to)) Directory.Delete(to, false); // (empty)
                    Directory.Move(tmp, to);
                    Log("copied " + from + " -> " + to);
                    if (part != "save-backups") copied++;
                }
            return new[] { copied, kept };
        }

        static void CopyTree(string from, string to)
        {
            Directory.CreateDirectory(to);
            foreach (string f in Directory.GetFiles(from))
            {
                string dest = Path.Combine(to, Path.GetFileName(f));
                using (var src = new FileStream(f, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                using (var dst = new FileStream(dest, FileMode.Create, FileAccess.Write))
                    src.CopyTo(dst, 1 << 20);
                File.SetLastWriteTimeUtc(dest, File.GetLastWriteTimeUtc(f));
            }
            foreach (string d in Directory.GetDirectories(from)) CopyTree(d, Path.Combine(to, Path.GetFileName(d)));
        }

        public static void Log(string line)
        {
            try
            {
                Directory.CreateDirectory(Settings.Home);
                File.AppendAllText(Path.Combine(Settings.Home, "carpeta-propia.txt"), DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "  " + line + "\r\n");
            }
            catch (Exception) { }
        }
    }

    public sealed partial class Ui
    {
        /// The first start of this version: our own folders; if VIctory-NVIDIA has saves, the
        /// player is asked whether to copy them (Settings → "Copy saves from VIctory-NVIDIA" later).
        void MakeOwnHome(Action then)
        {
            if (!OwnHome.FirstStart(s)) { then(); return; }
            AskCopySaves(() => { OwnHome.Done(s); then(); });
        }

        /// The card: what is copied, that nothing is broken or deleted, how to do it by hand.
        void AskCopySaves(Action then)
        {
            OwnHome.Busy = true;
            var card = WelcomeCard(560);
            var panel = new StackPanel();
            panel.Children.Add(new TextBlock { Text = L.T("¿Copiar tus partidas de VIctory-NVIDIA?", "Copy your saves from VIctory-NVIDIA?"), FontSize = 20, FontWeight = FontWeights.Bold, TextWrapping = TextWrapping.Wrap });
            panel.Children.Add(new TextBlock
            {
                Text = L.T("ItsNotPasttelito VI guarda ahora sus partidas, ajustes y shaders en su propia carpeta, aparte de VIctory-NVIDIA, para que nunca choquen.\n\n" +
                           "Tienes partidas en VIctory-NVIDIA. Si las copias, sigues aquí desde donde lo dejaste. Solo se copian: no se mueve, no se borra ni se cambia nada, y VIctory-NVIDIA sigue igual con las suyas. Tarda unos segundos.",
                           "ItsNotPasttelito VI now keeps its saves, settings and shaders in its own folder, apart from VIctory-NVIDIA, so they never clash.\n\n" +
                           "You have saves in VIctory-NVIDIA. Copy them to carry on here from where you left off. They are only copied: nothing is moved, deleted or changed, and VIctory-NVIDIA keeps its own. It takes a few seconds."),
                Style = (System.Windows.Style)w.FindResource("Note"), FontSize = 13.5, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 12, 0, 0),
            });
            panel.Children.Add(new TextBlock
            {
                Text = L.T("También puedes hacerlo a mano, con los dos juegos cerrados: copia el contenido de\n" + OwnHome.LegacyData + "\na\n" + OwnHome.NewData + "\nO más tarde: Ajustes → Copiar partidas de VIctory-NVIDIA.",
                           "You can also do it by hand, with both games closed: copy what is in\n" + OwnHome.LegacyData + "\nto\n" + OwnHome.NewData + "\nOr later: Settings → Copy saves from VIctory-NVIDIA."),
                Style = (System.Windows.Style)w.FindResource("Note"), FontSize = 12, TextWrapping = TextWrapping.Wrap, Opacity = 0.75, Margin = new Thickness(0, 12, 0, 0),
            });
            var state = new TextBlock { FontSize = 13.5, Margin = new Thickness(0, 12, 0, 0), TextWrapping = TextWrapping.Wrap };
            var row = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 18, 0, 0) };
            panel.Children.Add(state);
            panel.Children.Add(row);
            card.Child = panel;
            Action finish = () => { OwnHome.Busy = false; CloseWelcome(); Refresh(); RefreshShaderAsync(); then(); };
            Action copy = null;
            Action buttons = () =>
            {
                row.Children.Clear();
                row.Children.Add(WelcomeButton(L.T("Ahora no", "Not now"), "Ghost", finish));
                var yes = WelcomeButton(L.T("Copiar mis partidas", "Copy my saves"), "Primary", () => copy());
                row.Children.Add(yes);
                yes.Focus();
            };
            Dispatcher ui = w.Dispatcher;
            copy = () =>
            {
                row.Children.Clear();
                if (OwnHome.GameRunning())
                {
                    // Its saves may be being written: the copy waits for the game to close.
                    state.Text = L.T("Cierra el juego (VIctory) para copiar…", "Close the game (VIctory) to copy…");
                    var t = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2) };
                    t.Tick += (o, e) => { t.Stop(); copy(); };
                    t.Start();
                    return;
                }
                state.Text = L.T("Copiando…", "Copying…");
                string from = OwnHome.LegacyData, to = s.DataDir;
                Task.Factory.StartNew(() => OwnHome.CopySaves(from, to)).ContinueWith(t => ui.BeginInvoke(new Action(() =>
                {
                    if (t.Exception != null)
                    {
                        string why = t.Exception.GetBaseException().Message;
                        OwnHome.Log("copy failed: " + why);
                        state.Text = L.T("No se pudo copiar (no se cambió nada): ", "Could not copy (nothing was changed): ") + why;
                        buttons();
                        return;
                    }
                    int[] n = t.Result;
                    state.Text = n[1] > 0 && n[0] == 0
                        ? L.T("Ya tenías partidas aquí: se dejaron como estaban (no se copió encima).", "You already had saves here: left as they were (nothing copied over them).")
                        : L.T("Listo: tus partidas están copiadas.", "Done: your saves are copied.");
                    row.Children.Add(WelcomeButton(L.T("Continuar", "Continue"), "Primary", finish));
                })));
            };
            buttons();
        }
    }
}
