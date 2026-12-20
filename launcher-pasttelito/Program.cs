// ItsNotPasttelito VI - start: one launcher at a time, settings, the window.
// `--snapshot <file.png> [main|settings|settings@<px>|setup|compile|dialog|notice|copy-saves|notes|...]`:
// a picture of the window without showing it (for checking the look); nothing is started.
using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using System.Windows.Threading;

namespace Pasttelito
{
    static class Program
    {
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        static extern IntPtr FindWindow(string cls, string title);
        [DllImport("user32.dll")]
        static extern bool ShowWindow(IntPtr h, int cmd);
        [DllImport("user32.dll")]
        static extern bool SetForegroundWindow(IntPtr h);

        [STAThread]
        static int Main(string[] args)
        {
            bool snapshot = args.Length >= 2 && args[0] == "--snapshot";
            // Checking modes run beside an open launcher (their own lock), as a snapshot does.
            bool checking = snapshot || (args.Length >= 1 && (args[0] == "--larp-versions-test" || args[0] == "--lv" || args[0] == "--update-test" || args[0] == "--report" || args[0] == "--status" || args[0] == "--larp-config-test" || args[0] == "--safe-delete-test"));
            bool first;
            using (var one = new Mutex(true, checking ?"Local\\ItsNotPasttelitoVI-snapshot-" + Guid.NewGuid() : "Local\\ItsNotPasttelitoVI", out first))
            {
                if (!first && (Array.IndexOf(args, "--updated") >= 0 || Array.IndexOf(args, "--reset") >= 0))
                {
                    // Started by an update: the old launcher is closing; wait for it.
                    try { first = one.WaitOne(20000); }
                    catch (AbandonedMutexException) { first = true; }
                }
                if (!first)
                {
                    // Already open: bring that one to the front.
                    IntPtr h = FindWindow(null, "ItsNotPasttelito VI");
                    if (h != IntPtr.Zero) { ShowWindow(h, 9 /* SW_RESTORE */); SetForegroundWindow(h); }
                    return 0;
                }
                var app = new Application();
                app.ShutdownMode = ShutdownMode.OnMainWindowClose;
                app.DispatcherUnhandledException += (o, e) =>
                {
                    Report(e.Exception);
                    MessageBox.Show(L.T("Algo falló en el launcher (se guardó en ", "Something failed in the launcher (saved in ") + CrashFile + "):\n\n" + e.Exception.Message,
                                    "ItsNotPasttelito VI", MessageBoxButton.OK, MessageBoxImage.Warning);
                    e.Handled = true;
                };
                try
                {
                    AppLog.On = !checking && !(args.Length >= 1 && args[0].EndsWith("-test"));
                    if (!snapshot && Array.IndexOf(args, "--larp-versions-test") < 0 && Array.IndexOf(args, "--lv") < 0) Updater.CleanUp();
                    Settings s = Settings.Load();
                    LarpVersions.Config = s;
                    L.Init(s.Language);
                    if (args.Length > 0 && args[0] == "--larp-versions-test") { LarpVersions.Test(); return 0; }
                    StartProfiles(s);
                    if (args.Length > 0 && args[0] == "--lv" && args.Length > 1 && args[1] == "options") { LarpOptions.Test(args.Length > 2 ? LarpVersions.PathFor(args[2]) : Game.LarpDir); Console.WriteLine("command: " + Game.CommandLine(s)); return 0; }
                    if (args.Length > 0 && args[0] == "--lv") return LvCommands.Run(args, s, Hardware.Detect());
                    // Before anything is written: <home>\larp may not be another program's folder.
                    string problem = Game.LarpHomeProblem();
                    if (problem != null)
                    {
                        if (snapshot || (args.Length >= 1 && args[0].StartsWith("--"))) { Console.Error.WriteLine(problem); return 1; }
                        MessageBox.Show(problem, "ItsNotPasttelito VI", MessageBoxButton.OK, MessageBoxImage.Error);
                        return 1;
                    }
                    if (!checking)
                    {
                        ShaderFolder.CleanCut(true);
                        try { LarpVersions.CleanStaging(); }
                        catch (IOException) { }
                        catch (UnauthorizedAccessException) { }
                        if (ViceX.Writable && !Game.AnyGameRunning())
                            try { MenuUpdate.Recover(Game.LarpDir); }
                            catch (Exception e) { MessageBox.Show(e.Message, "Mods", MessageBoxButton.OK, MessageBoxImage.Warning); }
                    }
                    // An INI of our earlier launcher, before this version writes anything in it.
                    if (!s.Has(Migration.OldLauncherFlag))
                    {
                        Migration.NoteOldLauncher(s);
                        if (s.Has(Migration.OldLauncherFlag)) TrySave(s);
                    }
                    Hardware hw = Hardware.Detect();
                    if (!s.Has("LarpDefaultsFor"))
                    {
                        // The first start of 1.0.7 (or of the launcher): larp's defaults, the console by
                        // the card (one chosen before stays).
                        s.ApplyDefaultsFor(hw, true);
                        TrySave(s);
                    }
                    s.Sanitize();
                    L.Init(s.Language);
                    AppLog.Write("launcher " + BuildInfo.Version + (Array.IndexOf(args, "--updated") >= 0 ? " (recién actualizado / just updated)" : "") + " | " + Engines.ActiveLabel + " | perfil / profile " + Profiles.Active + " | "
                                 + hw.GpuName + " " + hw.VramGb.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture) + " GB, driver " + hw.DriverVersion + " | Windows " + hw.WindowsBuild
                                 + (Profiles.Notice.Length > 0 ? " | " + Profiles.Notice : ""));
                    if (args.Length >= 1 && args[0] == "--update-test")
                    {
                        // For checking the updater without the window: what the "Update" button does.
                        Console.WriteLine("installed " + Updater.Current + " feed " + Updater.Feed);
                        Release r = Updater.Latest();
                        Console.WriteLine("latest " + r.Tag + " zip " + r.ZipName + " sha " + r.Sha256);
                        if (!(r.Version > Updater.Current)) { Console.WriteLine("up to date"); return 0; }
                        var done = new ManualResetEvent(false);
                        string zip = null; Exception err = null;
                        Updater.Download(r, p => { }, (z, e) => { zip = z; err = e; done.Set(); });
                        done.WaitOne();
                        if (err != null) { Console.WriteLine("download failed: " + err.Message); return 1; }
                        Updater.Install(r, zip);
                        Console.WriteLine("installed; new launcher started");
                        return 0;
                    }
                    if (args.Length >= 1 && args[0] == "--discord-test")
                    {
                        // For checking: shows "in the menu" on Discord for a few seconds, prints Discord's answers, clears it.
                        var d = new DiscordPresence();
                        d.Show(DiscordPresence.Activity(L.T("En el menú", "In the menu"), "Grand Theft Auto VI", null));
                        d.Start();
                        Thread.Sleep(2500);
                        Console.WriteLine("connected=" + d.Connected);
                        Console.WriteLine("reply " + d.LastReply);
                        Thread.Sleep(args.Length >= 2 ? int.Parse(args[1]) * 1000 : 6000);
                        d.Dispose();
                        Console.WriteLine("cleared, reply " + d.LastReply);
                        return 0;
                    }
                    if (args.Length >= 1 && args[0] == "--shortcut-test")
                    {
                        // For checking: makes the shortcut (PASTTELITO_DESKTOP may point elsewhere) and reads it back.
                        Console.WriteLine("link " + Shortcut.DesktopLink + " before=" + Shortcut.OnDesktop());
                        Shortcut.Create();
                        Console.WriteLine("after=" + Shortcut.OnDesktop());
                        return 0;
                    }
                    if (args.Length >= 1 && args[0] == "--report")
                    {
                        // For checking: the report "Copy report" makes, written to its file and printed.
                        Console.Write(Pasttelito.Report.Make(s, hw, BuildInfo.Version));
                        return 0;
                    }
                    if (args.Length >= 1 && args[0] == "--status")
                    {
                        // For checking: what the launcher sees and the start it would make, printed (nothing is started).
                        Console.WriteLine("gpu=" + hw.GpuName + " vram=" + hw.VramGb.ToString("0.0") + " driver=" + hw.DriverVersion + " ram=" + hw.RamGb.ToString("0.0"));
                        Console.WriteLine("home=" + Settings.Home + " larp-home=" + Game.LarpHome);
                        Console.WriteLine("profile=" + Profiles.Active + " data=" + s.DataDir + " backups=" + Profiles.Backups + (Profiles.Notice.Length > 0 ? " notice=" + Profiles.Notice : ""));
                        Console.WriteLine("larp=" + Game.LarpExe + " present=" + Game.HasLarp + " version=" + Game.LarpVersion + " source=" + LarpVersions.Source);
                        Console.WriteLine("game=" + s.GameDir + " can-preload=" + Game.CanPreload(s) + " (" + Game.PreloadList(s) + ")");
                        Console.WriteLine("cmd: " + Game.CommandLine(s));
                        foreach (var kv in Game.ChildEnvironment(s, args.Length >= 2 && args[1] == "--preload"))
                            if (kv.Key.StartsWith("LARP_", StringComparison.OrdinalIgnoreCase)) Console.WriteLine("env " + kv.Key + "=" + kv.Value);
                        Console.WriteLine("other-game=" + Game.OtherGameRunning() + " ours-running=" + Game.Running().Count);
                        return 0;
                    }
                    if (args.Length >= 1 && args[0] == "--larp-config-test")
                    {
                        // For checking the start without the game: `larp.exe config` (it only prints the
                        // folders the environment gives) started as a game is, with its output in the logs.
                        Directory.CreateDirectory(s.LogDir);
                        var env = Game.ChildEnvironment(s, false);
                        using (LarpProcess p = LarpProcess.Start(Game.LarpExe, "\"" + Game.LarpExe + "\" config", Game.LarpDir, env, Game.PlayLog(s), Game.PlayLogErr(s)))
                        {
                            for (int i = 0; i < 300 && !p.HasExited; i++) Thread.Sleep(100);
                            if (!p.HasExited) { p.Kill(); Console.WriteLine("killed after 30 s"); }
                            Console.WriteLine("exit=" + p.ExitCode);
                        }
                        Console.WriteLine("--- play.log"); Console.Write(File.ReadAllText(Game.PlayLog(s)));
                        Console.WriteLine("--- play.log.err"); Console.Write(File.ReadAllText(Game.PlayLogErr(s)));
                        return 0;
                    }
                    if (args.Length >= 1 && args[0] == "--migrate-test")
                    {
                        // For checking the first start of 1.0.7 without the window (PASTTELITO_HOME pointing
                        // at a test folder): steps 2 and 3, then what step 4 finds.
                        // LOCALAPPDATA, USERPROFILE and PASTTELITO_HOME are read as they are set.
                        string oldData = Migration.OldData(s);
                        bool oldLauncher = s.Has(Migration.OldLauncherFlag);
                        Console.WriteLine("home=" + Settings.Home + " localappdata=" + Game.LocalAppData + " launcher=" + Game.LauncherDir + " earlier-version=" + oldLauncher);
                        Console.WriteLine("old=" + oldData + " parts=" + Migration.Parts(oldData).Count + " new=" + s.DataDir + " parts=" + Migration.Parts(s.DataDir).Count);
                        if (s.Has(Migration.Flag)) { Console.WriteLine("already done (" + Migration.Flag + ")"); return 0; }
                        if (Game.AnyGameRunning()) { Console.WriteLine("a game is running: waits"); return 1; }
                        Migration.Result r = Migration.Move(oldData, s.DataDir, s.GameDir, oldLauncher);
                        Console.WriteLine("ok=" + r.Ok + " game-open=" + r.GameOpen + " copied=" + r.Copied + " different=" + r.Different + " error=" + r.Error);
                        if (r.Ok) { Migration.CleanSettings(s); s.Set(Migration.Flag, "1"); TrySave(s); }
                        Migration.Source[] all = Migration.FindAll(6);
                        Migration.Source v = all[1], l = all[2];
                        Console.WriteLine("Vodka saves: " + (all[0] == null ? "-" : all[0].Data));
                        Console.WriteLine("victory-nvidia=" + (v == null ? "-" : v.Data) + " larp=" + (l == null ? "-" : l.Data));
                        return 0;
                    }
                    if (args.Length >= 2 && args[0] == "--safe-delete-test")
                    {
                        // For checking: whether the launcher would delete a path (nothing is deleted).
                        // --safe-delete-test <path> [folder]
                        bool folder = args.Length >= 3 && args[2] == "folder";
                        string why = Migration.WhyNotSafe(args[1], folder, s.GameDir);
                        Console.WriteLine((why == null ? "would delete " : "refused (" + why + ") ") + args[1]);
                        return why == null ? 0 : 2;
                    }
                    var ui = new Ui();
                    ui.NoPresence = snapshot;
                    Window w = ui.Build(s, hw);
                    if (snapshot)
                    {
                        ui.Snapshot(args[1], args.Length > 2 ? args[2] : "main");
                        return 0;
                    }
                    return app.Run(w);
                }
                catch (Exception e)
                {
                    Report(e);
                    // Checking modes (--snapshot, --status, --update-test) say it as text, no window.
                    if (snapshot || (args.Length >= 1 && args[0].StartsWith("--") && args[0] != "--updated")) { Console.Error.WriteLine(e); return 1; }
                    MessageBox.Show(L.T("El launcher no pudo abrirse (detalles en ", "The launcher could not open (details in ") + CrashFile + "):\n\n" + e.Message,
                                    "ItsNotPasttelito VI", MessageBoxButton.OK, MessageBoxImage.Error);
                    return 1;
                }
            }
        }

        /// The profile in use (the first time, the saves of before moved into profile 1). Never stops the
        /// launcher: if anything fails, the folders of before stay in use and Profiles.Notice says why.
        static void StartProfiles(Settings s)
        {
            try
            {
                string problem = Game.LarpHomeProblem();
                if (problem != null) { Profiles.Active = 0; Profiles.Notice = problem; return; }
                Profiles.Initialize(s);
            }
            catch (Exception e)
            {
                Report(e);
                Profiles.Active = 0;
                Profiles.Notice = L.T("Los perfiles no están disponibles; se usan las carpetas de antes. ", "Profiles are not available; the previous folders are in use. ") + e.Message;
            }
        }

        static void TrySave(Settings s)
        {
            try { s.Save(); } catch (Exception) { }
        }

        static string CrashFile { get { return Path.Combine(Settings.Home, "launcher-errores.txt"); } }

        static void Report(Exception e)
        {
            AppLog.Error("fallo / failure", e);
            try
            {
                Directory.CreateDirectory(Settings.Home);
                File.AppendAllText(CrashFile, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "  " + e + "\r\n\r\n");
            }
            catch (Exception) { }
        }
    }
}
