// ItsNotPasttelito VI - the NVIDIA "device removed" crash (0x887A0005): NVIDIA's driver keeps a small memory
// for shaders by default (the shader heap, 512 MiB) and the game fills it. larp 1.3.0 and later raise it with
// `larp.exe nv-profile --mb 1024|2048` (driver setting 0x001ABC0F, a "Larp (shader heap)" profile for larp.exe;
// Administrator), and say what it is with `larp.exe nv-profile` (no Administrator). After such a crash the
// window offers to do it ("Fix"), elevated once, then checks it. No PowerShell: larp.exe itself, asked as
// Administrator by Windows (UAC). The larp.exe used: the active version's if it has nv-profile, else the
// included one's (Game.LarpDir, LarpVersions.Bundled), never one found anywhere else.
// Vodka sets the same driver setting for its own program, always to 1024 MiB, and tries it at every start: without
// Administrator the driver refuses (-137), and its log says so. Its fix is `vodka.exe nvprofile` as Administrator,
// with the Vodka in use as the launcher downloaded it (checked by its SHA-256). A custom engine: never.
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Pasttelito
{
    internal static class NvFix
    {
        /// What larp.exe printed and its exit code (null output: it did not run or did not end in time).
        internal sealed class Run { internal string Output; internal int Code = -1; }

        static readonly Dictionary<string, bool> hasIt = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);

        /// The larp.exe to use: the included one's if it knows nv-profile (it is the one run as Administrator, so
        /// ours first, never a custom version's before it), else the active version's; null if neither.
        internal static string Exe()
        {
            var dirs = new List<string>();
            try { dirs.Add(LarpVersions.Bundled); } catch (Exception) { }
            // (a downloaded one, checked by its SHA-256 when installed; a custom one is never run as Administrator)
            try { if (LarpVersions.Active.StartsWith("dl:")) dirs.Add(Game.LarpDir); } catch (Exception) { }
            foreach (string dir in dirs)
            {
                if (string.IsNullOrEmpty(dir)) continue;
                string exe;
                try { exe = Path.GetFullPath(Path.Combine(dir, "bin", "larp.exe")); } catch (Exception) { continue; }
                if (File.Exists(exe) && Knows(exe)) return exe;
            }
            return null;
        }

        /// Whether that larp.exe has nv-profile (`nv-profile --help` lists --mb; an older larp says it does not know it).
        internal static bool Knows(string exe)
        {
            string key;
            try { var f = new FileInfo(exe); key = f.FullName + "|" + f.Length + "|" + f.LastWriteTimeUtc.Ticks; }
            catch (Exception) { return false; }
            bool known;
            lock (hasIt) if (hasIt.TryGetValue(key, out known)) return known;
            Run r = Start(exe, "nv-profile --help", 5000);
            if (r.Output == null) return false;   // (not kept: asked again next time)
            known = r.Code == 0 && r.Output.Contains("--mb");
            lock (hasIt) hasIt[key] = known;
            return known;
        }

        /// 1024 MiB on cards of 8 GB or less (the heap comes out of the card's memory), 2048 above (larp's README).
        internal static int MbFor(Hardware hw)
        {
            return hw != null && hw.VramGb > 0 && hw.VramGb < 8.5 ? 1024 : 2048;
        }

        internal static string Arguments(int mb) { return "nv-profile --mb " + mb; }

        /// The line to paste in an Administrator PowerShell (the call operator: the path is quoted).
        internal static string Command(string exe, string arguments) { return "& \"" + exe + "\" " + arguments; }

        /// The shader heap now: its MiB, 0 when it is the driver's default (512 MiB, not set), -1 when unknown.
        internal static int Status(string exe, out string said)
        {
            Run r = Start(exe, "nv-profile --lang en", 8000);
            if (r.Output == null || (r.Code != 0 && r.Output.IndexOf("--lang", StringComparison.Ordinal) >= 0)) r = Start(exe, "nv-profile", 8000);
            said = (r.Output ?? "").Trim();
            if (r.Output == null) return -1;
            Match m = Regex.Match(r.Output, @"shader heap (\d+) MiB");
            if (m.Success) return int.Parse(m.Groups[1].Value);
            if (r.Output.IndexOf("not set", StringComparison.OrdinalIgnoreCase) >= 0) return 0;
            return -1;
        }

        /// Whether the newest entry of larp's crash log is the GPU's "device removed" (0x887A0005).
        internal static bool IsDeviceRemoved(Settings s)
        {
            string f = Report.CrashLog(s);
            if (f == null) return false;
            try
            {
                string text;
                using (var fs = new FileStream(f, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                {
                    if (fs.Length > 16384) fs.Seek(-16384, SeekOrigin.End);
                    using (var r = new StreamReader(fs, Encoding.UTF8)) text = r.ReadToEnd();
                }
                int at = text.LastIndexOf("unix time", StringComparison.Ordinal);
                if (at > 0) text = text.Substring(at);
                return text.IndexOf("device removed", StringComparison.OrdinalIgnoreCase) >= 0
                    || text.IndexOf("887A0005", StringComparison.OrdinalIgnoreCase) >= 0
                    || text.IndexOf("DEVICE_REMOVED", StringComparison.OrdinalIgnoreCase) >= 0;
            }
            catch (Exception) { return false; }
        }

        /// larp.exe nv-profile --mb N as Administrator (Windows asks: UAC), hidden; its exit code once it ends.
        /// Throws Win32Exception 1223 when the person says no.
        internal static int RunElevated(string exe, string arguments)
        {
            var psi = new ProcessStartInfo(exe, arguments)
            {
                Verb = "runas", UseShellExecute = true, WindowStyle = ProcessWindowStyle.Hidden, WorkingDirectory = Path.GetDirectoryName(exe)
            };
            using (Process p = Process.Start(psi))
            {
                if (p == null) return -1;
                if (!p.WaitForExit(120000)) return -2;
                return p.ExitCode;
            }
        }

        // ---- Vodka's ----

        internal const string VodkaArguments = "nvprofile";

        /// The program of the Vodka in use, or null when another engine is.
        internal static string VodkaExe()
        {
            if (Engines.Active.Key != "vodka" || !Engines.Installed(LarpVersions.Active)) return null;
            string exe = Path.GetFullPath(Engines.ExeIn(LarpVersions.PathFor(LarpVersions.Active)));
            if (!File.Exists(exe) || SharedSettings.Linked(exe)) return null;
            try { LarpVersions.PlainPath(Path.GetDirectoryName(exe)); }   // (bin\ too: nothing through a link is run as Administrator)
            catch (Exception) { return null; }
            return exe;
        }

        /// What the last start's log says of the setting (nothing is run): 1024 set, 0 the driver's default, -1 not said.
        internal static int VodkaStatus(Settings s, out string said)
        {
            said = "";
            int now = -1;
            foreach (string f in new[] { Game.PlayLog(s), Game.PlayLogErr(s) })
                try
                {
                    if (!File.Exists(f)) continue;
                    using (var fs = new FileStream(f, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                    using (var r = new StreamReader(fs, Encoding.UTF8))
                    {
                        string l;
                        while ((l = r.ReadLine()) != null)
                        {
                            int n = VodkaLine(l);
                            if (n >= 0) now = n;
                        }
                    }
                }
                catch (Exception) { }
            return now;
        }

        /// One line of Vodka's: 1024 set or just written, 0 not set or refused, -1 about something else.
        internal static int VodkaLine(string l)
        {
            if (l.IndexOf("shader heap setting", StringComparison.OrdinalIgnoreCase) < 0) return -1;
            if (l.IndexOf("not set", StringComparison.OrdinalIgnoreCase) >= 0 || l.IndexOf("not be written", StringComparison.OrdinalIgnoreCase) >= 0) return 0;
            return Regex.IsMatch(l, @"setting (is set|was written|is now set|written)", RegexOptions.IgnoreCase) ? 1024 : -1;
        }

        /// After the fix: the same command without Administrator (with the setting there it reads and writes nothing).
        internal static int VodkaCheck(string exe, out string said)
        {
            Run r = Start(exe, VodkaArguments, 15000);
            said = Regex.Replace(r.Output ?? "", @"\x1b\[[0-9;]*[A-Za-z]", "").Trim();
            if (r.Output == null) return -1;
            return r.Code == 0 ? 1024 : 0;
        }

        static Run Start(string exe, string args, int ms)
        {
            var r = new Run();
            try
            {
                var psi = new ProcessStartInfo(exe, args)
                {
                    UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true,
                    WorkingDirectory = Path.GetDirectoryName(exe), StandardOutputEncoding = Encoding.UTF8, StandardErrorEncoding = Encoding.UTF8
                };
                foreach (string k in psi.EnvironmentVariables.Keys.Cast<string>().Where(k => k.StartsWith("LARP_", StringComparison.OrdinalIgnoreCase)).ToList())
                    psi.EnvironmentVariables.Remove(k);
                using (var p = Process.Start(psi))
                {
                    var err = p.StandardError.ReadToEndAsync();
                    var output = p.StandardOutput.ReadToEndAsync();
                    var all = Task.WhenAll(output, err);
                    if (!p.WaitForExit(ms) || !all.Wait(1000)) { try { p.Kill(); } catch (Exception) { } return r; }
                    r.Output = output.Result + "\n" + err.Result;
                    r.Code = p.ExitCode;
                }
            }
            catch (Exception) { }
            return r;
        }
    }

    // ---- The window's side: the crash notice and its "Fix" -----------------------------------------------

    public sealed partial class Ui
    {
        StackPanel dialogExtra;

        /// A place in the dialog, under its text, for what one dialog needs (cleared by Ask).
        StackPanel DialogExtra()
        {
            if (dialogExtra == null)
            {
                dialogExtra = new StackPanel { Margin = new Thickness(0, 14, 0, 0) };
                var parent = dialogCheck.Parent as Panel;
                if (parent != null) parent.Children.Insert(parent.Children.IndexOf(dialogCheck), dialogExtra);
            }
            dialogExtra.Visibility = Visibility.Visible;
            return dialogExtra;
        }

        void ClearDialogExtra()
        {
            if (dialogExtra == null) return;
            dialogExtra.Children.Clear();
            dialogExtra.Visibility = Visibility.Collapsed;
        }

        sealed class NvCrash
        {
            internal string Exe, Said;
            internal int Mb, Now;
            internal bool Vodka;
            internal string Program { get { return Vodka ? "vodka.exe" : "larp.exe"; } }
            internal string Engine { get { return Vodka ? "Vodka" : "larp"; } }
            internal string Arguments { get { return Vodka ? NvFix.VodkaArguments : NvFix.Arguments(Mb); } }
        }

        /// What is known for the notice (larp.exe run twice, at most a few seconds: called off the window's thread).
        NvCrash NvGather()
        {
            if (Engines.Active.Key == "vodka")
            {
                string vodka = NvFix.VodkaExe();
                if (vodka == null) return null;
                var v = new NvCrash { Vodka = true, Exe = vodka, Mb = 1024 };
                v.Now = NvFix.VodkaStatus(s, out v.Said);
                return v;
            }
            string exe = NvFix.Exe();
            if (exe == null) return null;
            var c = new NvCrash { Exe = exe, Mb = NvFix.MbFor(hw) };
            c.Now = NvFix.Status(exe, out c.Said);
            return c;
        }

        /// The game closed right after starting or by a crash: what it printed and the report to share; for
        /// NVIDIA's "device removed" (0x887A0005), why it happened and the fix.
        void GameClosedNotice(bool crashed)
        {
            // (larp's and Vodka's, each for its own program; a custom engine's program is never run as Administrator.)
            if (crashed && hw != null && hw.IsNvidia && !Engines.Active.Custom && NvFix.IsDeviceRemoved(s))
            {
                Task.Run(() => NvGather()).ContinueWith(t =>
                {
                    NvCrash c = t.IsFaulted ? null : t.Result;
                    w.Dispatcher.BeginInvoke(new Action(() => { if (c == null) PlainClosedNotice(true); else ShowNvCrash(c); }));
                });
                return;
            }
            PlainClosedNotice(crashed);
        }

        void PlainClosedNotice(bool crashed)
        {
            // (the crash first: a chat shows only the beginning of a long paste)
            Ask(crashed ? L.T("El juego se cerró por un error", "The game closed with an error")
                        : L.T("El juego se cerró al empezar", "The game closed right after starting"),
                LogTail(8) + "\n\n"
                + L.T("Si pides ayuda, comparte el informe: lleva el error al principio y es corto.",
                      "If you ask for help, share the report: the error comes first and it is short."),
                L.T("Copiar informe", "Copy report"), L.T("Cerrar", "Close"), CopyReport, null);
        }

        string HeapText(int mb)
        {
            return mb > 0 ? mb + " MB" : mb == 0 ? L.T("512 MB (lo que trae el driver)", "512 MB (the driver's default)") : L.T("no se pudo leer", "could not be read");
        }

        void ShowNvCrash(NvCrash c)
        {
            bool canFix = c.Now < c.Mb;
            string why = L.T("Windows reinició la tarjeta gráfica (error «device removed», 0x887A0005) y el juego se cerró.\n\n" +
                             "Por qué pasa: el driver de NVIDIA reserva por defecto poca memoria para los shaders (el «shader heap», 512 MB) y este juego la llena. ",
                             "Windows reset the graphics card (a \"device removed\" error, 0x887A0005) and the game closed.\n\n" +
                             "Why: NVIDIA's driver keeps little memory for shaders by default (the \"shader heap\", 512 MB) and this game fills it. ")
                         + string.Format(L.T("Subirla a {0} MB lo evita en la mayoría de PCs.", "Raising it to {0} MB prevents it on most PCs."), c.Mb)
                         + "\n\n" + L.T("Ahora en tu PC: ", "Now on your PC: ") + HeapText(c.Now) + ".";
            if (canFix)
            {
                why += "\n\n" + string.Format(L.T("«Solucionar» lo cambia una sola vez en el driver de NVIDIA (Windows te pedirá permiso de administrador). Solo afecta a {0} y se nota la próxima vez que abras el juego.",
                                                  "\"Fix\" changes it once in NVIDIA's driver (Windows will ask for Administrator permission). It only affects {0} and works from the next time you open the game."), c.Program);
                Ask(L.T("El juego se cerró: la gráfica se reinició", "The game closed: the graphics card was reset"), why,
                    L.T("Solucionar", "Fix"), L.T("Cerrar", "Close"), () => NvApply(c), null);
                dialogEscNothing = true;
                NvManual(c, true);
            }
            else
            {
                why += "\n\n" + L.T("Ese ajuste ya está subido, así que esta vez la causa es otra. Si vuelve a pasar, comparte el informe de error en #bugs-report de nuestro Discord.",
                                    "That setting is already raised, so this time the cause is another one. If it happens again, share the error report in #bugs-report on our Discord.");
                Ask(L.T("El juego se cerró: la gráfica se reinició", "The game closed: the graphics card was reset"), why,
                    L.T("Copiar informe de error", "Copy error report"), L.T("Cerrar", "Close"), CopyReport, null);
            }
        }

        /// "By hand": the command with this PC's real larp.exe or vodka.exe, Copy command, and the report button.
        void NvManual(NvCrash c, bool withReport)
        {
            StackPanel extra = DialogExtra();
            var how = new TextBlock { Text = L.T("A mano: abre PowerShell como administrador (clic derecho en Inicio > Terminal (administrador)) y pega esta línea:",
                                                 "By hand: open PowerShell as Administrator (right-click Start > Terminal (Admin)) and paste this line:"),
                                      TextWrapping = TextWrapping.Wrap, FontSize = 12.5, Foreground = (Brush)w.FindResource("Sub") };
            extra.Children.Add(how);
            string command = NvFix.Command(c.Exe, c.Arguments);
            extra.Children.Add(new TextBox { Text = command, IsReadOnly = true, TextWrapping = TextWrapping.Wrap, FontFamily = new FontFamily("Consolas"), FontSize = 12.5,
                                             Margin = new Thickness(0, 8, 0, 10), Padding = new Thickness(8, 6, 8, 6), Foreground = Brushes.White,
                                             Background = new SolidColorBrush(Color.FromRgb(0x15, 0x0E, 0x26)), BorderBrush = (Brush)w.FindResource("Line") });
            var row = new WrapPanel();
            Button copy = null;
            copy = SmallButton(L.T("Copiar comando", "Copy command"), () =>
            {
                try { Clipboard.SetText(command); copy.Content = L.T("Copiado ✓", "Copied ✓"); }
                catch (Exception) { copy.Content = L.T("No se pudo copiar", "Could not copy"); }
            });
            row.Children.Add(copy);
            if (withReport) row.Children.Add(SmallButton(L.T("Copiar informe de error", "Copy error report"), CopyReport));
            extra.Children.Add(row);
        }

        /// "Fix": larp.exe nv-profile --mb N (or vodka.exe nvprofile) as Administrator, then read back without it.
        void NvWaitDialog(NvCrash c)
        {
            Ask(L.T("Aplicando el arreglo…", "Applying the fix…"),
                string.Format(L.T("Acepta el aviso de Windows (Control de cuentas de usuario) para que {0} pueda cambiar el ajuste del driver de NVIDIA. Tarda unos segundos.",
                    "Accept Windows' prompt (User Account Control) so {0} can change the NVIDIA driver setting. It takes a few seconds."), c.Engine),
                L.T("Espera…", "Please wait…"), null, null, null);
            dialogYes.IsEnabled = false;   // (and Esc does nothing: it waits for the answer)
        }

        void NvApply(NvCrash c)
        {
            NvWaitDialog(c);
            Task.Run(() =>
            {
                bool cancelled = false;
                string error = null;
                int code = -1;
                try { code = NvFix.RunElevated(c.Exe, c.Arguments); }
                catch (Win32Exception e) { if (e.NativeErrorCode == 1223) cancelled = true; else error = e.Message; }
                catch (Exception e) { error = e.Message; }
                // Read back without Administrator: what the driver says now.
                string said = c.Said;
                int now = c.Now;
                if (!cancelled) now = c.Vodka ? NvFix.VodkaCheck(c.Exe, out said) : NvFix.Status(c.Exe, out said);
                AppLog.Write("arreglo NVIDIA / NVIDIA fix (" + c.Program + " " + c.Arguments + "): " + (cancelled ? "cancelado / cancelled" : "code " + code + ", " + now + " MB" + (error != null ? ", " + error : "")));
                w.Dispatcher.BeginInvoke(new Action(() => NvResult(c, cancelled, error, code, now, said)));
            });
        }

        void NvResult(NvCrash c, bool cancelled, string error, int code, int now, string said)
        {
            dialogYes.IsEnabled = true;
            if (cancelled)
            {
                Ask(L.T("No se cambió nada", "Nothing was changed"),
                    L.T("Cancelaste el permiso de administrador, así que el driver sigue igual. Sin problema: puedes intentarlo otra vez o hacerlo tú a mano.",
                        "You declined the Administrator permission, so the driver is as it was. No problem: you can try again or do it by hand."),
                    L.T("Intentar otra vez", "Try again"), L.T("Cerrar", "Close"), () => NvApply(c), null);
                dialogEscNothing = true;
                NvManual(c, false);
                return;
            }
            if (now >= c.Mb)
            {
                c.Now = now;
                Message(L.T("Listo", "Done"),
                        string.Format(L.T("La memoria para shaders del driver de NVIDIA está ahora en {0} MB. Se aplica la próxima vez que abras el juego.\n\nSi vuelve a cerrarse, comparte el informe de error (Ajustes > Carpetas y ayuda > Copiar informe).",
                                          "NVIDIA's driver memory for shaders is now {0} MB. It applies the next time you open the game.\n\nIf it closes again, share the error report (Settings > Folders and help > Copy report)."), now));
                return;
            }
            Ask(L.T("No se pudo comprobar el arreglo", "The fix could not be confirmed"),
                (error != null ? string.Format(L.T("No se pudo abrir {0}: ", "{0} could not be opened: "), c.Program) + error
                               : string.Format(L.T("{1} terminó con el código {0}.", "{1} ended with code {0}."), code, c.Program))
                + "\n\n" + L.T("Ahora en tu PC: ", "Now on your PC: ") + HeapText(now) + (string.IsNullOrEmpty(said) ? "" : "\n(" + c.Engine + ": " + said + ")")
                + "\n\n" + L.T("Prueba a hacerlo a mano con la línea de abajo.", "Try doing it by hand with the line below."),
                L.T("Intentar otra vez", "Try again"), L.T("Cerrar", "Close"), () => NvApply(c), null);
            dialogEscNothing = true;
            NvManual(c, true);
        }
    }
}
