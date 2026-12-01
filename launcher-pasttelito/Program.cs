// ItsNotPasttelito VI - start: one launcher at a time, settings, the window.
// `--snapshot <file.png> [main|settings|setup|compile|dialog|shaders]`: a picture of the window
// without showing it (for checking the look); nothing is started.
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
            bool checking = snapshot || (args.Length >= 1 && (args[0] == "--update-test" || args[0] == "--report" || args[0] == "--status"));
            bool first;
            using (var one = new Mutex(true, checking ?"Local\\ItsNotPasttelitoVI-snapshot-" + Guid.NewGuid() : "Local\\ItsNotPasttelitoVI", out first))
            {
                if (!first && Array.IndexOf(args, "--updated") >= 0)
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
                    if (!snapshot) Updater.CleanUp();
                    Settings s = Settings.Load();
                    Hardware hw = Hardware.Detect();
                    Game.CardHasDlss = hw.IsNvidiaRtx;
                    if (!s.Has("DefaultsFor"))
                    {
                        s.ApplyDefaultsFor(hw);
                        TrySave(s);
                    }
                    if (!s.Has("WaterLightFixed"))
                    {
                        // The water light was off by default while it drew dark blocks; fixed since T1 64d4931:
                        // on once for everyone (the switch stays theirs afterwards).
                        s.WaterLight = true;
                        s.Set("WaterLightFixed", "1");
                        TrySave(s);
                    }
                    if (!s.Has("ReflectionEstimateOff"))
                    {
                        // The reflection estimate was on by default until v1.0.4; VIctory-NVIDIA 0338ec6c
                        // turned it off (its stand-in reflections painted whole cars green or purple):
                        // off once for everyone (the switch stays theirs afterwards).
                        if (s.F1("VICTORY_AMBIENT_SPECULAR") == "1") s.SetF1("VICTORY_AMBIENT_SPECULAR", "");
                        s.Set("ReflectionEstimateOff", "1");
                        TrySave(s);
                    }
                    Game.PullMenu(s, hw);
                    s.Sanitize(hw);
                    L.Init(s.Language);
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
                        Console.Write(Pasttelito.Report.Make(s, hw, BuildInfo.Version, Game.ConsoleLog(s, false)));
                        return 0;
                    }
                    if (args.Length >= 1 && args[0] == "--status")
                    {
                        // For checking: what the launcher sees, printed (nothing is started).
                        string v = Game.FindVictory(s);
                        DateTime t0 = DateTime.Now;
                        ShaderState st = ShaderState.Check(s, v, hw);
                        Console.WriteLine("gpu=" + hw.GpuName + " vram=" + hw.VramGb.ToString("0.0") + " rtx=" + hw.RtxSeries + " fg=" + hw.HasDlssFrameGen + " driver=" + hw.DriverVersion);
                        Console.WriteLine("ram=" + hw.RamGb.ToString("0.0") + " commit=" + hw.CommitLimitGb.ToString("0.0") + " build=" + hw.WindowsBuild);
                        Console.WriteLine("victory=" + v + " streamline=" + Game.FindStreamline(s, v) + " menu=" + Game.MenuFile);
                        Console.WriteLine("stamp=" + ShaderState.Stamp(s, v, hw));
                        Console.WriteLine("shaders needed=" + st.Needed + " first=" + st.FirstTime + " new=" + st.NewPipelines + " (" + (DateTime.Now - t0).TotalMilliseconds.ToString("0") + " ms) " + st.Reason);
                        if (args.Length >= 2 && args[1] == "--push")
                        {
                            // Writes the menu's file as a start would (VICTORY_HOME may point elsewhere for this).
                            Game.PushMenu(s);
                            Console.Write(File.ReadAllText(Game.MenuFile));
                            var back = Settings.Load();
                            Game.PullMenu(back);
                            Console.WriteLine("pulled: " + back.Console + " " + back.Dlss + " fg=" + back.FrameGen + " fps=" + back.Fps + " water=" + back.WaterLight + " full=" + back.Fullscreen);
                        }
                        return 0;
                    }
                    if (args.Length >= 1 && args[0] == "--own-home-test")
                    {
                        // For checking: the first start, and "Copy my saves" answered, without the window.
                        Console.WriteLine("legacy=" + Game.LegacyHome + " own=" + Game.VictoryHome);
                        bool ask = OwnHome.FirstStart(s);
                        Console.WriteLine("ask=" + ask + " cache=" + s.CacheDir + " data=" + s.DataDir);
                        if (ask)
                        {
                            int[] n = OwnHome.CopySaves(OwnHome.LegacyData, s.DataDir);
                            Console.WriteLine("copied=" + n[0] + " kept=" + n[1]);
                            OwnHome.Done(s);
                        }
                        Console.WriteLine("after: cache=" + s.CacheDir + " data=" + s.DataDir + " dlss=" + s.Dlss + " console=" + s.Console);
                        return 0;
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

        static void TrySave(Settings s)
        {
            try { s.Save(); } catch (Exception) { }
        }

        static string CrashFile { get { return Path.Combine(Settings.Home, "launcher-errores.txt"); } }

        static void Report(Exception e)
        {
            try
            {
                Directory.CreateDirectory(Settings.Home);
                File.AppendAllText(CrashFile, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "  " + e + "\r\n\r\n");
            }
            catch (Exception) { }
        }
    }
}
