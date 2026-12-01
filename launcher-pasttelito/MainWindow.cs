// ItsNotPasttelito VI - the window's behaviour: main screen, first start, settings, making
// shaders with a progress bar, starting and watching the game.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace Pasttelito
{
    public sealed partial class Ui
    {
        static string Version { get { return BuildInfo.Version; } }

        Window w;
        Settings s;
        Hardware hw;
        string victory;
        ShaderState shader = new ShaderState();
        bool shaderChecking, shaderKnown;

        // Named parts of Main.xaml
        Grid root, titleBar, overlaySetup, overlayCompile, overlaySettings, overlayDialog;
        Image artBg;
        Border appIcon, logoBox, setupIcon, shaderCard;
        TextBlock gameName, gameSub, qualityTitle, qualitySummary, shaderTitle, shaderText, shaderOkText,
            linkCompileAgain, linkLog, linkStop, hwText, setupTitle, setupText, setupError, compileTitle,
            compilePhase, compilePercent, compileDetail, compileNote, settingsTitle, dialogTitle, dialogText, f1Hint, f3Hint;
        WrapPanel qualityPills;
        StackPanel shaderOk, settingsBody;
        Button btnSettings, btnMin, btnClose, btnCompile, btnPlay, btnPickGame, btnPickVictory,
            btnCompileLog, btnCompileCancel, btnSettingsDone, dialogYes, dialogNo;
        ProgressBar compileBar;

        DispatcherTimer timer;
        Process started;            // the last start (cmd.exe for a hidden one)
        DateTime startedAt = DateTime.MinValue, lastSeen = DateTime.MinValue;
        bool running, wasRunning;
        readonly HashSet<int> raised = new HashSet<int>();

        // Making shaders
        bool compiling, compileSucceeded;
        DateTime compileBegan, phaseBegan;
        long logPos;
        string logRest = "";
        string warmFingerprint = "";
        int shadersPercent = -1;
        int phase, shadersDone, shadersTotalGuess, pipeDone, pipeTotal, libDone, libTotal;
        string compileError = "";

        // A download (`victory get-dlss` / `get-fsr`)
        Process tool;
        string toolLog;
        Action toolDone;
        string toolCommand, toolTitle, toolDecline;
        double toolMb;
        string noteBeforeTool;

        Action dialogYesAction, dialogNoAction;
        bool dialogEscOnlyCloses; // Esc is neither of the answers (a "no" that would be kept and start the game)

        // The background's slow drift (as a console's home screen does)
        System.Windows.Media.Animation.AnimationClock driftX, driftY;
        TranslateTransform driftMove;
        TimeSpan driftAtX, driftAtY;

        void StartDrift()
        {
            driftMove = new TranslateTransform();
            var g = new TransformGroup();
            g.Children.Add(new ScaleTransform(1.07, 1.07));
            g.Children.Add(driftMove);
            artBg.RenderTransformOrigin = new Point(0.5, 0.5);
            artBg.RenderTransform = g;
            UpdateDrift();
        }

        static System.Windows.Media.Animation.AnimationClock DriftClock(double far, int seconds, TimeSpan at)
        {
            var a = new System.Windows.Media.Animation.DoubleAnimation(-far, far, TimeSpan.FromSeconds(seconds))
                { AutoReverse = true, RepeatBehavior = System.Windows.Media.Animation.RepeatBehavior.Forever,
                  EasingFunction = new System.Windows.Media.Animation.SineEase { EasingMode = System.Windows.Media.Animation.EasingMode.EaseInOut } };
            // 10 frames a second is plenty for something this slow (a pixel or two a second), and
            // lighter on the PC: each one draws the whole window again.
            System.Windows.Media.Animation.Timeline.SetDesiredFrameRate(a, 10);
            var c = a.CreateClock();
            c.Controller.Seek(at, System.Windows.Media.Animation.TimeSeekOrigin.BeginTime);
            return c;
        }

        /// Moving only while it can be seen and wanted (not minimized, not behind another window,
        /// not while playing nor making shaders). Otherwise there is no clock at all: a paused one
        /// still costs the processor something.
        void UpdateDrift()
        {
            if (driftMove == null) return;
            bool on = s.Get("MovingArt", "1") == "1" && w.WindowState != WindowState.Minimized && w.IsActive && !running && !compiling;
            if (on == (driftX != null)) return;
            if (on)
            {
                driftX = DriftClock(26, 40, driftAtX);
                driftY = DriftClock(9, 29, driftAtY);
                driftMove.ApplyAnimationClock(TranslateTransform.XProperty, driftX);
                driftMove.ApplyAnimationClock(TranslateTransform.YProperty, driftY);
                return;
            }
            // It stays where it is, and goes on from there later.
            double x = driftMove.X, y = driftMove.Y;
            driftAtX = DriftTime(driftX, 80); driftAtY = DriftTime(driftY, 58);
            driftMove.ApplyAnimationClock(TranslateTransform.XProperty, null);
            driftMove.ApplyAnimationClock(TranslateTransform.YProperty, null);
            driftMove.X = x; driftMove.Y = y;
            driftX = driftY = null;
        }

        /// How far into its there and back (of `loop` seconds) a clock is.
        static TimeSpan DriftTime(System.Windows.Media.Animation.AnimationClock c, double loop)
        {
            TimeSpan? t = c.CurrentTime;
            double half = loop / 2, now = t.HasValue ? t.Value.TotalSeconds : 0;
            // (CurrentTime goes up and back down; the way back is told from the global speed.)
            if (c.CurrentGlobalSpeed.HasValue && c.CurrentGlobalSpeed.Value < 0) now = loop - now;
            return TimeSpan.FromSeconds(Math.Max(0, Math.Min(now, 2 * half)));
        }

        T Part<T>(string name) where T : class
        {
            var o = w.FindName(name) as T;
            if (o == null) throw new InvalidOperationException("Main.xaml: falta " + name);
            return o;
        }

        // ---- Building ---------------------------------------------------------------------------

        /// For the checking modes (--snapshot): nothing is shown on Discord.
        public bool NoPresence;

        public Window Build(Settings settings, Hardware hardware)
        {
            s = settings;
            hw = hardware;
            using (Stream x = Assembly.GetExecutingAssembly().GetManifestResourceStream("Pasttelito.Main.xaml"))
                w = (Window)XamlReader.Load(x);

            root = Part<Grid>("Root"); titleBar = Part<Grid>("TitleBar");
            overlaySetup = Part<Grid>("OverlaySetup"); overlayCompile = Part<Grid>("OverlayCompile");
            overlaySettings = Part<Grid>("OverlaySettings"); overlayDialog = Part<Grid>("OverlayDialog");
            // A download's progress (started from Settings too) shows over Settings; a dialog over everything.
            Panel.SetZIndex(overlayCompile, 10);
            Panel.SetZIndex(overlayDialog, 20);
            artBg = Part<Image>("ArtBg");
            appIcon = Part<Border>("AppIcon"); logoBox = Part<Border>("LogoBox"); setupIcon = Part<Border>("SetupIcon");
            shaderCard = Part<Border>("ShaderCard");
            gameName = Part<TextBlock>("GameName"); gameSub = Part<TextBlock>("GameSub");
            qualityTitle = Part<TextBlock>("QualityTitle"); qualitySummary = Part<TextBlock>("QualitySummary");
            shaderTitle = Part<TextBlock>("ShaderTitle"); shaderText = Part<TextBlock>("ShaderText");
            shaderOkText = Part<TextBlock>("ShaderOkText"); linkCompileAgain = Part<TextBlock>("LinkCompileAgain");
            linkLog = Part<TextBlock>("LinkLog"); linkStop = Part<TextBlock>("LinkStop"); hwText = Part<TextBlock>("HwText");
            setupTitle = Part<TextBlock>("SetupTitle"); setupText = Part<TextBlock>("SetupText"); setupError = Part<TextBlock>("SetupError");
            compileTitle = Part<TextBlock>("CompileTitle"); compilePhase = Part<TextBlock>("CompilePhase");
            compilePercent = Part<TextBlock>("CompilePercent"); compileDetail = Part<TextBlock>("CompileDetail");
            compileNote = Part<TextBlock>("CompileNote"); settingsTitle = Part<TextBlock>("SettingsTitle");
            dialogTitle = Part<TextBlock>("DialogTitle"); dialogText = Part<TextBlock>("DialogText");
            qualityPills = Part<WrapPanel>("QualityPills");
            shaderOk = Part<StackPanel>("ShaderOk"); settingsBody = Part<StackPanel>("SettingsBody");
            btnSettings = Part<Button>("BtnSettings"); btnMin = Part<Button>("BtnMin"); btnClose = Part<Button>("BtnClose");
            btnCompile = Part<Button>("BtnCompile"); btnPlay = Part<Button>("BtnPlay");
            btnPickGame = Part<Button>("BtnPickGame"); btnPickVictory = Part<Button>("BtnPickVictory");
            btnCompileLog = Part<Button>("BtnCompileLog"); btnCompileCancel = Part<Button>("BtnCompileCancel");
            btnSettingsDone = Part<Button>("BtnSettingsDone");
            dialogYes = Part<Button>("DialogYes"); dialogNo = Part<Button>("DialogNo");
            compileBar = Part<ProgressBar>("CompileBar");

            BitmapSource icon = Resource("Pasttelito.icon.png");
            if (icon != null)
            {
                w.Icon = icon;
                appIcon.Background = new ImageBrush(icon) { Stretch = Stretch.UniformToFill };
                setupIcon.Background = new ImageBrush(icon) { Stretch = Stretch.UniformToFill };
            }

            // Rounded window: what is inside is cut to the frame's corners.
            root.SizeChanged += (o, e) =>
                root.Clip = new RectangleGeometry(new Rect(0, 0, root.ActualWidth, root.ActualHeight), 15, 15);
            titleBar.MouseLeftButtonDown += (o, e) => { if (e.ButtonState == MouseButtonState.Pressed) { try { w.DragMove(); } catch (InvalidOperationException) { } } };
            btnMin.Click += (o, e) => w.WindowState = WindowState.Minimized;
            btnClose.Click += (o, e) => w.Close();
            btnSettings.Click += (o, e) => OpenSettings();
            btnSettingsDone.Click += (o, e) => CloseSettings();
            btnPlay.Click += (o, e) => Play();
            btnCompile.Click += (o, e) => AskCompile();
            linkCompileAgain.MouseLeftButtonUp += (o, e) => AskCompile();
            linkLog.MouseLeftButtonUp += (o, e) => OpenLatestLog();
            linkStop.MouseLeftButtonUp += (o, e) => AskStop();
            btnPickGame.Click += (o, e) => PickGame();
            btnPickVictory.Click += (o, e) => PickVictory();
            btnCompileCancel.Click += (o, e) => AskCancelCompile();
            btnCompileLog.Click += (o, e) => OpenFile(tool != null ? toolLog : compileLog ?? Game.ConsoleLog(s, true));
            dialogYes.Click += (o, e) => CloseDialog(true);
            dialogNo.Click += (o, e) => CloseDialog(false);
            f1Hint = Part<TextBlock>("F1Hint"); f3Hint = Part<TextBlock>("F3Hint");
            // A screen smaller than the window (1366x768 at 125 %, 1080p at 175 %): the whole window, smaller.
            double fit = Math.Min(1, Math.Min(SystemParameters.WorkArea.Width / w.Width, SystemParameters.WorkArea.Height / w.Height));
            if (fit < 1)
            {
                w.Width *= fit; w.Height *= fit;
                ((FrameworkElement)w.Content).LayoutTransform = new ScaleTransform(fit, fit);
            }
            w.StateChanged += (o, e) => UpdateDrift();
            w.Activated += (o, e) => UpdateDrift();
            w.Deactivated += (o, e) => UpdateDrift();
            w.KeyDown += OnKey;
            w.Closing += OnClosing;
            w.Activated += (o, e) => { if (!running && !compiling) RefreshShaderAsync(); };

            Texts();
            Refresh();
            RefreshShaderAsync();
            StartDrift();
            updateBadge = Part<Border>("UpdateBadge");
            updateBadgeText = Part<TextBlock>("UpdateBadgeText");
            updateBadge.MouseLeftButtonUp += (o, e) => { if (newer != null) AskUpdate(newer); };
            // A quiet look for a new version, once a day at most (and at every start while the last look
            // found one not installed yet, so that its notice is not lost).
            System.Version seen;
            bool waiting = System.Version.TryParse(s.Get("UpdateSeen", ""), out seen) && seen > Updater.Current;
            DateTime last;
            if (waiting || !DateTime.TryParse(s.Get("UpdateChecked", ""), System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.RoundtripKind, out last)
                || (DateTime.UtcNow - last).TotalHours >= 24 || Environment.GetEnvironmentVariable("PASTTELITO_UPDATE_FEED") != null)
                CheckUpdates(false);
            // The first time it opens: offer the desktop shortcut (once; Settings has the button too).
            // (Before it, once: our own victory folder made from the old shared one.)
            w.ContentRendered += (o, e) => MakeOwnHome(FirstRun);
            if (!NoPresence) StartPresence();

            timer = new DispatcherTimer(DispatcherPriority.Background);
            timer.Interval = TimeSpan.FromMilliseconds(1000);
            timer.Tick += (o, e) => Tick();
            timer.Start();
            return w;
        }

        static BitmapSource Resource(string name)
        {
            try
            {
                using (Stream st = Assembly.GetExecutingAssembly().GetManifestResourceStream(name))
                {
                    if (st == null) return null;
                    var b = new BitmapImage();
                    b.BeginInit();
                    b.CacheOption = BitmapCacheOption.OnLoad;
                    b.StreamSource = st;
                    b.EndInit();
                    b.Freeze();
                    return b;
                }
            }
            catch (Exception) { return null; }
        }

        static BitmapSource Picture(string path, int width)
        {
            if (path == null) return null;
            try
            {
                var b = new BitmapImage();
                b.BeginInit();
                b.CacheOption = BitmapCacheOption.OnLoad; // the game's file is not kept open
                b.UriSource = new Uri(path, UriKind.Absolute);
                if (width > 0) b.DecodePixelWidth = width;
                b.EndInit();
                b.Freeze();
                return b;
            }
            catch (Exception) { return null; }
        }

        void Texts()
        {
            btnSettings.ToolTip = L.T("Ajustes", "Settings");
            btnMin.ToolTip = L.T("Minimizar", "Minimize");
            btnClose.ToolTip = L.T("Cerrar", "Close");
            qualityTitle.Text = L.T("CALIDAD", "QUALITY");
            linkLog.Text = L.T("Ver registro", "View log");
            linkStop.Text = L.T("Cerrar el juego", "Close the game");
            f1Hint.Text = L.T("en el juego: ajustes (DLSS, frame gen, FPS, imagen...)", "in the game: settings (DLSS, frame gen, FPS, picture...)");
            f3Hint.Text = L.T("estadísticas", "stats");
            linkCompileAgain.Text = L.T("Compilar otra vez", "Make again");
            setupTitle.Text = L.T("Agrega tu juego", "Add your game");
            setupText.Text = L.T("Elige el archivo " + Game.TitleExe + " de tu copia del juego (la carpeta del juego). El launcher no copia ni cambia nada en ella: solo la lee.",
                                 "Pick the " + Game.TitleExe + " file of your copy of the game (the game's folder). The launcher copies and changes nothing in it: it only reads it.");
            btnPickGame.Content = L.T("Elegir el juego…", "Pick the game…");
            btnPickVictory.Content = L.T("Buscar victory.exe…", "Find victory.exe…");
            compileTitle.Text = L.T("Compilando shaders", "Making shaders");
            compileNote.Text = CompileNoteText;
            btnCompileLog.Content = L.T("Ver detalles", "Details");
            btnCompileCancel.Content = L.T("Cancelar", "Cancel");
            settingsTitle.Text = L.T("Ajustes", "Settings");
            btnSettingsDone.Content = L.T("Listo", "Done");
        }

        // ---- Main screen --------------------------------------------------------------------------

        bool GameReady
        {
            get { string why; return Game.IsGameFolder(s.GameDir, out why) && victory != null; }
        }

        void Refresh()
        {
            victory = Game.FindVictory(s);
            string why;
            bool gameOk = Game.IsGameFolder(s.GameDir, out why);
            if (!gameOk || victory == null)
            {
                overlaySetup.Visibility = Visibility.Visible;
                btnPickVictory.Visibility = gameOk && victory == null ? Visibility.Visible : Visibility.Collapsed;
                if (gameOk && victory == null)
                {
                    setupError.Text = L.T("Falta victory.exe junto al launcher. Descarga el launcher completo (con victory.exe) o búscalo.",
                                          "victory.exe is missing beside the launcher. Get the whole launcher (with victory.exe) or find it.");
                    setupError.Visibility = Visibility.Visible;
                }
            }
            else
            {
                overlaySetup.Visibility = Visibility.Collapsed;
                setupError.Visibility = Visibility.Collapsed;
            }

            var info = TitleInfo.Read(s.GameDir);
            gameName.Text = info.Name.Length > 0 ? info.Name : L.T("Tu juego", "Your game");
            gameSub.Text = "Xbox Series" + (info.Version.Length > 0 ? "  ·  v" + info.Version : "") + "  ·  VIctory-NVIDIA";
            artBg.Source = Picture(Game.Art(s, "xbs_splash.png"), 1920) ?? Resource("Pasttelito.icon.png");
            BitmapSource logo = Picture(Game.Art(s, "xbs_logo_480.png"), 240);
            logoBox.Background = logo != null ? (Brush)new ImageBrush(logo) { Stretch = Stretch.UniformToFill } : new SolidColorBrush(Color.FromRgb(0x2A, 0x1D, 0x47));

            BuildQuality();
            ShowShader();
            ShowPlay();
            hwText.Text = hw.Summary;
            hwText.ToolTip = string.Format(L.T("Gráfica: {0} ({1:0.#} GB)\nDriver: {2}\nRAM: {3:0} GB · RAM + archivo de paginación: {4:0} GB\nWindows: compilación {5}",
                                               "Graphics: {0} ({1:0.#} GB)\nDriver: {2}\nRAM: {3:0} GB · RAM + page file: {4:0} GB\nWindows: build {5}"),
                                           hw.GpuName, hw.VramGb, hw.DriverVersion, hw.RamGb, hw.CommitLimitGb, hw.WindowsBuild);
        }

        static readonly string[][] Qualities =
        {
            new[] { "540", "540p", "Más rápido", "Fastest" },
            new[] { "720", "720p", "Equilibrado", "Balanced" },
            new[] { "1440", "1440p", "Series X", "Series X" },
        };

        void BuildQuality()
        {
            qualityPills.Children.Clear();
            string now = s.QualityPreset;
            foreach (string[] q in Qualities)
            {
                string value = q[0];
                var content = new StackPanel { Orientation = Orientation.Vertical, MinWidth = 76 };
                content.Children.Add(new TextBlock { Text = q[1], FontSize = 17, FontWeight = FontWeights.Bold, HorizontalAlignment = HorizontalAlignment.Center });
                content.Children.Add(new TextBlock { Text = L.T(q[2], q[3]), FontSize = 11.5, Opacity = 0.8, HorizontalAlignment = HorizontalAlignment.Center });
                var rb = new RadioButton { Content = content, GroupName = "quality", IsChecked = now == value, Padding = new Thickness(12, 8, 12, 8) };
                rb.Style = (Style)w.FindResource("Pill");
                if (value == "1440" && hw.VramGb > 0 && hw.VramGb < 11.5)
                    rb.ToolTip = L.T("Series X a 1440p necesita mucha memoria de vídeo: con menos de 12 GB puede ir lento o cerrarse.",
                                     "Series X at 1440p needs a lot of video memory: under 12 GB it may be slow or close.");
                rb.Checked += (o, e) => { s.ApplyQuality(value); s.Set("EditedAt", DateTime.UtcNow.Ticks.ToString()); SaveQuietly(); ShowSummary(); w.Dispatcher.BeginInvoke(new Action(BuildQuality)); };
                qualityPills.Children.Add(rb);
            }
            if (now.Length == 0)
            {
                // A choice from Settings or F1 that is none of the three (Series X 4K, Balanced, Ultra
                // Performance...): shown selected as what it is, so the main screen always shows it.
                int[] z = Sizes();
                var content = new StackPanel { Orientation = Orientation.Vertical, MinWidth = 76 };
                string label = s.Console != "series-x" ? z[3] + "p" : s.XRes == "4k" ? "4K" : s.XRes == "1080to1440" ? "1080→1440" : "1440p";
                content.Children.Add(new TextBlock { Text = label, FontSize = 17, FontWeight = FontWeights.Bold, HorizontalAlignment = HorizontalAlignment.Center });
                content.Children.Add(new TextBlock { Text = L.T("Personalizado", "Custom"), FontSize = 11.5, Opacity = 0.8, HorizontalAlignment = HorizontalAlignment.Center });
                var rb = new RadioButton { Content = content, GroupName = "quality", IsChecked = true, Padding = new Thickness(12, 8, 12, 8) };
                rb.Style = (Style)w.FindResource("Pill");
                rb.ToolTip = L.T("Elegido en Ajustes o en el menú F1.", "Chosen in Settings or in the F1 menu.");
                qualityPills.Children.Add(rb);
            }
            ShowSummary();
        }

        /// The picture's and the scene's size this start gets (what the game's log prints as
        /// "display ... scene ..."): the scene is DLSS's share of the picture (crates\victory-gpu\
        /// src\streamline\plan.rs `render_size`); without DLSS, Series S draws the game's 720 and
        /// Series X its picture (1080 for 1080p to 1440p). apps\victory\src\run.rs.
        int[] Sizes()
        {
            int ow = 1920, oh = 1080;
            if (s.Console == "series-x") { if (s.XRes == "4k") { ow = 3840; oh = 2160; } else { ow = 2560; oh = 1440; } }
            bool dlss = s.Dlss != "off" && hw.IsNvidiaRtx && Game.FindStreamline(s, victory) != null;
            double k = !dlss ? 0 : s.Dlss == "dlaa" ? 1.0 : s.Dlss == "quality" ? 2.0 / 3.0 : s.Dlss == "balanced" ? 0.58
                     : s.Dlss == "ultraperformance" ? 1.0 / 3.0 : 0.5;
            if (dlss) return new[] { ow, oh, (int)(float)(ow * (float)k), (int)(float)(oh * (float)k) };
            if (s.Console == "series-s") return new[] { ow, oh, 1280, 720 };
            if (s.XRes == "1080to1440") return new[] { ow, oh, 1920, 1080 };
            return new[] { ow, oh, ow, oh };
        }

        static string DlssName(string mode)
        {
            switch (mode)
            {
                case "dlaa": return L.T("DLAA (nativo)", "DLAA (native)");
                case "quality": return L.T("Calidad", "Quality");
                case "balanced": return L.T("Equilibrado", "Balanced");
                case "performance": return L.T("Rendimiento", "Performance");
                case "ultraperformance": return L.T("Ultra rendimiento", "Ultra performance");
                default: return L.T("Apagado", "Off");
            }
        }

        void ShowSummary()
        {
            var parts = new List<string>();
            if (s.Console == "series-x")
                parts.Add("Series X " + (s.XRes == "4k" ? "4K" : s.XRes == "1080to1440" ? "1080p→1440p" : "1440p"));
            else parts.Add("Series S");
            bool dlssFiles = Game.FindStreamline(s, victory) != null;
            if (s.Dlss == "off") parts.Add(L.T("sin DLSS", "no DLSS"));
            else if (!hw.IsNvidiaRtx) parts.Add(L.T("escalado del juego (sin DLSS en esta gráfica)", "the game's upscaling (no DLSS on this card)"));
            else parts.Add("DLSS " + DlssName(s.Dlss) + (dlssFiles ? "" : L.T(" (faltan los archivos)", " (files missing)")));
            if (s.FrameGen > 0) parts.Add(L.T("Frame gen ", "Frame gen ") + s.FrameGen + "x");
            parts.Add(s.Fps >= 1000 ? L.T("FPS sin límite", "no FPS cap") : s.Fps + " FPS máx.");
            int[] z = Sizes();
            parts.Add(string.Format(L.T("imagen {0}×{1}, escena {2}×{3}", "picture {0}×{1}, scene {2}×{3}"), z[0], z[1], z[2], z[3]));
            string text = string.Join("  ·  ", parts.ToArray());
            if (s.QualityPreset.Length == 0) text = L.T("Personalizado: ", "Custom: ") + text;
            qualitySummary.Text = text;
        }

        void ShowShader()
        {
            bool show = shader.Needed && GameReady && shaderKnown;
            shaderCard.Visibility = show ? Visibility.Visible : Visibility.Collapsed;
            shaderOk.Visibility = !show && GameReady && shaderKnown ? Visibility.Visible : Visibility.Collapsed;
            shaderTitle.Text = shader.FirstTime ? L.T("Compilar shaders (opcional)", "Make shaders (optional)")
                                                : L.T("Shaders nuevos por compilar (opcional)", "New shaders to make (optional)");
            shaderText.Text = shader.Reason;
            btnCompile.Content = L.T("Compilar", "Make");
            btnCompile.IsEnabled = !running && !compiling;
            shaderOkText.Text = L.T("Shaders al día", "Shaders up to date");
            linkCompileAgain.Visibility = running || compiling ? Visibility.Collapsed : Visibility.Visible;
        }

        void ShowPlay()
        {
            if (compiling) { btnPlay.Content = L.T("COMPILANDO…", "MAKING SHADERS…"); btnPlay.IsEnabled = false; }
            else if (running) { btnPlay.Content = L.T("EN JUEGO", "PLAYING"); btnPlay.IsEnabled = false; }
            else if (Starting) { btnPlay.Content = L.T("ABRIENDO…", "STARTING…"); btnPlay.IsEnabled = false; }
            else { btnPlay.Content = L.T("JUGAR", "PLAY"); btnPlay.IsEnabled = GameReady && tool == null; }
            linkStop.Visibility = running ? Visibility.Visible : Visibility.Collapsed;
        }

        bool Starting { get { return (DateTime.Now - startedAt).TotalSeconds < 25 && started != null; } }

        void RefreshShaderAsync()
        {
            if (shaderChecking || !GameReady || OwnHome.Busy) return;
            shaderChecking = true;
            var settingsNow = s; var victoryNow = victory; var hwNow = hw;
            // (Back on the window's thread through its dispatcher: there is no synchronization
            // context yet while the window is being built.)
            Dispatcher ui = w.Dispatcher;
            Task.Factory.StartNew(() => ShaderState.Check(settingsNow, victoryNow, hwNow)).ContinueWith(t =>
            {
                ShaderState result = t.Exception == null ? t.Result : null;
                ui.BeginInvoke(new Action(() =>
                {
                    shaderChecking = false;
                    if (result != null) { shader = result; shaderKnown = true; }
                    ShowShader();
                }));
            });
        }

        bool shortcutOffered;

        void OfferShortcut()
        {
            if (shortcutOffered) return;
            shortcutOffered = true;
            if (s.Get("ShortcutAsked", "") == "1") return;
            if (Shortcut.OnDesktop()) { s.Set("ShortcutAsked", "1"); SaveQuietly(); return; }
            if (overlayDialog.Visibility == Visibility.Visible) return; // something else is being asked: next time
            s.Set("ShortcutAsked", "1");
            SaveQuietly();
            ShortcutDialog();
        }

        void ShortcutDialog()
        {
            Ask(L.T("¿Acceso directo en el escritorio?", "Desktop shortcut?"),
                L.T("Para abrir ItsNotPasttelito VI desde el escritorio. Siempre puedes crearlo después en Ajustes → Launcher.",
                    "To open ItsNotPasttelito VI from the desktop. You can always make it later in Settings → Launcher."),
                L.T("Crear", "Create"), L.T("Ahora no", "Not now"), MakeShortcut, null);
        }

        void MakeShortcut()
        {
            try { Shortcut.Create(); }
            catch (Exception e)
            {
                Message(L.T("No se pudo crear el acceso directo", "The shortcut could not be made"), e.Message);
            }
        }

        void SaveQuietly()
        {
            try { s.Save(); }
            catch (Exception e) { Message(L.T("No se pudieron guardar los ajustes", "The settings could not be saved"), e.Message); }
        }

        // ---- First start ----------------------------------------------------------------------------

        void PickGame()
        {
            var d = new Microsoft.Win32.OpenFileDialog();
            d.Title = L.T("Elige " + Game.TitleExe, "Pick " + Game.TitleExe);
            d.Filter = Game.TitleExe + "|" + Game.TitleExe;
            d.CheckFileExists = true;
            if (s.GameDir.Length > 0 && Directory.Exists(s.GameDir)) d.InitialDirectory = s.GameDir;
            if (d.ShowDialog(w) != true) return;
            string dir = Path.GetDirectoryName(d.FileName);
            string why;
            if (!Game.IsGameFolder(dir, out why))
            {
                setupError.Text = why;
                setupError.Visibility = Visibility.Visible;
                return;
            }
            s.GameDir = dir;
            SaveQuietly();
            Refresh();
            RefreshShaderAsync();
        }

        void PickVictory()
        {
            var d = new Microsoft.Win32.OpenFileDialog();
            d.Title = L.T("Elige victory.exe", "Pick victory.exe");
            d.Filter = L.T("Programas", "Programs") + " (*.exe)|*.exe";
            d.CheckFileExists = true;
            if (d.ShowDialog(w) != true) return;
            s.Set("VictoryExe", d.FileName);
            SaveQuietly();
            Refresh();
            RefreshShaderAsync();
        }

        // ---- Playing ----------------------------------------------------------------------------------

        void Play()
        {
            if (running || compiling || !GameReady || OtherGame()) return;
            BeforeStart(Play2);
        }

        /// Another victory.exe (VIctory-NVIDIA's, or a copy of ours elsewhere) is open: two games at once
        /// do not fit in memory. Says so.
        bool OtherGame()
        {
            if (!OwnHome.GameRunning()) return false;
            Message(L.T("Ya hay un juego abierto", "A game is already open"),
                    L.T("Hay otro VIctory abierto en este PC. Ciérralo antes de jugar desde aquí: dos a la vez no caben en la memoria.",
                        "Another VIctory is open on this PC. Close it before playing from here: two at once do not fit in memory."));
            return true;
        }

        /// Before any start (PLAY, or making the shaders, which starts the game when it ends): NVIDIA's
        /// DLSS files and, where frame generation would use it, AMD's FSR 3 — asked here, in the window,
        /// so victory.exe never asks in a console of its own (Game.NvidiaDeclined).
        void BeforeStart(Action then)
        {
            if (hw.IsNvidiaRtx && s.Dlss != "off" && Game.FindStreamline(s, victory) == null && !File.Exists(Game.NvidiaDeclined))
            {
                Ask(L.T("Activar DLSS de NVIDIA", "Turn on NVIDIA DLSS"),
                    string.Format(L.T(
                        "Tu gráfica ({0}) tiene DLSS: el juego se ve más nítido y va más fluido{1}.\n\n" +
                        "Para usarlo hacen falta unos archivos de NVIDIA (unos 70 MB) que el launcher no puede traer incluidos por su licencia. " +
                        "Se descargan una sola vez desde el GitHub oficial de NVIDIA (github.com/NVIDIA-RTX/Streamline) y se quedan en tu PC.\n\n" +
                        "Si eliges \"Ahora no\", el juego funciona igual, con su propio escalado y sin frame generation de NVIDIA. Puedes descargarlos cuando quieras en Ajustes.",
                        "Your card ({0}) has DLSS: the game looks sharper and runs smoother{1}.\n\n" +
                        "It needs a few NVIDIA files (about 70 MB) the launcher may not include, by NVIDIA's licence. " +
                        "They come once from NVIDIA's official GitHub (github.com/NVIDIA-RTX/Streamline) and stay on your PC.\n\n" +
                        "With \"Not now\" the game still runs, with its own upscaling and no NVIDIA frame generation. You can get them any time in Settings."),
                        hw.GpuName, hw.HasDlssFrameGen ? L.T(", y con frame generation muestra fotogramas extra", ", and frame generation shows extra frames") : ""),
                    L.T("Descargar e instalar (recomendado)", "Download and install (recommended)"), L.T("Ahora no", "Not now"),
                    () => GetTool("get-dlss", L.T("Instalando DLSS de NVIDIA", "Installing NVIDIA DLSS"), 70,
                                  () => BeforeStart(then), Game.NvidiaDeclined),
                    () => { Game.Decline(Game.NvidiaDeclined, "get-dlss"); BeforeStart(then); });
                dialogEscOnlyCloses = true;
                return;
            }
            bool fsrUsed = s.FrameGen > 0 && s.Dlss != "off" && (s.FgType == "fsr" || s.FgType == "fsr4" || !hw.HasDlssFrameGen);
            if (fsrUsed && Game.FindFsr(victory) == null && !File.Exists(Game.AmdDeclined))
            {
                Ask(L.T("Activar frame generation (FSR 3 de AMD)", "Turn on frame generation (AMD FSR 3)"),
                    L.T("Tienes frame generation encendido. En tu gráfica funciona con FSR 3 de AMD (2x): muestra fotogramas extra y el juego se ve más fluido.\n\n" +
                        "Hacen falta unos archivos de AMD (unos 30 MB) que el launcher no puede traer incluidos por su licencia. " +
                        "Se descargan una sola vez desde el GitHub oficial de AMD (FidelityFX SDK) y se quedan en tu PC.\n\n" +
                        "Si eliges \"Ahora no\", el juego funciona igual, sin frame generation. Puedes descargarlos cuando quieras en Ajustes.",
                        "Frame generation is on. On your card it runs with AMD's FSR 3 (2x): extra frames, so the game looks smoother.\n\n" +
                        "It needs a few AMD files (about 30 MB) the launcher may not include, by AMD's licence. " +
                        "They come once from AMD's official GitHub (FidelityFX SDK) and stay on your PC.\n\n" +
                        "With \"Not now\" the game still runs, without frame generation. You can get them any time in Settings."),
                    L.T("Descargar e instalar (recomendado)", "Download and install (recommended)"), L.T("Ahora no", "Not now"),
                    () => GetTool("get-fsr", L.T("Instalando FSR 3 de AMD", "Installing AMD FSR 3"), 30,
                                  () => BeforeStart(then), Game.AmdDeclined),
                    () => { Game.Decline(Game.AmdDeclined, "get-fsr"); BeforeStart(then); });
                dialogEscOnlyCloses = true;
                return;
            }
            if (s.Get("FirstPlayNotice", "") != "1")
            {
                // Once: what to expect from an experimental layer, and what helps.
                s.Set("FirstPlayNotice", "1"); SaveQuietly();
                Ask(NoticeTitle, NoticeText,
                    L.T("Entendido, ¡a jugar!", "Got it, let's play!"), null, then, null);
                return;
            }
            then();
        }

        /// The notice before the first play (also the snapshot "notice").
        static string NoticeTitle { get { return L.T("Antes de jugar: es experimental", "Before you play: it is experimental"); } }
        static string NoticeText { get { return
                L.T("• Algunas escenas pueden no cargar bien, sobre todo la primera vez que ves una zona o una cinemática: puede ir lento, a tirones, o verse mal un momento (caras que no salen, texturas negras o borrosas). Cuánto, depende de tus componentes (gráfica, memoria, procesador).\n\n" +
                        "• De vez en cuando tendrás que compilar los shaders de las zonas nuevas: al cerrar el juego, el launcher te avisa si hay. Pulsa \"Compilar\" y esas zonas irán mejor. Si se pone lento o las texturas no cargan, cierra y compila de nuevo.\n\n" +
                        "• Dentro del juego, F1 abre el menú con muchos más ajustes, y F3 las estadísticas.\n\n" +
                        "• Se está trabajando en muchas mejoras: el launcher te avisará de cada actualización (Ajustes → Actualizaciones). Novedades y ayuda en nuestro Discord (Ajustes → Comunidad).",
                        "• Some scenes may not load well, above all the first time you see a place or a cutscene: it may be slow, stutter, or look wrong for a moment (faces missing, black or blurry textures). How much depends on your parts (graphics card, memory, processor).\n\n" +
                        "• Now and then you will need to make the shaders of new places: when you close the game, the launcher tells you if there are any. Press \"Make\" and those places run better. If it gets slow or textures do not load, close the game and make them again.\n\n" +
                        "• In the game, F1 opens a menu with many more settings, and F3 the stats.\n\n" +
                        "• Many improvements are being worked on: the launcher tells you of every update (Settings → Updates). News and help on our Discord (Settings → Community).");
            } }

        /// PLAY plays at once: the shaders are made while playing; making them first is the "Make"
        /// button's, never asked here. Only with frame generation on, victory.exe itself makes them
        /// before the first start of a new victory.exe (play.rs `prepare`): WatchOwnPreload shows
        /// that, and its "Cancel" plays at once (victory.exe does it only once).
        void Play2()
        {
            Launch(false);
        }

        void Launch(bool preload)
        {
            try
            {
                s.Sanitize(hw);
                started = Game.Start(s, victory, preload);
                startedAt = lastSeen = DateTime.Now;
                wasRunning = true; // (so a start that ends at once is noticed too)
                raised.Clear();
                compileLog = Game.ConsoleLog(s, preload);
                logPos = 0; logRest = "";
                watchOwnPreload = !preload && !s.ShowConsole;
                if (!preload && s.Get("MinimizeOnPlay", "1") == "1") MinimizeSoon();
            }
            catch (Exception e)
            {
                Message(L.T("No se pudo abrir el juego", "The game could not be started"), e.Message);
                started = null;
            }
            ShowPlay();
        }

        void MinimizeSoon()
        {
            var t = new DispatcherTimer { Interval = TimeSpan.FromSeconds(4) };
            t.Tick += (o, e) => { t.Stop(); if ((running || Starting) && !compiling) w.WindowState = WindowState.Minimized; };
            t.Start();
        }

        void AskStop()
        {
            if (!running) return;
            Ask(L.T("¿Cerrar el juego?", "Close the game?"),
                L.T("Se cierra al momento: lo que no hayas guardado en el juego se pierde.", "It closes at once: what you did not save in the game is lost."),
                L.T("Cerrar el juego", "Close the game"), L.T("Volver", "Back"),
                () =>
                {
                    foreach (Process p in Game.Running(victory)) { Game.KillTree(p); p.Dispose(); }
                    if (started != null) Game.KillTree(started);
                }, null);
        }

        // ---- The clock: is the game running, how is the compile going -----------------------------------

        void Tick()
        {
            List<Process> procs = Game.Running(victory);
            // (The fingerprint question is this same victory.exe, some seconds at the first start.)
            int asking = ShaderState.AskingPid;
            procs.RemoveAll(p => { if (p.Id != asking) return false; p.Dispose(); return true; });
            bool alive = procs.Count > 0 || (started != null && !HasExited(started) && !compiling);
            if (alive) { lastSeen = DateTime.Now; restartChecked = false; }
            else if (wasRunning && !restartChecked)
            {
                // A restart (F1's SAVE AND RESTART, the first start's warm-up) leaves a few seconds with no
                // game process; the game writes "settings menu: restarting" in its log just before. Without
                // that line the game was closed: say so at once.
                restartChecked = true;
                restartComing = Game.RestartAnnounced();
            }
            running = alive || (wasRunning && restartComing && (DateTime.Now - lastSeen).TotalSeconds < 20);
            if (running && !compiling && s.Priority != "normal")
            {
                foreach (Process p in procs)
                {
                    if (raised.Contains(p.Id)) continue;
                    raised.Add(p.Id);
                    try { p.PriorityClass = s.Priority == "high" ? ProcessPriorityClass.High : ProcessPriorityClass.AboveNormal; }
                    catch (Exception) { }
                }
            }
            foreach (Process p in procs) p.Dispose();

            if (watchOwnPreload) WatchOwnPreload();
            if (compiling) CompileTick();
            UpdatePresence();
            if (tool != null) { if (HasExited(tool)) ToolEnded(); else ToolProgress(); }

            if (wasRunning && !running && !compiling)
            {
                // The game closed: what F1 changed comes back, and new places may want shaders.
                Game.PullMenu(s, hw);
                SaveQuietly();
                BuildSettingsLater(); // (an open Settings page shows what F1 changed)
                bool early = (lastSeen - startedAt).TotalSeconds < 40 && startedAt > DateTime.MinValue;
                int exit = 0;
                try { if (started != null && started.HasExited) exit = started.ExitCode; } catch (Exception) { }
                started = null;
                string asked = Game.TakeRestartRequest();
                if (asked == "restart") exit = Game.RestartExit;
                else if (asked == "preload") exit = Game.RestartPreloadExit;
                if (exit == Game.RestartExit || exit == Game.RestartPreloadExit)
                {
                    // F1's SAVE AND RESTART (or PRELOAD SHADERS): started again from here, with what F1
                    // saved (just read back), no console; the preload as the "Make" button does it.
                    startedAt = DateTime.MinValue;
                    wasRunning = false;
                    Refresh();
                    if (exit == Game.RestartPreloadExit)
                    {
                        if (w.WindowState == WindowState.Minimized) w.WindowState = WindowState.Normal;
                        BeforeStart(StartCompile);
                    }
                    // (Through BeforeStart: DLSS turned on in F1 without NVIDIA's files is offered here.)
                    else BeforeStart(() => Launch(false));
                    return;
                }
                if (w.WindowState == WindowState.Minimized) w.WindowState = WindowState.Normal;
                w.Activate();
                Refresh();
                RefreshShaderAsync();
                bool crashed = Report.CrashedSince(s, startedAt);
                if (early || crashed)
                {
                    // Closed right after starting, or by a crash: what it printed, and a short report to share
                    // (the crash first: a chat shows only the beginning of a long paste).
                    string log = Game.ConsoleLog(s, false);
                    Ask(crashed ? L.T("El juego se cerró por un error", "The game closed with an error")
                                : L.T("El juego se cerró al empezar", "The game closed right after starting"),
                        (File.Exists(log) && new FileInfo(log).Length > 0 ? LogTail(log, 8) + "\n\n" : "")
                        + L.T("Si pides ayuda, comparte el informe: lleva el error al principio y es corto.",
                              "If you ask for help, share the report: the error comes first and it is short."),
                        L.T("Copiar informe", "Copy report"), L.T("Cerrar", "Close"), CopyReport, null);
                }
                startedAt = DateTime.MinValue;
            }
            bool closedNow = wasRunning && !running;
            wasRunning = running;
            UpdateDrift();
            ShowPlay();
            if (closedNow) RepaintSoon();
            ShowShader();
        }

        bool restartChecked, restartComing;

        /// A window with see-through edges, back from minimized, may keep its old picture until something
        /// moves on it: draw it again now and a moment later.
        void RepaintSoon()
        {
            w.InvalidateVisual(); w.UpdateLayout();
            var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(400) };
            t.Tick += (o, e) => { t.Stop(); ShowPlay(); w.InvalidateVisual(); w.UpdateLayout(); };
            t.Start();
        }

        static bool HasExited(Process p)
        {
            try { return p.HasExited; } catch (Exception) { return true; }
        }

        // ---- Making shaders ------------------------------------------------------------------------------

        void AskCompile()
        {
            if (running || compiling || !GameReady || OtherGame()) return;
            Ask(L.T("Compilar shaders", "Make shaders"),
                L.T("Se traducen los shaders del juego y se preparan los gráficos de las zonas que ya visitaste, para que no haya tirones. Usa todo el procesador un rato (la primera vez puede ser bastante) y al terminar se abre el juego.",
                    "The game's shaders are translated and the pipelines of the places you visited are made, so there is no stutter. It uses the whole processor for a while (the first time can be long) and the game starts when it ends."),
                L.T("Compilar y jugar", "Make and play"), L.T("Ahora no", "Not now"),
                () => BeforeStart(StartCompile), null);
        }

        /// The log being followed (a preload's own, or a start's that makes them first), and whether
        /// the start that writes it may still say it makes the shaders first (WatchOwnPreload).
        string compileLog;
        bool watchOwnPreload, ownPreload;

        static string CompileNoteText { get { return
                L.T("Se hace con todos los núcleos del procesador: el PC puede ir lento mientras tanto. Lo hecho se guarda: si cancelas, la próxima vez sigue desde ahí. Al terminar se abre el juego.",
                    "It uses every processor core: the PC may be slow meanwhile. What is done is kept: cancelled, the next time goes on from there. When it ends, the game starts."); } }

        static string OwnPreloadNote { get { return
                L.T("Primer inicio de esta versión con frame gen: los shaders se preparan antes de abrir el juego, una sola vez. Puede tardar un buen rato; si prefieres jugar ya, pulsa Cancelar.",
                    "First start of this version with frame generation: the shaders are made before the game opens, once. It can take a good while; to play now instead, press Cancel."); } }

        void ShowCompileOverlay(bool own)
        {
            compiling = true; compileSucceeded = false; compileError = ""; warmFingerprint = "";
            ownPreload = own;
            compileBegan = phaseBegan = DateTime.Now;
            phase = 0; shadersDone = 0; shadersPercent = -1; pipeDone = 0; pipeTotal = 0; libDone = 0; libTotal = 0;
            int guess; shadersTotalGuess = int.TryParse(s.Get("ShaderTotal", "0"), out guess) ? guess : 0;
            compileNote.Text = own ? OwnPreloadNote : CompileNoteText;
            overlayCompile.Visibility = Visibility.Visible;
            btnCompileCancel.IsEnabled = true;
            ShowCompile();
        }

        /// A start without a preload that victory.exe makes the shaders first in all the same: the first
        /// of a new victory.exe with frame generation ready (play.rs `prepare`: that line, then "Log: ").
        void WatchOwnPreload()
        {
            if (compiling || started == null) { watchOwnPreload = false; return; }
            foreach (string raw in NewLogLines())
            {
                string line = raw.Trim();
                if (compiling) CompileLine(line);
                else if (line.StartsWith("First start of this version of victory.exe: every shader"))
                {
                    watchOwnPreload = false;
                    ShowCompileOverlay(true);
                    if (w.WindowState == WindowState.Minimized) w.WindowState = WindowState.Normal;
                    ShowPlay();
                }
                else if (line.StartsWith("Log: ")) { watchOwnPreload = false; return; }
            }
        }

        void StartCompile()
        {
            if (running || compiling) return;
            watchOwnPreload = false;
            compileLog = Game.ConsoleLog(s, true);
            logPos = 0; logRest = "";
            ShowCompileOverlay(false);
            try
            {
                s.Sanitize(hw);
                started = Game.Start(s, victory, true);
                startedAt = DateTime.Now;
            }
            catch (Exception e)
            {
                compiling = false;
                overlayCompile.Visibility = Visibility.Collapsed;
                Message(L.T("No se pudo empezar", "Could not start"), e.Message);
            }
            ShowPlay();
        }

        static readonly Regex ReShaders = new Regex(@"^(\d+) shaders in the cache, (?:file \d+ of \d+ \(\d+ %, (\d+) % of bytes\), )?\d+ s$");
        static readonly Regex ReShadersEnd = new Regex(@"^(\d+) shaders in the cache, (\d+) do not translate");
        static readonly Regex RePipeStart = new Regex(@"^(\d+) pipelines known, (\d+) made before (?:\(([0-9a-f]{16}),)?.*; (\d+) to make");
        static readonly Regex RePipe = new Regex(@"^(\d+) of (\d+), (\d+) s$");
        static readonly Regex RePipeEnd = new Regex(@"^(\d+) made in (\d+) s");
        static readonly Regex ReLibStart = new Regex(@"^into the pipeline library: (\d+) pipelines");
        static readonly Regex ReLib = new Regex(@"^(\d+) of (\d+) in the library");
        static readonly Regex ReLibEnd = new Regex(@"^(\d+) of (\d+) in the pipeline library in");
        static readonly Regex ReDone = new Regex(@"^Shaders preloaded in ([\d.]+) min");
        static readonly Regex ReStopped = new Regex(@"^The preload (stopped|did not start)");

        void CompileTick()
        {
            foreach (string line in NewLogLines()) CompileLine(line.Trim());
            if (compileSucceeded)
            {
                // Done: the game is starting in the same process.
                compiling = false;
                overlayCompile.Visibility = Visibility.Collapsed;
                ShaderState.MarkDone(s, victory, hw, warmFingerprint);
                shader = new ShaderState();
                shaderKnown = true;
                startedAt = DateTime.Now;
                if (s.Get("MinimizeOnPlay", "1") == "1") MinimizeSoon();
                ShowShader();
                return;
            }
            if (compileError.Length > 0 || (started != null && HasExited(started)))
            {
                compiling = false;
                startedAt = DateTime.MinValue; // (said here: not also as a game that closed at the start)
                wasRunning = false;
                overlayCompile.Visibility = Visibility.Collapsed;
                string tail = LogTail(compileLog, 6);
                Message(L.T("La compilación no terminó", "The shaders were not all made"),
                        L.T("Lo hecho se guarda; puedes volver a intentarlo. Últimas líneas:\n\n", "What was done is kept; you can try again. Last lines:\n\n") + tail);
                RefreshShaderAsync();
                return;
            }
            ShowCompile();
        }

        IEnumerable<string> NewLogLines()
        {
            var lines = new List<string>();
            try
            {
                using (var fs = new FileStream(compileLog, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                {
                    if (fs.Length < logPos) { logPos = 0; logRest = ""; }
                    fs.Seek(logPos, SeekOrigin.Begin);
                    var buf = new byte[Math.Min(fs.Length - logPos, 4 << 20)];
                    int got = fs.Read(buf, 0, buf.Length);
                    logPos += got;
                    string text = logRest + Encoding.UTF8.GetString(buf, 0, got);
                    // Lines end in \n; curl's progress and the like in \r.
                    string[] parts = text.Split('\n');
                    logRest = parts[parts.Length - 1];
                    for (int i = 0; i < parts.Length - 1; i++) lines.Add(parts[i].TrimEnd('\r'));
                }
            }
            catch (Exception) { }
            return lines;
        }

        void CompileLine(string line)
        {
            Match m;
            if ((m = ReShadersEnd.Match(line)).Success)
            {
                shadersDone = int.Parse(m.Groups[1].Value);
                s.Set("ShaderTotal", shadersDone.ToString());
                phase = 2; phaseBegan = DateTime.Now;
            }
            else if ((m = ReShaders.Match(line)).Success) { if (phase < 1) phase = 1; shadersDone = int.Parse(m.Groups[1].Value); if (m.Groups[2].Success) shadersPercent = int.Parse(m.Groups[2].Value); }
            else if ((m = RePipeStart.Match(line)).Success) { phase = 2; phaseBegan = DateTime.Now; warmFingerprint = m.Groups[3].Value; pipeTotal = int.Parse(m.Groups[4].Value); pipeDone = 0; }
            else if ((m = RePipe.Match(line)).Success) { pipeDone = int.Parse(m.Groups[1].Value); pipeTotal = Math.Max(pipeTotal, int.Parse(m.Groups[2].Value)); }
            else if ((m = RePipeEnd.Match(line)).Success) { pipeDone = pipeTotal; phase = 3; phaseBegan = DateTime.Now; }
            else if ((m = ReLibStart.Match(line)).Success) { phase = 3; phaseBegan = DateTime.Now; libTotal = int.Parse(m.Groups[1].Value); libDone = 0; }
            else if ((m = ReLibEnd.Match(line)).Success) { libDone = libTotal = int.Parse(m.Groups[2].Value); phase = 4; }
            else if ((m = ReLib.Match(line)).Success) { libDone = int.Parse(m.Groups[1].Value); libTotal = Math.Max(libTotal, int.Parse(m.Groups[2].Value)); }
            else if (ReDone.Match(line).Success) { compileSucceeded = true; phase = 4; }
            else if (ReStopped.Match(line).Success || line.StartsWith("Error:")) compileError = line;
        }

        void ShowCompile()
        {
            double p;
            string phaseText, detail;
            TimeSpan inPhase = DateTime.Now - phaseBegan;
            switch (phase)
            {
                case 0:
                    p = 0.005;
                    phaseText = L.T("Preparando…", "Getting ready…");
                    detail = "";
                    break;
                case 1:
                    p = shadersPercent >= 0 ? 0.25 * Math.Min(99, shadersPercent) / 100
                      : shadersTotalGuess > 0 ? 0.25 * Math.Min(0.99, shadersDone / (double)shadersTotalGuess)
                                              : 0.25 * (1 - Math.Exp(-shadersDone / 40000.0));
                    phaseText = L.T("Paso 1 de 3 · Traduciendo los shaders del juego", "Step 1 of 3 · Translating the game's shaders");
                    detail = string.Format(L.T("{0:N0} shaders", "{0:N0} shaders"), shadersDone);
                    break;
                case 2:
                    p = 0.25 + 0.65 * (pipeTotal > 0 ? pipeDone / (double)pipeTotal : 0);
                    phaseText = L.T("Paso 2 de 3 · Preparando los gráficos de las zonas que visitaste", "Step 2 of 3 · Making the pipelines of the places you visited");
                    detail = pipeTotal > 0 ? string.Format("{0:N0} / {1:N0}", pipeDone, pipeTotal) + Eta(pipeDone, pipeTotal, inPhase) : "";
                    break;
                case 3:
                    p = 0.90 + 0.10 * (libTotal > 0 ? libDone / (double)libTotal : 0);
                    phaseText = L.T("Paso 3 de 3 · Guardando lo que el juego usa al cargar", "Step 3 of 3 · Storing what the game uses while loading");
                    detail = libTotal > 0 ? string.Format("{0:N0} / {1:N0}", libDone, libTotal) + Eta(libDone, libTotal, inPhase) : "";
                    break;
                default:
                    p = 1;
                    phaseText = L.T("Listo. Abriendo el juego…", "Done. Starting the game…");
                    detail = "";
                    break;
            }
            compileBar.Value = Math.Max(0, Math.Min(1000, p * 1000));
            compilePercent.Text = ((int)(p * 100)) + " %";
            compilePhase.Text = phaseText;
            TimeSpan all = DateTime.Now - compileBegan;
            compileDetail.Text = detail + (detail.Length > 0 ? "  ·  " : "") + string.Format(L.T("{0} transcurrido", "{0} so far"), Clock(all));
        }

        static string Eta(int done, int total, TimeSpan spent)
        {
            if (done < 50 || total <= done || spent.TotalSeconds < 10) return "";
            double left = spent.TotalSeconds / done * (total - done);
            return "  ·  " + string.Format(L.T("quedan ~{0}", "~{0} left"), Clock(TimeSpan.FromSeconds(left)));
        }

        static string Clock(TimeSpan t)
        {
            if (t.TotalHours >= 1) return string.Format("{0} h {1:00} min", (int)t.TotalHours, t.Minutes);
            if (t.TotalMinutes >= 1) return string.Format("{0} min {1:00} s", (int)t.TotalMinutes, t.Seconds);
            return string.Format("{0} s", (int)t.TotalSeconds);
        }

        void AskCancelCompile()
        {
            if (!compiling) return;
            if (ownPreload)
            {
                // (victory.exe made its mark before it began: the next start plays at once.)
                Ask(L.T("¿Jugar sin compilar?", "Play without making the shaders?"),
                    L.T("Lo que ya está hecho se guarda. El juego se abre ya y los shaders que falten se compilan mientras juegas: la primera vez puede ir más lento. Puedes compilarlos cuando quieras con el botón del launcher.",
                        "What is done is kept. The game opens now and the shaders still missing are made while you play: the first time may be slower. You can make them any time with the launcher's button."),
                    L.T("Jugar ya", "Play now"), L.T("Seguir", "Keep going"),
                    () =>
                    {
                        if (!compiling) return; // (it ended meanwhile)
                        Game.KillTree(started);
                        foreach (Process p in Game.Running(victory)) { Game.KillTree(p); p.Dispose(); }
                        compiling = false;
                        started = null;
                        overlayCompile.Visibility = Visibility.Collapsed;
                        Launch(false);
                    }, null);
                return;
            }
            Ask(L.T("¿Cancelar la compilación?", "Cancel making shaders?"),
                L.T("Lo que ya está hecho se guarda y la próxima vez sigue desde ahí.", "What is done is kept and the next time goes on from there."),
                L.T("Cancelar compilación", "Cancel it"), L.T("Seguir", "Keep going"),
                () =>
                {
                    if (!compiling) return; // (it ended meanwhile: the game is opening)
                    Game.KillTree(started);
                    compiling = false;
                    started = null;
                    startedAt = DateTime.MinValue; // (cancelled: not a game that closed at the start)
                    wasRunning = false;
                    overlayCompile.Visibility = Visibility.Collapsed;
                    RefreshShaderAsync();
                    ShowPlay();
                }, null);
        }

        static string LogTail(string path, int count)
        {
            try
            {
                var lines = new List<string>();
                using (var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                using (var r = new StreamReader(fs))
                {
                    string l;
                    while ((l = r.ReadLine()) != null)
                    {
                        if (l.Trim().Length == 0) continue;
                        lines.Add(l.Length > 160 ? l.Substring(0, 160) + "…" : l);
                        if (lines.Count > count) lines.RemoveAt(0);
                    }
                }
                return lines.Count == 0 ? L.T("(sin texto)", "(no text)") : string.Join("\n", lines.ToArray());
            }
            catch (Exception) { return L.T("(no se pudo leer el registro)", "(the log could not be read)"); }
        }

        // ---- Downloads by victory.exe (NVIDIA's DLSS, AMD's FSR 3) -----------------------------------------

        /// Runs `victory <command>` (get-dlss / get-fsr) with the progress window. `totalMb`: about how
        /// much comes (for the bar). `then`: after it worked. `declineMark`: on a failure the person
        /// may try again or go on without (that mark is left, so victory.exe asks nothing); null: just say it.
        void GetTool(string command, string title, double totalMb, Action then, string declineMark)
        {
            if (victory == null || tool != null) return;
            toolLog = Path.Combine(s.LogDir, command + ".txt");
            Directory.CreateDirectory(s.LogDir);
            toolCommand = command; toolTitle = title; toolMb = totalMb; toolDone = then; toolDecline = declineMark;
            overlayCompile.Visibility = Visibility.Visible;
            compileTitle.Text = title;
            compilePhase.Text = L.T("Descargando desde el GitHub oficial del fabricante…", "Downloading from the maker's official GitHub…");
            compileBar.Value = 0;
            compilePercent.Text = "0 %";
            compileDetail.Text = "";
            noteBeforeTool = compileNote.Text;
            compileNote.Text = L.T("Solo hace falta una vez. Al terminar, todo sigue solo.", "Needed only once. When it ends, everything goes on by itself.");
            btnCompileCancel.IsEnabled = false;
            try { tool = Game.RunTool(s, victory, command, toolLog); }
            catch (Exception e) { tool = null; overlayCompile.Visibility = Visibility.Collapsed; Message(title, e.Message); }
            ShowPlay();
        }

        /// Makes the report of the last start, puts it on the clipboard and shows its file.
        void CopyReport()
        {
            string text = Report.Make(s, hw, Version, Game.ConsoleLog(s, false));
            bool copied = false;
            try { Clipboard.SetText(text); copied = true; } catch (Exception) { }
            string file = Report.FileFor(s);
            try { Process.Start("explorer.exe", "/select,\"" + file + "\""); } catch (Exception) { }
            Message(L.T("Informe listo", "Report ready"),
                    (copied ? L.T("Copiado: pégalo en Discord (o donde pidas ayuda). ", "Copied: paste it in Discord (or wherever you ask for help). ") : "")
                    + L.T("También puedes enviar el archivo:\n", "You can also send the file:\n") + file);
        }

        string CardName { get { return string.IsNullOrEmpty(hw.GpuName) ? L.T("tu gráfica", "your card") : hw.GpuName; } }

        /// Settings' "Get from NVIDIA": straight on an RTX; elsewhere it says why it does nothing there first.
        /// Got anyway, the files stay unused there (Game.CardHasDlss: DLSS stays off), so nothing changes.
        void GetDlssAsked()
        {
            Action get = () => GetTool("get-dlss", L.T("Instalando DLSS de NVIDIA", "Installing NVIDIA DLSS"), 70, BuildSettingsLater, null);
            if (hw.IsNvidiaRtx) { get(); return; }
            Ask(L.T("No compatible con tu gráfica", "Not compatible with your card"),
                string.Format(L.T("DLSS solo funciona en gráficas NVIDIA RTX (serie 20 o más nueva). {0} no lo puede usar.\n\n" +
                                  "No te hace falta: el juego usa su propio escalado y funciona bien sin él. Si lo descargas igualmente, se queda guardado sin usarse y no cambia nada.",
                                  "DLSS only runs on NVIDIA RTX cards (20 series or newer). {0} cannot use it.\n\n" +
                                  "You do not need it: the game uses its own upscaling and runs fine without it. Got anyway, it stays unused and changes nothing."), CardName),
                L.T("Descargar de todos modos", "Download anyway"), L.T("Cerrar", "Close"), get, null);
            dialogNo.Focus(); // Enter and Esc close it
        }

        /// Settings' "Get from AMD": straight on an RTX 20/30 (its only frame generation, with DLSS);
        /// an RTX 40/50 has NVIDIA's own, and without DLSS FSR 3 frame generation stays off (it closed the game).
        void GetFsrAsked()
        {
            Action get = () => GetTool("get-fsr", L.T("Instalando FSR 3 de AMD", "Installing AMD FSR 3"), 30, BuildSettingsLater, null);
            if (hw.IsNvidiaRtx && !hw.HasDlssFrameGen) { get(); return; }
            string text = hw.HasDlssFrameGen
                ? string.Format(L.T("{0} ya tiene el frame gen de NVIDIA (DLSS), que es mejor: FSR 3 no hace falta (solo se usaría si eliges FSR 3 en el tipo de frame gen).\n\nSi lo descargas igualmente, se queda guardado y no cambia nada.",
                                    "{0} already has NVIDIA's frame generation (DLSS), which is better: FSR 3 is not needed (only used if you pick FSR 3 as the frame generation type).\n\nGot anyway, it stays unused and changes nothing."), CardName)
                : string.Format(L.T("En este juego el frame gen FSR 3 solo funciona junto con DLSS, y {0} no tiene DLSS (solo NVIDIA RTX). Sin DLSS el juego se cerraba, así que aquí no se activa.\n\nSi lo descargas igualmente, se queda guardado sin usarse y no cambia nada.",
                                    "In this game FSR 3 frame generation only runs together with DLSS, and {0} has no DLSS (NVIDIA RTX only). Without DLSS the game closed, so it is not turned on here.\n\nGot anyway, it stays unused and changes nothing."), CardName);
            Ask(L.T("No hace falta en tu gráfica", "Not needed on your card"), text,
                L.T("Descargar de todos modos", "Download anyway"), L.T("Cerrar", "Close"), get, null);
            dialogNo.Focus(); // Enter and Esc close it
        }

        static readonly Regex ReToolFile = new Regex(@"^\s+\S.*?\s+([\d.,]+) (MB|KB)\s*$");
        static readonly Regex ReToolPercent = new Regex(@"(\d+(?:[.,]\d+)?)%");

        /// The download's progress from what victory.exe's fetcher prints: a line per file got
        /// ("  bin\x64\nvngx_dlss.dll  56.2 MB"), or curl's own percentage for a whole archive.
        void ToolProgress()
        {
            string text;
            try
            {
                using (var fs = new FileStream(toolLog, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                using (var r = new StreamReader(fs)) text = r.ReadToEnd();
            }
            catch (Exception) { return; }
            double mb = 0, curl = -1;
            int files = 0;
            foreach (string raw in text.Split('\n'))
            {
                foreach (string part in raw.Split('\r'))
                {
                    Match m = ReToolFile.Match(part);
                    if (m.Success && part.IndexOf("license", StringComparison.OrdinalIgnoreCase) < 0 && part.IndexOf("licence", StringComparison.OrdinalIgnoreCase) < 0)
                    {
                        double v;
                        if (double.TryParse(m.Groups[1].Value.Replace(',', '.'), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out v))
                        {
                            mb += m.Groups[2].Value == "KB" ? v / 1024 : v;
                            files++;
                        }
                    }
                    Match p = ReToolPercent.Match(part);
                    if (p.Success)
                    {
                        double v;
                        if (double.TryParse(p.Groups[1].Value.Replace(',', '.'), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out v)) curl = v;
                    }
                }
            }
            double frac = curl >= 0 ? curl / 100 : Math.Min(0.99, mb / Math.Max(1, toolMb));
            compileBar.Value = Math.Round(frac * 1000);
            compilePercent.Text = Math.Floor(frac * 100) + " %";
            compileDetail.Text = curl >= 0 ? L.T("Descargando el paquete completo…", "Getting the whole package…")
                                           : string.Format(L.T("{0} archivos · {1:0} de unos {2:0} MB", "{0} files · {1:0} of about {2:0} MB"), files, mb, toolMb);
        }

        void ToolEnded()
        {
            int code = -1;
            try { code = tool.ExitCode; } catch (Exception) { }
            tool.Dispose();
            tool = null;
            if (code == 0) { compileBar.Value = 1000; compilePercent.Text = "100 %"; }
            overlayCompile.Visibility = Visibility.Collapsed;
            compileTitle.Text = L.T("Compilando shaders", "Making shaders");
            if (noteBeforeTool != null) { compileNote.Text = noteBeforeTool; noteBeforeTool = null; }
            btnCompileCancel.IsEnabled = true;
            Refresh();
            Action then = toolDone; toolDone = null;
            if (code == 0) { if (then != null) then(); return; }
            string why = LogTail(toolLog, 6);
            if (toolDecline == null)
            {
                Message(L.T("La descarga no terminó", "The download did not finish"), why);
                return;
            }
            string command = toolCommand, title = toolTitle, mark = toolDecline; double mb = toolMb;
            Ask(L.T("La descarga no terminó", "The download did not finish"),
                why + "\n\n" + L.T("Comprueba tu conexión a internet. Puedes intentarlo otra vez o seguir sin ellos (luego se pueden descargar en Ajustes).",
                                   "Check your internet connection. You can try again or go on without them (they can be got later in Settings)."),
                L.T("Reintentar", "Try again"), L.T("Seguir sin ellos", "Go on without"),
                () => GetTool(command, title, mb, then, mark),
                () => { Game.Decline(mark, command); if (then != null) then(); });
        }

        // ---- Updates (GitHub releases of the launcher's repository) -------------------------------------------

        Release newer;
        string updateNote = "";
        Border updateBadge;
        TextBlock updateBadgeText;
        bool updating, checkingUpdates;

        /// `loud`: asked from the settings (says what it found); else quiet, a badge if there is one.
        void CheckUpdates(bool loud)
        {
            if (checkingUpdates) return;
            if (Updater.Feed.Length == 0)
            {
                if (loud) { updateNote = L.T("Esta copia del launcher no tiene repositorio de actualizaciones.", "This copy of the launcher has no update repository."); BuildSettingsLater(); }
                return;
            }
            checkingUpdates = true;
            if (loud) { updateNote = L.T("Buscando…", "Checking…"); BuildSettingsLater(); }
            Dispatcher ui = w.Dispatcher;
            Task.Factory.StartNew(() => Updater.Latest()).ContinueWith(t =>
            {
                Release r = t.Exception == null ? t.Result : null;
                string error = t.Exception != null ? t.Exception.GetBaseException().Message : null;
                ui.BeginInvoke(new Action(() =>
                {
                    checkingUpdates = false;
                    if (r != null)
                    {
                        // (A look that failed, with no connection, is made again the next time.)
                        s.Set("UpdateChecked", DateTime.UtcNow.ToString("o"));
                        s.Set("UpdateSeen", r.Version != null ? r.Version.ToString() : "");
                        SaveQuietly();
                    }
                    if (r != null && r.Version > Updater.Current)
                    {
                        newer = r;
                        updateNote = string.Format(L.T("Hay una versión nueva: {0}.", "A new version is out: {0}."), r.Tag)
                                     + (r.Notes.Length > 0 ? "\n" + (r.Notes.Length > 400 ? r.Notes.Substring(0, 400) + "…" : r.Notes) : "");
                        updateBadgeText.Text = string.Format(L.T("Actualización {0}", "Update {0}"), r.Tag);
                        updateBadge.Visibility = Visibility.Visible;
                    }
                    else if (r != null)
                    {
                        newer = null;
                        updateNote = string.Format(L.T("Tienes la última versión ({0}).", "You have the newest version ({0})."), Version);
                        updateBadge.Visibility = Visibility.Collapsed;
                    }
                    else updateNote = L.T("No se pudo comprobar: ", "Could not check: ") + error;
                    if (loud) BuildSettingsLater();
                }));
            });
        }

        void AskUpdate(Release r)
        {
            if (updating) return;
            if (running || compiling)
            {
                Message(L.T("Primero cierra el juego", "Close the game first"),
                        L.T("El launcher se actualiza con el juego cerrado y sin compilar shaders.", "The launcher updates with the game closed and no shaders being made."));
                return;
            }
            Ask(string.Format(L.T("Actualizar a {0}", "Update to {0}"), r.Tag),
                L.T("Se descarga la versión nueva desde GitHub, el launcher se cierra y se vuelve a abrir ya actualizado. Tus ajustes y partidas se quedan como están.",
                    "The new version is downloaded from GitHub, the launcher closes and opens again updated. Your settings and saves stay as they are.")
                + (r.Notes.Length > 0 ? "\n\n" + (r.Notes.Length > 500 ? r.Notes.Substring(0, 500) + "…" : r.Notes) : ""),
                L.T("Instalar (recomendado)", "Install (recommended)"), L.T("Ahora no", "Not now"), () => StartUpdate(r), null);
        }

        void StartUpdate(Release r)
        {
            updating = true;
            SaveQuietly(); // what is set now is kept as it is
            overlaySettings.Visibility = Visibility.Collapsed;
            overlayCompile.Visibility = Visibility.Visible;
            compileTitle.Text = L.T("Actualizando", "Updating");
            compilePhase.Text = string.Format(L.T("Descargando {0}…", "Downloading {0}…"), r.Tag);
            compileNote.Text = L.T("Tus ajustes y partidas no se tocan. Al terminar, el launcher se reinicia solo.",
                                   "Your settings and saves are not touched. When it ends, the launcher restarts by itself.");
            compileBar.Value = 0; compilePercent.Text = "0 %"; compileDetail.Text = r.ZipSize > 0 ? string.Format("{0:0.0} MB", r.ZipSize / 1048576.0) : "";
            btnCompileCancel.IsEnabled = false;
            btnCompileLog.Visibility = Visibility.Collapsed;
            Dispatcher ui = w.Dispatcher;
            Action<string> fail = why => ui.BeginInvoke(new Action(() =>
            {
                updating = false;
                overlayCompile.Visibility = Visibility.Collapsed;
                btnCompileCancel.IsEnabled = true;
                btnCompileLog.Visibility = Visibility.Visible;
                Texts();
                Message(L.T("No se pudo actualizar", "The update failed"), why + L.T("\n\nEl launcher sigue como estaba.", "\n\nThe launcher stays as it was."));
            }));
            try
            {
                Updater.Download(r,
                    p => ui.BeginInvoke(new Action(() => { compileBar.Value = p * 900; compilePercent.Text = ((int)(p * 90)) + " %"; })),
                    (zip, error) =>
                    {
                        if (error != null) { fail(error.GetBaseException().Message); return; }
                        ui.BeginInvoke(new Action(() =>
                        {
                            compilePhase.Text = L.T("Instalando…", "Installing…");
                            compileBar.Value = 950; compilePercent.Text = "95 %";
                            try
                            {
                                Updater.Install(r, zip);
                                compileBar.Value = 1000; compilePercent.Text = "100 %";
                                compilePhase.Text = L.T("Listo. Reiniciando el launcher…", "Done. Restarting the launcher…");
                                closingConfirmed = true;
                                var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(600) };
                                t.Tick += (o, e) => { t.Stop(); w.Close(); };
                                t.Start();
                            }
                            catch (Exception e) { fail(e.Message); }
                        }));
                    });
            }
            catch (Exception e) { fail(e.Message); }
        }

        // ---- Settings ----------------------------------------------------------------------------------------

        void OpenSettings()
        {
            BuildSettings();
            overlaySettings.Visibility = Visibility.Visible;
        }

        void CloseSettings()
        {
            s.Set("EditedAt", DateTime.UtcNow.Ticks.ToString()); // (Game.PullMenu: newer than what F1 saved?)
            SaveQuietly();
            overlaySettings.Visibility = Visibility.Collapsed;
            L.Init(s.Language);
            Texts();
            Refresh();
            RefreshShaderAsync();
        }

        TextBlock Header(string text)
        {
            var t = new TextBlock { Text = text.ToUpperInvariant() };
            t.Style = (Style)w.FindResource("H2");
            settingsBody.Children.Add(t);
            return t;
        }

        TextBlock Note(string text, Panel into)
        {
            var t = new TextBlock { Text = text, Margin = new Thickness(0, 0, 0, 6) };
            t.Style = (Style)w.FindResource("Note");
            (into ?? settingsBody).Children.Add(t);
            return t;
        }

        WrapPanel Choice(string label, string group, string[][] options, string current, Action<string> pick, Func<string, bool> enabled)
        {
            if (label != null)
            {
                var title = new TextBlock { Text = label };
                title.Style = (Style)w.FindResource("Label");
                settingsBody.Children.Add(title);
            }
            var wrap = new WrapPanel();
            foreach (string[] o in options)
            {
                string value = o[0];
                var rb = new RadioButton { Content = L.T(o[1], o[2]), GroupName = group, IsChecked = current == value };
                rb.Style = (Style)w.FindResource("Pill");
                if (enabled != null && !enabled(value)) rb.IsEnabled = false;
                rb.Checked += (x, e) => pick(value);
                wrap.Children.Add(rb);
            }
            settingsBody.Children.Add(wrap);
            return wrap;
        }

        CheckBox Switch(string label, string note, bool value, Action<bool> set)
        {
            var text = new StackPanel();
            text.Children.Add(new TextBlock { Text = label, FontSize = 14, FontWeight = FontWeights.SemiBold });
            if (!string.IsNullOrEmpty(note))
            {
                var n = new TextBlock { Text = note, Margin = new Thickness(0, 2, 0, 0) };
                n.Style = (Style)w.FindResource("Note");
                text.Children.Add(n);
            }
            var cb = new CheckBox { Content = text, IsChecked = value, Margin = new Thickness(0, 8, 0, 8) };
            cb.Style = (Style)w.FindResource("Switch");
            cb.Checked += (o, e) => set(true);
            cb.Unchecked += (o, e) => set(false);
            settingsBody.Children.Add(cb);
            return cb;
        }

        Button SmallButton(string text, Action click)
        {
            var b = new Button { Content = text, Margin = new Thickness(0, 0, 10, 8), Padding = new Thickness(14, 7, 14, 7), FontSize = 13 };
            b.Style = (Style)w.FindResource("Ghost");
            b.Click += (o, e) => click();
            return b;
        }

        void PathRow(string label, string value, string buttonText, Action change)
        {
            var g = new Grid { Margin = new Thickness(0, 6, 0, 6) };
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            var text = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 12, 0) };
            text.Children.Add(new TextBlock { Text = label, FontSize = 14, FontWeight = FontWeights.SemiBold });
            var v = new TextBlock { Text = string.IsNullOrEmpty(value) ? L.T("(sin elegir)", "(not set)") : value, TextTrimming = TextTrimming.CharacterEllipsis, ToolTip = value };
            v.Style = (Style)w.FindResource("Note");
            v.TextWrapping = TextWrapping.NoWrap;
            text.Children.Add(v);
            g.Children.Add(text);
            if (buttonText != null)
            {
                Button b = SmallButton(buttonText, change);
                b.Margin = new Thickness(0);
                b.VerticalAlignment = VerticalAlignment.Center;
                Grid.SetColumn(b, 1);
                g.Children.Add(b);
            }
            settingsBody.Children.Add(g);
        }

        void BuildSettings()
        {
            settingsBody.Children.Clear();
            bool rtx = hw.IsNvidiaRtx;
            string sl = Game.FindStreamline(s, victory);

            // Updates first, so a new version is seen at once (the user's wish); the language next.
            Header(L.T("Actualizaciones", "Updates"));
            Note(string.Format(L.T("Versión instalada: {0}. Al actualizar se conservan tus ajustes y partidas.",
                                   "Installed version: {0}. Updating keeps your settings and saves."), Version), null);
            var upd = new WrapPanel();
            if (newer != null)
            {
                // The new version's install stands out: the accent button, said to be the recommended one.
                Button install = SmallButton(string.Format(L.T("Instalar {0} (recomendado)", "Install {0} (recommended)"), newer.Tag), () => AskUpdate(newer));
                install.Style = (Style)w.FindResource("Primary");
                upd.Children.Add(install);
            }
            upd.Children.Add(SmallButton(L.T("Buscar actualizaciones", "Check for updates"), () => CheckUpdates(true)));
            settingsBody.Children.Add(upd);
            if (updateNote.Length > 0) Note(updateNote, null);

            Header(L.T("Comunidad", "Community"));
            Note(L.T("Novedades, ayuda y pruebas en nuestro servidor de Discord.", "News, help and testing on our Discord server."), null);
            var community = new WrapPanel();
            community.Children.Add(SmallButton(L.T("Unirse al Discord", "Join the Discord"), () => OpenLink(DiscordInvite)));
            settingsBody.Children.Add(community);

            // Language next, so it is easy to find; it changes the whole launcher at once.
            Header(L.T("Idioma · Language", "Language · Idioma"));
            Choice(null, "lang", new[] { new[] { "en", "English", "English" }, new[] { "es", "Español", "Español" } },
                s.Language, v => { s.Language = v; L.Init(v); SaveQuietly(); Texts(); Refresh(); BuildSettingsLater(); }, null);

            Header(L.T("Imagen", "Picture"));
            Choice(L.T("Consola", "Console"), "console", new[] {
                    new[] { "series-s", "Series S · más rápido", "Series S · faster" },
                    new[] { "series-x", "Series X · más detalle", "Series X · more detail" } },
                s.Console, v => { s.Console = v; s.Sanitize(hw); BuildSettingsLater(); }, null);
            if (s.Console == "series-x")
            {
                Choice(L.T("Resolución de Series X", "Series X picture"), "xres", new[] {
                        new[] { "1440", "2560×1440", "2560×1440" },
                        new[] { "1080to1440", "1080p → 1440p (más rápido)", "1080p → 1440p (faster)" },
                        new[] { "4k", "3840×2160", "3840×2160" } },
                    s.XRes, v => s.XRes = v, null);
                if (hw.VramGb > 0 && hw.VramGb < 11.5)
                    Note(L.T("Tu gráfica tiene menos de 12 GB: Series X puede ir lento o cerrarse. Series S es lo recomendado.",
                             "Your card has under 12 GB: Series X may be slow or close. Series S is recommended."), null);
            }
            Choice("DLSS", "dlss", new[] {
                    new[] { "off", "Apagado", "Off" },
                    new[] { "dlaa", "DLAA (nativo)", "DLAA (native)" },
                    new[] { "quality", "Calidad", "Quality" },
                    new[] { "balanced", "Equilibrado", "Balanced" },
                    new[] { "performance", "Rendimiento", "Performance" },
                    new[] { "ultraperformance", "Ultra rendimiento", "Ultra performance" } },
                s.Dlss, v => { s.Dlss = v; s.Sanitize(hw); BuildSettingsLater(); }, v => v == "dlaa" ? rtx && s.Console != "series-s" : rtx || v == "off" || v == "performance");
            if (!rtx)
                Note(L.T("Tu gráfica no tiene DLSS: el juego usa su propio escalado (FidelityFX).", "Your card has no DLSS: the game uses its own upscaling (FidelityFX)."), null);
            // 3x to 6x only where they exist (DLSS on an RTX 50); elsewhere victory gives 2x at most.
            var fgOptions = new List<string[]> { new[] { "0", "No", "Off" }, new[] { "2", "2x", "2x" } };
            if (hw.HasMultiFrameGen)
                foreach (string x in new[] { "3", "4", "5", "6" }) fgOptions.Add(new[] { x, x + "x", x + "x" });
            Choice(L.T("Generación de fotogramas (frame gen)", "Frame generation"), "fg", fgOptions.ToArray(),
                s.FrameGen.ToString(), v => { s.FrameGen = int.Parse(v); s.Sanitize(hw); BuildSettingsLater(); },
                v => v == "0" || (s.Dlss != "off" && hw.IsNvidiaRtx && (v == "2" || (hw.HasMultiFrameGen && s.FgType != "fsr" && s.FgType != "fsr4"))));
            Note(hw.HasDlssFrameGen
                    ? L.T("Muestra fotogramas extra generados por la gráfica: más fluido. Necesita DLSS encendido. Funciona con la ventana del juego activa.",
                          "Shows extra frames made by the card: smoother. Needs DLSS on. Works while the game's window is active.")
                      + (hw.HasMultiFrameGen ? "" : L.T(" Más de 2x necesita una RTX 50.", " More than 2x needs an RTX 50."))
                    : hw.IsNvidiaRtx
                        ? L.T("Tu gráfica no tiene el frame gen de NVIDIA (RTX 40 o más nueva): se usa FSR 3 de AMD (solo 2x, con DLSS encendido), que necesita sus archivos (abajo).",
                              "Your card has no NVIDIA frame generation (RTX 40 or newer): AMD's FSR 3 is used (2x only, with DLSS on), which needs its files (below).")
                        : L.T("Sin DLSS no hay frame generation: el juego se cerraba con FSR 3 sobre su propio escalado.",
                              "Without DLSS there is no frame generation: the game closed with FSR 3 on its own upscaling."), null);
            var fgTypes = new List<string[]> { new[] { "auto", "Automático", "Automatic" }, new[] { "dlss", "DLSS (NVIDIA)", "DLSS (NVIDIA)" }, new[] { "fsr", "FSR 3 (AMD)", "FSR 3 (AMD)" } };
            // (Experimental: shown only when F1 chose it, so that it is seen and can be left.)
            if (s.FgType == "fsr4") fgTypes.Add(new[] { "fsr4", "FSR 4 (experimental)", "FSR 4 (experimental)" });
            Choice(L.T("Tipo de frame gen", "Frame gen type"), "fgtype", fgTypes.ToArray(),
                s.FgType, v => { s.FgType = v; s.Sanitize(hw); BuildSettingsLater(); }, v => v != "dlss" || hw.HasDlssFrameGen);
            Choice(L.T("Límite de FPS", "FPS cap"), "fps", new[] {
                    new[] { "1000", "Sin límite", "None" }, new[] { "120", "120", "120" }, new[] { "60", "60", "60" }, new[] { "30", "30 (el del juego)", "30 (the game's)" } },
                s.Fps.ToString(), v => s.Fps = int.Parse(v), null);

            Header(L.T("Juego", "Game"));
            Switch(L.T("Pantalla completa", "Fullscreen"), L.T("Sin bordes, a toda la pantalla.", "Borderless, the whole screen."), s.Fullscreen, v => s.Fullscreen = v);
            Switch(L.T("Mostrar FPS arriba", "Show FPS at the top"), null, s.FpsLine, v => s.FpsLine = v);
            Switch(L.T("Ahorro de memoria de vídeo", "Save video memory"),
                   L.T("Texturas bajo demanda: para gráficas de menos de 12 GB si el juego se cierra. Puede verse algo más borroso.",
                       "Textures on demand: for cards under 12 GB if the game closes. May look a little blurrier."), s.LowMemory, v => s.LowMemory = v);
            Switch(L.T("Luz del agua", "Water light"),
                   L.T("La luz y los reflejos sobre el agua (arreglada: ya sin bloques oscuros).", "Light and reflections on the water (fixed: no more dark blocks)."), s.WaterLight, v => s.WaterLight = v);
            foreach (F1Item own in new[] { F1Item.FreeTextures, F1Item.FullLight })
            {
                F1Item it = own;
                TextBlock explain = null;
                // The explanation under it follows the pick.
                Choice(L.T(it.Es, it.En), "f1" + it.Var, it.Values, s.F1(it.Var) ?? it.Default,
                       v => { s.SetF1(it.Var, v); if (explain != null) explain.Text = it.ExplainFor(v) ?? ""; }, null);
                explain = Note(it.ExplainFor(s.F1(it.Var) ?? it.Default) ?? "", null);
                if (it.NoteEs != null) Note(L.T(it.NoteEs, it.NoteEn), null);
            }
            Switch(L.T("Ray tracing (experimental)", "Ray tracing (experimental)"),
                   L.T("Muy lento y con fallos por ahora.", "Very slow and broken for now."), s.RayTracing, v => s.RayTracing = v);
            Note(L.T("En el juego: F1 abre el menú de ajustes y F3 las estadísticas. Lo que cambies en F1 aparece aquí al cerrar el juego.",
                     "In the game: F1 opens the settings menu and F3 the stats. What you change in F1 shows here when the game closes."), null);

            Header("Launcher");
            Switch(L.T("Abrir con consola", "Start with a console"), L.T("Una ventana con lo que va pasando (para ver errores).", "A window with what is going on (to see errors)."), s.ShowConsole, v => s.ShowConsole = v);
            Switch(L.T("Fondo en movimiento", "Moving background"), L.T("El arte del juego se mueve despacio, como en la consola.", "The game art drifts slowly, as on a console."), s.Get("MovingArt", "1") == "1", v => { s.Set("MovingArt", v ? "1" : "0"); UpdateDrift(); });
            Switch(L.T("Minimizar el launcher al jugar", "Minimize the launcher while playing"), null, s.Get("MinimizeOnPlay", "1") == "1", v => s.Set("MinimizeOnPlay", v ? "1" : "0"));
            Switch(L.T("Prioridad alta para el juego", "High priority for the game"), L.T("Le da preferencia al juego en el procesador.", "Gives the game the processor first."),
                   s.Priority != "normal", v => s.Priority = v ? "above" : "normal");
            var shortcutRow = new WrapPanel { Margin = new Thickness(0, 6, 0, 0) };
            shortcutRow.Children.Add(SmallButton(Shortcut.OnDesktop() ? L.T("Rehacer el acceso directo del escritorio", "Make the desktop shortcut again")
                                                                      : L.T("Crear acceso directo en el escritorio", "Create a desktop shortcut"),
                                                 () => { MakeShortcut(); BuildSettingsLater(); }));
            settingsBody.Children.Add(shortcutRow);

            Header(L.T("Carpetas y archivos", "Folders and files"));
            PathRow(L.T("Juego", "Game"), s.GameDir, L.T("Cambiar", "Change"), () => { PickGame(); BuildSettingsLater(); });
            PathRow("victory.exe", victory ?? "", L.T("Cambiar", "Change"), () => { PickVictory(); BuildSettingsLater(); });
            PathRow(L.T("Shaders (caché)", "Shaders (cache)"), s.CacheDir, L.T("Cambiar", "Change"), () => PickFolder(v => s.CacheDir = v, s.CacheDir));
            PathRow(L.T("Partidas y datos", "Saves and data"), s.DataDir, L.T("Cambiar", "Change"), () => PickFolder(v => s.DataDir = v, s.DataDir));
            if (OwnHome.HasOldSaves() && !Game.SamePath(s.DataDir, OwnHome.LegacyData))
            {
                // VIctory-NVIDIA's saves into ours, as the first start offers (never over saves played here).
                var copyRow = new WrapPanel { Margin = new Thickness(0, 6, 0, 0) };
                copyRow.Children.Add(SmallButton(L.T("Copiar partidas de VIctory-NVIDIA", "Copy saves from VIctory-NVIDIA"), () => AskCopySaves(() => { })));
                settingsBody.Children.Add(copyRow);
            }
            PathRow(L.T("Copias de tus partidas", "Backups of your saves"),
                    L.T("Antes de cada inicio se copian (las 10 últimas). Actualizar el launcher o victory.exe no toca tus partidas.",
                        "Copied before every start (the last 10). Updating the launcher or victory.exe never touches your saves."),
                    L.T("Abrir", "Open"), () => OpenFolder(Path.Combine(Settings.Home, "copias-partidas")));
            PathRow(L.T("Informe para pedir ayuda", "Report to ask for help"),
                    L.T("Si el juego se cierra: el error del último inicio primero, corto para Discord", "If the game closes: the last start's error first, short for Discord"),
                    L.T("Copiar informe", "Copy report"), CopyReport);
            PathRow(L.T("DLSS de NVIDIA", "NVIDIA DLSS"), sl ?? L.T("No está en este PC", "Not on this PC"),
                    sl == null ? L.T("Descargar de NVIDIA", "Get from NVIDIA") : null, GetDlssAsked);
            {
                string fsr = Game.FindFsr(victory);
                PathRow(L.T("FSR 3 de AMD (frame gen)", "AMD FSR 3 (frame gen)"),
                        fsr ?? (hw.IsNvidiaRtx && !hw.HasDlssFrameGen
                                ? L.T("No está en este PC (frame gen en esta gráfica)", "Not on this PC (frame generation on this card)")
                                : L.T("No está en este PC (no hace falta en esta gráfica)", "Not on this PC (not needed on this card)")),
                        fsr == null ? L.T("Descargar de AMD", "Get from AMD") : null, GetFsrAsked);
            }

            Header(L.T("Más ajustes del juego (los del menú F1)", "More game settings (the F1 menu's)"));
            Note(L.T("Los mismos que el menú F1 dentro del juego, con sus mismos valores. Se aplican al abrir el juego.",
                     "The same as the in-game F1 menu, with the same values. They apply when the game starts."), null);
            foreach (F1Item item in F1Item.Every)
            {
                if (item.Only != null && !item.Only(hw)) continue;
                if (item.OwnRow) continue;
                F1Item it = item;
                string now = s.F1(it.Var) ?? it.Default;
                Choice(L.T(it.Es, it.En), "f1" + it.Var, it.Values, now, v => s.SetF1(it.Var, v), null);
                if (it.NoteEs != null) Note(L.T(it.NoteEs, it.NoteEn), null);
            }

            Header(L.T("Avanzado", "Advanced"));
            var t = new TextBlock { Text = L.T("Interruptores extra (VICTORY_NOMBRE=valor, uno por línea)", "Extra switches (VICTORY_NAME=value, one a line)") };
            t.Style = (Style)w.FindResource("Label");
            settingsBody.Children.Add(t);
            var box = new TextBox { Text = s.Extra, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, MinHeight = 64, MaxHeight = 140, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
            box.Style = (Style)w.FindResource("Field");
            box.TextChanged += (o, e) => s.Extra = box.Text;
            settingsBody.Children.Add(box);
            var buttons = new WrapPanel { Margin = new Thickness(0, 14, 0, 0) };
            buttons.Children.Add(SmallButton(L.T("Carpeta de registros", "Logs folder"), () => OpenFolder(Path.Combine(Game.VictoryHome, "logs"))));
            buttons.Children.Add(SmallButton(L.T("Ajustes del menú F1", "F1 menu settings"), () => OpenFile(Game.MenuFile)));
            buttons.Children.Add(SmallButton(L.T("Recomendado para mi PC", "Recommended for my PC"), () =>
                Ask(L.T("¿Volver a lo recomendado?", "Back to the recommended settings?"),
                    L.T("La imagen, el frame gen y las opciones del juego vuelven a lo recomendado para tu gráfica (" + hw.GpuName + "). Las carpetas no cambian.",
                        "Picture, frame generation and game options go back to what is recommended for your card (" + hw.GpuName + "). Folders stay."),
                    L.T("Sí", "Yes"), L.T("No", "No"), () => { s.ApplyDefaultsFor(hw); BuildSettingsLater(); }, null)));
            settingsBody.Children.Add(buttons);

            Header(L.T("Acerca de", "About"));
            Note("ItsNotPasttelito VI " + Version + L.T(" — un launcher para VIctory-NVIDIA (trustno1-coder), basado en foxhound/VIctory. Código libre bajo GPL-3.0.",
                                                       " — a launcher for VIctory-NVIDIA (trustno1-coder), based on foxhound/VIctory. Free software under GPL-3.0."), null);
            Note(L.T("No incluye el juego ni nada suyo: usa tu propia copia. DLSS es de NVIDIA y FSR de AMD, cada uno con su licencia, y se descargan de sus sitios oficiales.",
                     "It includes no game and nothing of it: it uses your own copy. DLSS is NVIDIA's and FSR AMD's, each under its licence, downloaded from their official sites."), null);
        }

        void BuildSettingsLater()
        {
            w.Dispatcher.BeginInvoke(new Action(() =>
            {
                victory = Game.FindVictory(s);
                if (overlaySettings.Visibility == Visibility.Visible) BuildSettings();
            }), DispatcherPriority.Background);
        }

        void PickFolder(Action<string> set, string now)
        {
            using (var d = new System.Windows.Forms.FolderBrowserDialog())
            {
                d.ShowNewFolderButton = true;
                if (Directory.Exists(now)) d.SelectedPath = now;
                if (d.ShowDialog() == System.Windows.Forms.DialogResult.OK) { set(d.SelectedPath); BuildSettingsLater(); }
            }
        }

        // ---- Logs, folders ------------------------------------------------------------------------------------

        void OpenLatestLog()
        {
            string best = null;
            DateTime when = DateTime.MinValue;
            var dirs = new[] { Path.Combine(Game.VictoryHome, "logs"), s.LogDir };
            foreach (string dir in dirs)
            {
                try
                {
                    if (!Directory.Exists(dir)) continue;
                    foreach (string f in Directory.GetFiles(dir))
                    {
                        DateTime t = File.GetLastWriteTime(f);
                        if (t > when) { when = t; best = f; }
                    }
                }
                catch (Exception) { }
            }
            if (best == null) Message(L.T("Aún no hay registros", "No logs yet"), L.T("Se crean al jugar.", "They are made when you play."));
            else OpenFile(best);
        }

        static void OpenFile(string path)
        {
            try
            {
                if (!File.Exists(path)) return;
                Process.Start(new ProcessStartInfo(Environment.ExpandEnvironmentVariables(@"%SystemRoot%\System32\notepad.exe"), "\"" + path + "\"") { UseShellExecute = false });
            }
            catch (Exception) { }
        }

        /// The project's Discord server (Settings → Community).
        const string DiscordInvite = "https://discord.gg/CtDcumvRTD";

        /// Opens an https link in the default browser.
        static void OpenLink(string url)
        {
            if (!url.StartsWith("https://", StringComparison.OrdinalIgnoreCase)) return;
            try { Process.Start(new ProcessStartInfo(url) { UseShellExecute = true }); }
            catch (Exception) { }
        }

        static void OpenFolder(string dir)
        {
            try
            {
                Directory.CreateDirectory(dir);
                Process.Start(new ProcessStartInfo(Environment.ExpandEnvironmentVariables(@"%SystemRoot%\explorer.exe"), "\"" + dir + "\"") { UseShellExecute = false });
            }
            catch (Exception) { }
        }

        // ---- Dialogs, keys, closing ---------------------------------------------------------------------------

        void Ask(string title, string text, string yes, string no, Action onYes, Action onNo)
        {
            dialogTitle.Text = title;
            dialogText.Text = text;
            dialogYes.Content = yes;
            dialogNo.Content = no ?? "";
            dialogNo.Visibility = no == null ? Visibility.Collapsed : Visibility.Visible;
            dialogYesAction = onYes;
            dialogNoAction = onNo;
            dialogEscOnlyCloses = false;
            overlayDialog.Visibility = Visibility.Visible;
            dialogYes.Focus();
        }

        void Message(string title, string text)
        {
            Ask(title, text, L.T("Entendido", "OK"), null, null, null);
        }

        void CloseDialog(bool yes)
        {
            overlayDialog.Visibility = Visibility.Collapsed;
            Action a = yes ? dialogYesAction : dialogNoAction;
            dialogYesAction = dialogNoAction = null;
            if (a != null) a();
        }

        void OnKey(object sender, KeyEventArgs e)
        {
            if (WelcomeShown) { if (e.Key == Key.Escape || e.Key == Key.Enter && !(Keyboard.FocusedElement is Button)) e.Handled = true; return; }
            if (e.Key == Key.Escape)
            {
                if (overlayDialog.Visibility == Visibility.Visible)
                {
                    if (dialogEscOnlyCloses) dialogNoAction = null;
                    CloseDialog(false);
                    e.Handled = true;
                }
                else if (overlaySettings.Visibility == Visibility.Visible) { CloseSettings(); e.Handled = true; }
            }
            else if (e.Key == Key.Enter && overlayDialog.Visibility != Visibility.Visible && overlaySettings.Visibility != Visibility.Visible
                     && overlaySetup.Visibility != Visibility.Visible && overlayCompile.Visibility != Visibility.Visible && btnPlay.IsEnabled)
            {
                Play();
                e.Handled = true;
            }
        }

        bool closingConfirmed;

        // ---- Discord (Rich Presence) ------------------------------------------------------------------

        DiscordPresence presence;
        string presenceKey = "";
        DateTime playSinceUtc;

        void StartPresence()
        {
            // Always on (no switch since v1.0.3; an old "Discord=0" in the INI no longer turns it off).
            if (presence != null) return;
            presence = new DiscordPresence();
            presence.Start();
            presenceKey = "";
            UpdatePresence();
        }

        void StopPresence()
        {
            if (presence == null) return;
            presence.Dispose();
            presence = null;
        }

        /// What the profile shows: in the menu, making shaders, or playing (with the time played).
        void UpdatePresence()
        {
            if (presence == null) return;
            string state = compiling ? "compile" : running ? "play" : "menu";
            string key = state + "|" + L.Es + "|" + s.Console + s.Dlss + s.FrameGen;
            if (key == presenceKey) return;
            if (state == "play" && !presenceKey.StartsWith("play")) playSinceUtc = DateTime.UtcNow;
            presenceKey = key;
            if (state == "compile")
                presence.Show(DiscordPresence.Activity(L.T("Compilando shaders", "Making shaders"), "Grand Theft Auto VI", null));
            else if (state == "play")
            {
                string how = s.Console == "series-x" ? "Series X" : "Series S";
                if (s.Dlss != "off" && hw.IsNvidiaRtx) how += " · DLSS " + DlssName(s.Dlss);
                if (s.FrameGen > 0) how += " · Frame gen " + s.FrameGen + "x";
                presence.Show(DiscordPresence.Activity(L.T("Jugando a Grand Theft Auto VI", "Playing Grand Theft Auto VI"), how, playSinceUtc));
            }
            else
                presence.Show(DiscordPresence.Activity(L.T("En el menú", "In the menu"), "Grand Theft Auto VI", null));
        }

        void OnClosing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            if (overlaySettings.Visibility == Visibility.Visible) SaveQuietly();
            if (compiling && !closingConfirmed)
            {
                e.Cancel = true;
                Ask(L.T("Se está compilando", "Shaders are being made"),
                    L.T("Si cierras el launcher, la compilación se cancela (lo hecho se guarda).", "If you close the launcher, making shaders stops (what is done is kept)."),
                    L.T("Cancelar y cerrar", "Stop and close"), L.T("Volver", "Back"),
                    () => { if (compiling) Game.KillTree(started); closingConfirmed = true; w.Close(); }, null);
            }
            if (!e.Cancel) StopPresence();
        }

        // ---- Tests: a picture of the window without showing it ---------------------------------------------

        public void Snapshot(string png, string view)
        {
            if (view == "settings") OpenSettings();
            else if (view.StartsWith("settings@"))
            {
                // settings@<pixels>: the settings page scrolled down that far.
                OpenSettings();
                var sv = settingsBody.Parent as ScrollViewer;
                var fr = (FrameworkElement)w.Content;
                fr.Measure(new Size(w.Width, w.Height)); fr.Arrange(new Rect(new Size(w.Width, w.Height))); fr.UpdateLayout();
                if (sv != null) sv.ScrollToVerticalOffset(double.Parse(view.Substring(9), System.Globalization.CultureInfo.InvariantCulture));
            }
            else if (view == "shortcut") ShortcutDialog();
            else if (view == "language") AskLanguage();
            else if (view == "copy-saves") AskCopySaves(() => { });
            else if (view == "notes" || view == "notes-end")
            {
                ShowNotes();
                var fr = (FrameworkElement)w.Content;
                fr.Measure(new Size(w.Width, w.Height)); fr.Arrange(new Rect(new Size(w.Width, w.Height))); fr.UpdateLayout();
                if (view == "notes-end") { notesScroll.ScrollToEnd(); fr.UpdateLayout(); }
            }
            else if (view == "dlss") { s.Dlss = "performance"; s.StreamlineDir = @"Z:\none"; BeforeStart(() => { }); }
            else if (view == "update-found" || view == "update-ask" || view == "update-progress")
            {
                // The update's steps as the window shows them, with a release made up here (nothing is fetched).
                var r = new Release { Tag = "v1.0.3", Version = new Version(1, 0, 3), ZipSize = 12 << 20,
                                      Notes = "ItsNotPasttelito VI v1.0.3: shader and memory fixes, report to share after a crash." };
                newer = r;
                updateNote = string.Format(L.T("Hay una versión nueva: {0}.", "A new version is out: {0}."), r.Tag) + "\n" + r.Notes;
                updateBadgeText.Text = string.Format(L.T("Actualización {0}", "Update {0}"), r.Tag);
                updateBadge.Visibility = Visibility.Visible;
                OpenSettings();
                if (view == "update-ask") AskUpdate(r);
                else if (view == "update-progress")
                {
                    overlaySettings.Visibility = Visibility.Collapsed;
                    overlayCompile.Visibility = Visibility.Visible;
                    compileTitle.Text = L.T("Actualizando", "Updating");
                    compilePhase.Text = string.Format(L.T("Descargando {0}…", "Downloading {0}…"), r.Tag);
                    compileNote.Text = L.T("Tus ajustes y partidas no se tocan. Al terminar, el launcher se reinicia solo.",
                                           "Your settings and saves are not touched. When it ends, the launcher restarts by itself.");
                    compileBar.Value = 560; compilePercent.Text = "56 %"; compileDetail.Text = "12.0 MB";
                    btnCompileCancel.IsEnabled = false; btnCompileLog.Visibility = Visibility.Collapsed;
                }
            }
            else if (view == "amd-dlss" || view == "amd-fsr" || view == "rtx40-fsr" || view == "amd-settings")
            {
                // The not-compatible notices as an AMD card (or an RTX 40 for FSR 3) sees them; nothing is fetched.
                if (view.StartsWith("amd")) { hw.IsNvidia = false; hw.IsAmd = true; hw.RtxSeries = 0; hw.GpuName = "AMD Radeon RX 6600"; }
                else { hw.IsNvidia = true; hw.RtxSeries = 40; hw.GpuName = "NVIDIA GeForce RTX 4060"; }
                OpenSettings();
                if (view == "amd-dlss") GetDlssAsked();
                else if (view != "amd-settings") GetFsrAsked();
            }
            else if (view == "tool" || view == "settings-tool")
            {
                // settings-tool: a download started from Settings shows over it.
                if (view == "settings-tool") OpenSettings();
                toolLog = Path.Combine(Path.GetTempPath(), "pasttelito-tool-sample.txt");
                File.WriteAllText(toolLog, "NVIDIA Streamline v2.14.16 ...:\r\n  bin\\x64\\sl.interposer.dll  0.4 MB\r\n  bin\\x64\\nvngx_dlss.dll  56,2 MB\r\n  bin\\x64\\nvngx_dlss.license.txt  0.0 MB\r\n");
                toolMb = 70;
                overlayCompile.Visibility = Visibility.Visible;
                compileTitle.Text = L.T("Instalando DLSS de NVIDIA", "Installing NVIDIA DLSS");
                compilePhase.Text = L.T("Descargando desde el GitHub oficial del fabricante…", "Downloading from the maker's official GitHub…");
                compileNote.Text = L.T("Solo hace falta una vez. Al terminar, todo sigue solo.", "Needed only once. When it ends, everything goes on by itself.");
                btnCompileCancel.IsEnabled = false;
                ToolProgress();
            }
            else if (view == "setup") overlaySetup.Visibility = Visibility.Visible;
            else if (view == "compile")
            {
                overlayCompile.Visibility = Visibility.Visible;
                phase = 2; pipeDone = 5321; pipeTotal = 14870; compileBegan = DateTime.Now.AddMinutes(-7); phaseBegan = DateTime.Now.AddMinutes(-4);
                ShowCompile();
            }
            else if (view == "notice") Message(NoticeTitle, NoticeText);
            else if (view == "dialog") Message(L.T("¿Compilar los shaders primero?", "Make the shaders first?"), L.T("Texto de ejemplo para ver el diálogo.", "Sample text."));
            else if (view == "shaders") { shaderKnown = true; shader = new ShaderState { Needed = true, NewPipelines = 87, Reason = L.T("87 gráficos nuevos de zonas que exploraste.", "87 new pipelines.") }; ShowShader(); }
            var frame = (FrameworkElement)w.Content;
            var size = new Size(w.Width, w.Height);
            frame.Measure(size);
            frame.Arrange(new Rect(size));
            frame.UpdateLayout();
            var rtb = new RenderTargetBitmap((int)w.Width, (int)w.Height, 96, 96, PixelFormats.Pbgra32);
            rtb.Render(frame);
            var enc = new PngBitmapEncoder();
            enc.Frames.Add(BitmapFrame.Create(rtb));
            using (var f = File.Create(png)) enc.Save(f);
        }
    }
}
