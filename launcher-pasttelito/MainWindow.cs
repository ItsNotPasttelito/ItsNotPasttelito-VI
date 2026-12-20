// ItsNotPasttelito VI - the window's behaviour: main screen, first start, settings, making
// shaders (larp's preload) with a progress bar, starting and watching the game.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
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

        // Named parts of Main.xaml
        Grid root, titleBar, overlaySetup, overlayCompile, overlaySettings, overlayDialog;
        Image artBg;
        Border appIcon, logoBox, setupIcon, shaderCard;
        TextBlock gameName, gameSub, qualityTitle, qualitySummary, shaderTitle, shaderText,
            linkLog, linkStop, hwText, setupTitle, setupText, setupError, compileTitle,
            compilePhase, compilePercent, compileDetail, compileNote, settingsTitle, dialogTitle, dialogText, f10Hint, f9Hint, f7Hint;
        WrapPanel qualityPills;
        StackPanel settingsBody, settingsNav;
        ScrollViewer settingsScroll;
        TextBlock settingsPage, settingsPageSub, settingsFooter;
        string settingsTab = "general";
        Button btnSettings, btnMin, btnClose, btnCompile, btnPlay, btnPickGame,
            btnCompileLog, btnCompileCancel, btnSettingsDone, dialogYes, dialogNo;
        ProgressBar compileBar;

        DispatcherTimer timer;
        LarpProcess started;        // the last start of the game
        DateTime startedAt = DateTime.MinValue, lastSeen = DateTime.MinValue;
        bool running, wasRunning;
        bool stoppedHere;           // "Close the game" was pressed in this session of the game
        readonly HashSet<int> raised = new HashSet<int>();

        Action dialogYesAction, dialogNoAction;
        CheckBox dialogCheck, dialogCheck2;
        bool dialogEscNothing;  // Esc closes this dialog without either answer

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
            // A progress (an update started from Settings too) shows over Settings; a dialog over everything.
            Panel.SetZIndex(overlayCompile, 10);
            Panel.SetZIndex(overlayDialog, 20);
            artBg = Part<Image>("ArtBg");
            appIcon = Part<Border>("AppIcon"); logoBox = Part<Border>("LogoBox"); setupIcon = Part<Border>("SetupIcon");
            shaderCard = Part<Border>("ShaderCard");
            gameName = Part<TextBlock>("GameName"); gameSub = Part<TextBlock>("GameSub");
            qualityTitle = Part<TextBlock>("QualityTitle"); qualitySummary = Part<TextBlock>("QualitySummary");
            shaderTitle = Part<TextBlock>("ShaderTitle"); shaderText = Part<TextBlock>("ShaderText");
            linkLog = Part<TextBlock>("LinkLog"); linkStop = Part<TextBlock>("LinkStop"); hwText = Part<TextBlock>("HwText");
            setupTitle = Part<TextBlock>("SetupTitle"); setupText = Part<TextBlock>("SetupText"); setupError = Part<TextBlock>("SetupError");
            compileTitle = Part<TextBlock>("CompileTitle"); compilePhase = Part<TextBlock>("CompilePhase");
            compilePercent = Part<TextBlock>("CompilePercent"); compileDetail = Part<TextBlock>("CompileDetail");
            compileNote = Part<TextBlock>("CompileNote"); settingsTitle = Part<TextBlock>("SettingsTitle");
            dialogTitle = Part<TextBlock>("DialogTitle"); dialogText = Part<TextBlock>("DialogText");
            dialogCheck = Part<CheckBox>("DialogCheck");
            dialogCheck2 = Part<CheckBox>("DialogCheck2");
            f10Hint = Part<TextBlock>("F10Hint"); f9Hint = Part<TextBlock>("F9Hint"); f7Hint = Part<TextBlock>("F7Hint");
            qualityPills = Part<WrapPanel>("QualityPills");
            settingsBody = Part<StackPanel>("SettingsBody");
            settingsNav = Part<StackPanel>("SettingsNav"); settingsScroll = Part<ScrollViewer>("SettingsScroll"); InitSearch();
            settingsPage = Part<TextBlock>("SettingsPage"); settingsPageSub = Part<TextBlock>("SettingsPageSub"); settingsFooter = Part<TextBlock>("SettingsFooter");
            // The settings fill the window: their top bars move it, as the title bar does.
            foreach (string bar in new[] { "SettingsDrag", "SettingsHead" })
                Part<FrameworkElement>(bar).MouseLeftButtonDown += (o, e) => { if (e.ButtonState == MouseButtonState.Pressed) try { w.DragMove(); } catch (InvalidOperationException) { } };
            btnSettings = Part<Button>("BtnSettings"); btnMin = Part<Button>("BtnMin"); btnClose = Part<Button>("BtnClose");
            btnCompile = Part<Button>("BtnCompile"); btnPlay = Part<Button>("BtnPlay");
            btnPickGame = Part<Button>("BtnPickGame");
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
            linkLog.MouseLeftButtonUp += (o, e) => OpenLatestLog();
            linkStop.MouseLeftButtonUp += (o, e) => AskStop();
            btnPickGame.Click += (o, e) => PickGame();
            btnCompileCancel.Click += (o, e) => AskCancelCompile();
            btnCompileLog.Click += (o, e) => OpenLatestLog();
            dialogYes.Click += (o, e) => CloseDialog(true);
            dialogNo.Click += (o, e) => CloseDialog(false);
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
            w.PreviewKeyDown += (x, e) => RecordKey(e);
            InitProfilesUi();
            w.Closing += OnClosing;
            w.Activated += (o, e) => { if (!running && !compiling) ShowShader(); };

            Texts();
            Refresh();
            StartDrift();
            updateBadge = Part<Border>("UpdateBadge");
            updateBadgeText = Part<TextBlock>("UpdateBadgeText");
            // On press, handled: the badge sits in the title bar, whose press drags the window (DragMove
            // keeps the mouse), so a release never came to the badge and clicking it did nothing.
            updateBadge.PreviewMouseLeftButtonDown += (o, e) => { e.Handled = true; if (newer != null) AskUpdate(newer); };
            // A quiet look for a new version at every start. One already seen and not installed yet shows at
            // once, whatever the connection does.
            if (!NoPresence)
            {
                Release seen = Updater.OnlyTag("v" + s.Get("UpdateSeen", ""));
                if (seen != null && seen.Version > Updater.Current && Updater.Feed.Length > 0) ShowUpdate(seen);
                CheckUpdates(false);
                // Then every 12 minutes (GitHub's public page: no limit is spent) while it stays open (never over a game; looked at once a minute, so a PC
                // that slept or a game just closed does not wait longer).
                updateClock = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromSeconds(Math.Min(60, Updater.Every.TotalSeconds / 2)) };
                updateClock.Tick += (o, e) => { if (!running && !compiling && !updating && DateTime.UtcNow - updateLook >= Updater.Every) CheckUpdates(false); };
                updateClock.Start();
            }
            // The first time it opens: the move to larp (1.0.7), then the language, the patch notes and
            // the desktop shortcut offer.
            w.ContentRendered += (o, e) => MoveToLarp(FirstRun);
            if (!NoPresence)
            {
                StartPresence();
                LarpOptions.Warm();
                if (!Engines.Active.IsLarp) { if (Engines.Auto(s, Engines.Active)) SearchEngine(Engines.Active, false); }
                else if (s.Get("LarpAutoUpdates", "1") == "1") SearchLarp(false);
            }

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
            qualityTitle.Text = L.T("CONSOLA", "CONSOLE");
            linkLog.Text = L.T("Ver registro", "View log");
            linkStop.Text = L.T("Cerrar el juego", "Close the game");
            f10Hint.Text = L.T("ajustes del juego", "game settings");
            f9Hint.Text = L.T("rendimiento", "performance");
            f7Hint.Text = L.T("primera persona", "first person");
            setupTitle.Text = L.T("Agrega tu juego", "Add your game");
            setupText.Text = L.T("Elige el archivo " + Game.TitleExe + " de tu copia del juego (la carpeta del juego). El launcher no copia ni cambia nada en ella: solo la lee.",
                                 "Pick the " + Game.TitleExe + " file of your copy of the game (the game's folder). The launcher copies and changes nothing in it: it only reads it.");
            btnPickGame.Content = L.T("Elegir el juego…", "Pick the game…");
            compileTitle.Text = L.T("Compilando shaders", "Making shaders");
            compileNote.Text = CompileNoteText;
            btnCompileLog.Content = L.T("Ver registro", "View log");
            btnCompileCancel.Content = L.T("Cancelar", "Cancel");
            settingsTitle.Text = L.T("Ajustes", "Settings");
            SearchTexts();
            btnSettingsDone.ToolTip = L.T("Cerrar (Esc)", "Close (Esc)");
        }

        // ---- Main screen --------------------------------------------------------------------------

        bool GameReady
        {
            get { return GameFound && Game.HasLarp; }
        }

        bool GameFound
        {
            get { string why; return Game.IsGameFolder(s.GameDir, out why); }
        }

        void Refresh()
        {
            string why;
            bool gameOk = Game.IsGameFolder(s.GameDir, out why);
            overlaySetup.Visibility = gameOk ? Visibility.Collapsed : Visibility.Visible;
            if (gameOk) setupError.Visibility = Visibility.Collapsed;

            var info = TitleInfo.Read(s.GameDir);
            gameName.Text = info.Name.Length > 0 ? info.Name : L.T("Tu juego", "Your game");
            string larp = Game.LarpVersion;
            gameSub.Text = "Xbox Series" + (info.Version.Length > 0 ? "  ·  v" + info.Version : "") + "  ·  " + (Game.HasLarp ? Engines.Active.Name + (larp.Length > 0 ? " v" + larp : "") : L.T("sin motor", "no engine"))
                         + (PlayTimeText().Length > 0 ? "  ·  " + PlayTimeText() : "");
            gameSub.ToolTip = LastPlayedText().Length > 0 ? LastPlayedText() : null;
            artBg.Source = Picture(Game.Art(s, "xbs_splash.png"), 1920) ?? Resource("Pasttelito.icon.png");
            BitmapSource logo = Picture(Game.Art(s, "xbs_logo_480.png"), 240);
            logoBox.Background = logo != null ? (Brush)new ImageBrush(logo) { Stretch = Stretch.UniformToFill } : new SolidColorBrush(Color.FromRgb(0x2A, 0x1D, 0x47));

            ShowStory();
            BuildConsole();
            ShowShader();
            ShowPlay();
            hwText.Text = hw.Summary;
            hwText.ToolTip = string.Format(L.T("Gráfica: {0} ({1:0.#} GB)\nDriver: {2}\nRAM: {3:0} GB · RAM + archivo de paginación: {4:0} GB\nWindows: compilación {5}",
                                               "Graphics: {0} ({1:0.#} GB)\nDriver: {2}\nRAM: {3:0} GB · RAM + page file: {4:0} GB\nWindows: build {5}"),
                                           hw.GpuName, hw.VramGb, hw.DriverVersion, hw.RamGb, hw.CommitLimitGb, hw.WindowsBuild);
        }

        /// The console the game sees, on the main screen (as larp's series-s.cmd and series-x.cmd).
        void BuildConsole()
        {
            qualityPills.Children.Clear();
            ProConsole.Settle(s);
            var consoles = new List<string[]> { new[] { "series-s", "Series S", ProConsole.Offered ? "Para 6-12 GB" : "Recomendada 6-12 GB", ProConsole.Offered ? "For 6-12 GB" : "Recommended 6-12 GB" },
                                                new[] { "series-x", "Series X", "Más detalle", "More detail" } };
            if (ProConsole.Offered) consoles.Add(new[] { "ps5-pro", "PS5 Pro", "12 GB o más", "12 GB or more" });
            string now = ProConsole.On(s) ? "ps5-pro" : s.Console;
            foreach (string[] q in consoles)
            {
                string value = q[0];
                var content = new StackPanel { Orientation = Orientation.Vertical, MinWidth = consoles.Count > 2 ? 100 : 120 };
                content.Children.Add(new TextBlock { Text = q[1], FontSize = 17, FontWeight = FontWeights.Bold, HorizontalAlignment = HorizontalAlignment.Center });
                content.Children.Add(new TextBlock { Text = L.T(q[2], q[3]), FontSize = 11.5, Opacity = 0.8, HorizontalAlignment = HorizontalAlignment.Center });
                var rb = new RadioButton { Content = content, GroupName = "console", IsChecked = now == value, Padding = new Thickness(12, 8, 12, 8) };
                rb.Style = (Style)w.FindResource("Pill");
                if (value == "series-x" && hw.VramGb > 0 && hw.VramGb < 11.5)
                    rb.ToolTip = L.T("larp recomienda Series S para gráficas de 6 a 12 GB de memoria de vídeo.",
                                     "larp recommends Series S for cards with 6 to 12 GB of video memory.");
                rb.Checked += (o, e) => PickConsole(value);
                qualityPills.Children.Add(rb);
            }
            ShowSummary();
        }

        string BudgetText
        {
            get
            {
                return s.StreamBudget > 0 ? string.Format(L.T("texturas {0} MB", "textures {0} MB"), s.StreamBudget)
                                          : L.T("texturas: las del juego", "textures: the game's");
            }
        }

        void ShowSummary()
        {
            var parts = new List<string>();
            parts.Add(ProConsole.Name(s));
            parts.Add(s.FrameRateNow + " FPS");
            parts.Add(BudgetText);
            parts.Add(s.Intro ? L.T("con intro", "with intro") : L.T("sin intro", "no intro"));
            parts.Add(s.Fullscreen ? L.T("pantalla completa", "full screen") : L.T("ventana", "window"));
            if (s.ModMenu && Game.HasModMenu) parts.Add("Kerosene (" + ViceX.KeroseneKey(Game.ModsDir) + ")");
            if (Homestead.On(s)) parts.Add("Homestead");
            if (ViceX.On(s)) parts.Add("ViceX (" + ViceX.OpenKeys[ViceX.GetIndex(Game.ModsDir, "menu.open_key", ViceX.DefaultKey, ViceX.OpenKeys.Length)] + ")");
            qualitySummary.Text = string.Join("  ·  ", parts.ToArray()) + L.T("  ·  imagen, DLSS/FSR y más: F10 en el juego", "  ·  picture, DLSS/FSR and more: F10 in the game");
        }

        /// What was made last, of each engine.
        static string ShadersKey { get { return ShaderFolder.MadeKey(ShaderFolder.ActiveKey); } }

        void ShowShader()
        {
            shaderCard.Visibility = GameReady ? Visibility.Visible : Visibility.Collapsed;
            bool can = Game.CanPreload(s);
            string mark = can ? Game.ShadersMark(s, hw != null ? hw.DriverVersion : "") : "";
            bool made = mark.Length > 0 && s.Get(ShadersKey, "") == mark;
            shaderTitle.Text = made ? L.T("Compilar shaders (opcional) · Compilados ✓", "Make shaders (optional) · Made ✓")
                                    : L.T("Compilar shaders (opcional)", "Make shaders (optional)");
            shaderText.Text = made
                ? L.T("Ya están compilados. Vuelve a compilar después de jugar zonas nuevas o de actualizar el driver de la gráfica.",
                      "They are made. Make them again after playing new areas or updating the graphics driver.")
                : can && Game.Prepares
                ? string.Format(L.T("{0} lee los shaders del juego y los prepara antes de jugar, sin abrirlo: carga antes y con menos tirones.",
                                    "{0} reads the game's shaders and makes them before you play, without opening it: it loads faster, with less stutter."), Engines.Active.Name)
                : can
                ? L.T("Prepara antes los gráficos de tus partidas anteriores: el juego carga antes y con menos tirones. Se cierra solo al terminar.",
                      "Makes the pipelines of your earlier sessions first: the game loads faster, with less stutter. It closes by itself when done.")
                : !Engines.Active.IsLarp && !LarpOptions.Active.Preload
                ? string.Format(L.T("{0} los prepara solo mientras juegas: no hace falta nada aquí.", "{0} makes them by itself while you play: nothing to do here."), Engines.Active.Name)
                : L.T("Primero juega una vez: larp guarda la lista de gráficos que usa el juego, y luego se pueden compilar antes.",
                      "Play once first: larp keeps the list of pipelines the game uses, and they can be made first after that.");
            btnCompile.Content = made ? L.T("Recompilar", "Make again") : L.T("Compilar", "Make");
            btnCompile.IsEnabled = can && !running && !compiling;
        }

        void ShowPlay()
        {
            if (compiling) { btnPlay.Content = L.T("COMPILANDO…", "MAKING SHADERS…"); btnPlay.IsEnabled = false; }
            else if (running) { btnPlay.Content = L.T("EN JUEGO", "PLAYING"); btnPlay.IsEnabled = false; }
            else if (Starting) { btnPlay.Content = L.T("ABRIENDO…", "STARTING…"); btnPlay.IsEnabled = false; }
            else { btnPlay.Content = L.T("JUGAR", "PLAY"); btnPlay.IsEnabled = GameFound && !Migration.Busy; }
            linkStop.Visibility = running ? Visibility.Visible : Visibility.Collapsed;
        }

        bool Starting { get { return (DateTime.Now - startedAt).TotalSeconds < 25 && started != null; } }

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
            OfferVodka(() => { });
        }

        // ---- Playing ----------------------------------------------------------------------------------

        void Play()
        {
            if (WelcomeShown || versionBusy || running || compiling || !GameFound || Migration.Busy || CacheInUse()) return;
            if (!Game.HasLarp) { AskForEngine(); return; }
            if (OtherGame() || !ShaderReady(ShaderFolder.ActiveKey, Play)) return;
            if (s.Get("FirstPlayNotice", "") != "1")
            {
                // Once: what to expect, and where the settings are now.
                s.Set("FirstPlayNotice", "1"); SaveQuietly();
                Ask(NoticeTitle, NoticeText, L.T("Entendido, ¡a jugar!", "Got it, let's play!"), null, LaunchChecked, null);
                return;
            }
            LaunchChecked();
        }

        /// Launch, after the mod menu's notice when it is on (and not turned off with "do not show again").
        void LaunchChecked()
        {
            if (s.ModMenu && Game.HasModMenu && s.ModMenuPlayNotice) { AskModMenuPlay(CheckCatalogAndPlay); return; }
            CheckCatalogAndPlay();
        }

        /// Another larp.exe or victory.exe (VIctory-NVIDIA, another larp) is open: two games at once
        /// do not fit in memory. Says so.
        bool OtherGame()
        {
            if (!Game.OtherGameRunning()) return false;
            Message(L.T("Ya hay un juego abierto", "A game is already open"),
                    L.T("Hay otro juego abierto en este PC (larp.exe, vodka.exe u otro motor). Ciérralo antes de jugar desde aquí: dos a la vez no caben en la memoria.",
                        "Another game is open on this PC (larp.exe, vodka.exe or another engine). Close it before playing from here: two at once do not fit in memory."));
            return true;
        }

        /// The notice before the first play (also the snapshot "notice").
        static string NoticeTitle { get { return L.T("Antes de jugar: es experimental", "Before you play: it is experimental"); } }
        static string NoticeText { get { return
                L.T("• La primera vez el juego compila sus shaders: larp lo prepara en el menú y las cargas son lentas. Las siguientes veces va mucho más rápido.\n\n" +
                    "• Dentro del juego: F10 abre los ajustes (resolución, DLSS o FSR, frame gen, idioma del juego…), F9 el panel de rendimiento y F7 la primera persona.\n\n" +
                    "• Teclado y ratón funcionan solos. Para cambiar teclas, edita bindings.ini (controls.ini en el larp 1.3.1 y anteriores) en la carpeta del motor (Ajustes > Motor del juego).\n\n" +
                    "• Algunas escenas pueden ir lentas o verse mal un momento, según tus componentes. El launcher te avisa de cada actualización; ayuda en nuestro Discord (Ajustes → Comunidad).",
                    "• The first time, the game makes its shaders: larp prepares them at the menu and loads are slow. Later starts are much faster.\n\n" +
                    "• In the game: F10 opens the settings (resolution, DLSS or FSR, frame gen, the game's language…), F9 the performance panel and F7 first person.\n\n" +
                    "• Keyboard and mouse work out of the box. To change keys, edit bindings.ini (controls.ini in larp 1.3.1 and earlier) in the engine's folder (Settings > Game engine).\n\n" +
                    "• Some scenes may be slow or look wrong for a moment, depending on your parts. The launcher tells you of every update; help on our Discord (Settings → Community).");
            } }

        /// The shader cache is being cleared or filled: no engine may open it meanwhile. Says so.
        bool CacheInUse()
        {
            if (!cacheBusy) return false;
            Message(L.T("Espera un momento", "Wait a moment"), L.T("Todavía se está trabajando con la caché de shaders. Vuelve a intentarlo cuando termine.", "The shader cache is still being worked on. Try again when it ends."));
            return true;
        }

        void Launch()
        {
            CheckNeuralRendering(() => CheckComponents(LaunchNow));
        }

        void LaunchNow()
        {
            try
            {
                bool skip = Game.SkipModSync(s, LarpOptions.Active);
                var warnings = skip ? new List<string>() : Game.OtherMods();
                string mods = Game.ModsDir;
                foreach (string key in new[] { "ViceHook.dll", "vicex.dll", "homestead.dll", ModFiles.Asi })
                {
                    string path = Path.Combine(mods, key);
                    if (LegacyMods.Pair(mods, key) && (skip || key == "homestead.dll" || LegacyMods.UnknownPair(mods, key)))
                        warnings.Add(path + " / " + path + ".off");
                    else if (!skip && key == "homestead.dll" && ViceX.KeepHome(mods, s.HomesteadOn)) warnings.Add(path);
                }
                if (!skip)
                    foreach (string list in new[] { ModFiles.Menu, ModFiles.VX })
                        if (ModFiles.Unreadable(mods, list)) warnings.Add(Path.Combine(mods, list));
                if (warnings.Count == 0) { LaunchConfirmed(); return; }
                Ask("Mods", (skip ? L.T("Copias en conflicto. Se conservan ambas. Se jugará sin mods.\n",
                                         "Conflicting copies. Both will be kept. Playing without mods.\n")
                                  : L.T("Se conservan los archivos externos y las copias en conflicto. El motor puede cargar los activos aunque su interruptor esté apagado:\n",
                                        "External files and conflicting copies are kept. The engine may load active files even if their switch is off:\n")) + string.Join("\n", warnings),
                    L.T("Continuar", "Continue"), L.T("Cancelar", "Cancel"), LaunchConfirmed, null);
            }
            catch (Exception e) { Message("Mods", e.Message); }
        }

        void LaunchConfirmed()
        {
            // (Looked at again: a question may have been up for a while.)
            if (running || compiling || updating || versionBusy || CacheInUse() || OtherGame() || !ShaderReady(ShaderFolder.ActiveKey, LaunchConfirmed)) return;
            // (The launcher opened again with the game open: the window has not noticed it yet.)
            if (Game.AnyGameRunning()) return;
            try
            {
                s.Sanitize();
                ProConsole.Settle(s);
                SaveQuietly();
                if (started != null) { started.Dispose(); started = null; }
                AppLog.Write("jugar / play: " + Engines.ActiveLabel + ", " + ProConsole.Name(s) + ", " + s.FrameRateNow + " FPS, perfil / profile " + Profiles.Active
                             + (s.ModMenu && Game.HasModMenu ? ", Kerosene" : "") + (ViceX.On(s) ? ", ViceX" : "") + (Homestead.On(s) ? ", Homestead" : ""));
                started = Game.Start(s, false);
                startedAt = lastSeen = DateTime.Now;
                stoppedHere = false;
                wasRunning = true; // (so a start that ends at once is noticed too)
                raised.Clear();
                if (s.Get("MinimizeOnPlay", "1") == "1") MinimizeSoon();
            }
            catch (Exception e)
            {
                Message(L.T("No se pudo abrir el juego", "The game could not be started"), e.Message);
                started = null;
            }
            ShowPlay();
            ShowShader();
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
                    // Ours only: the start's handle, and a relaunch of the same larp.exe.
                    stoppedHere = (started != null && !started.HasExited) || Game.Running().Count > 0;   // (not one that had just ended by itself)
                    if (started != null) started.Kill();
                    foreach (Process p in Game.Running())
                    {
                        try { if (!compiling) p.Kill(); } catch (Exception) { }
                        p.Dispose();
                    }
                }, null);
        }

        // ---- The clock: is the game running, how is the compile going -----------------------------------

        void Tick()
        {
            OfferLarp();
            OfferEngine();
            VodkaTurn();
            List<Process> procs = Game.Running();
            // (While compiling, every larp.exe of ours is the preload, a relaunch of it included: not the game.)
            if (compiling) { foreach (Process p in procs) p.Dispose(); procs.Clear(); }
            else if (procs.Count == 0 && (started == null || started.HasExited) && File.Exists(Game.PlayLogErr(s))) Game.MergeLogs(s);
            bool alive = procs.Count > 0 || (started != null && !started.HasExited);
            if (alive) lastSeen = DateTime.Now;
            if (alive && !compiling && startedAt > DateTime.MinValue && (DateTime.Now - keroseneLook).TotalSeconds >= 10)
            {
                keroseneLook = DateTime.Now;
                try { if (started != null && started.KeroseneSession != null) Kerosene.WhilePlaying(Game.ModsDir, startedAt, started.KeroseneSession); } catch (Exception) { }
            }
            running = alive;
            CountPlayTime(alive && !compiling);
            if (running && s.Priority != "normal")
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

            if (compiling) CompileTick();
            UpdatePresence();

            if (wasRunning && !running)
            {
                // The game closed.
                string session = started == null ? null : started.KeroseneSession;
                bool early = (lastSeen - startedAt).TotalSeconds < 40 && startedAt > DateTime.MinValue;
                if (started != null) { started.Dispose(); started = null; }
                if (w.WindowState == WindowState.Minimized) w.WindowState = WindowState.Normal;
                w.Activate();
                Refresh();
                // (Settings left open while playing: their buttons were made with the game open, disabled.)
                BuildSettingsLater();
                bool crashed = Report.CrashedSince(s, startedAt), byPlayer = stoppedHere || Report.ClosedByPlayer(s, startedAt);
                AppLog.Write("juego cerrado / game closed: " + (startedAt > DateTime.MinValue ? (int)(lastSeen - startedAt).TotalSeconds + " s" : "?")
                             + (crashed ? ", error (crashes.log)" : byPlayer ? ", por el jugador / by the player" : ""));
                // The first start with a new Kerosene that failed: the previous one is back, and that is what is said.
                if (session != null && KeroseneAfterPlay(startedAt, lastSeen, crashed, byPlayer, session)) { }
                else if (crashed || early && !byPlayer)
                {
                    // Closed right after starting, or by a crash: what it printed, and a short report to share;
                    // NVIDIA's "device removed" with its fix (NvFix.cs).
                    GameClosedNotice(crashed);
                }
                // Let any notice finish first. A crash report may still be opening in the background.
                if ((!crashed || overlayDialog.IsVisible) && Engines.Active == Engines.Vodka) nrPending = Profiles.Active;
                startedAt = DateTime.MinValue;
            }
            bool closedNow = wasRunning && !running;
            wasRunning = running;
            if (nrPending >= 0 && nrPending != Profiles.Active) nrPending = -1;
            if (nrPending >= 0 && !VodkaCannotAsk) CheckNeuralRendering(() => CheckComponents(() => { }));
            UpdateDrift();
            ShowPlay();
            if (closedNow) { RepaintSoon(); ForgetCacheSizes(); }
            btnCompile.IsEnabled = Game.CanPreload(s) && !running && !compiling;
        }

        /// A window with see-through edges, back from minimized, may keep its old picture until something
        /// moves on it: draw it again now and a moment later.
        void RepaintSoon()
        {
            w.InvalidateVisual(); w.UpdateLayout();
            var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(400) };
            t.Tick += (o, e) => { t.Stop(); ShowPlay(); w.InvalidateVisual(); w.UpdateLayout(); };
            t.Start();
        }

        // ---- Making shaders (larp's preload) -------------------------------------------------------------
        // The same start as PLAY with LARP_PRELOAD=1: larp queues the pipelines of the list of earlier runs,
        // makes them while the game's menu is held, then leaves by itself (crates\larp-gpu\src\pipeline\
        // make.rs `listed`, `progress`, `preload_done`). Its progress is read from its log.

        bool compiling;
        LarpProcess compileProc;
        DateTime compileBegan, lastLogChange;
        long errSeen = -1, outSeen = -1;
        long queued = -1, making = -1;
        bool inputGiven, preloadDone;
        LogFollower followErr, followOut;

        /// No change in either log for this long: larp is taken as stuck.
        static readonly TimeSpan HangAfter = TimeSpan.FromMinutes(10);
        /// A preload never runs longer than this.
        static readonly TimeSpan CompileLimit = TimeSpan.FromHours(4);

        static readonly Regex ReAnsi = new Regex(@"\x1b\[[0-9;]*[A-Za-z]");
        static readonly Regex ReQueued = new Regex(@"earlier runs are queued.*?\bqueued=(\d+)");
        static readonly Regex ReMaking = new Regex(@"without a host pipeline \((\d+) being made\)");
        const string GivenLine = "every queued one is made, the title gets its input";
        const string DoneLine = "pipelines: preload done, leaving";

        static readonly Regex ReProgress = new Regex(@"^PROGRESS ([0-9]+)/([0-9]+)");
        bool preparing;   // the engine's own prepare-shaders, not larp's preload
        long prepared = -1, toPrepare = -1;
        // It says the total only once the whole game is read (long on a slow disk); until then, how far the reading is.
        internal static readonly Regex ReScan = new Regex(@"^containers\s+scanning for shaders \(files scanned: ([0-9]+), unique shaders: ([0-9]+), processed: ([0-9]+)\)");
        internal static readonly Regex RePrepared = new Regex(@"^prepared\s+([0-9]+)/([0-9]+) shaders");
        const long TitleShaders = 25985;   // GTA VI 1.0.2.1's, until a whole reading on this PC says
        long scanFiles = -1, scanFound, scanDone, madeOk = -1, madeOf = -1;
        long UsualShaders { get { long n; return long.TryParse(s.Get("PrepareTotal", ""), out n) && n > 0 ? n : TitleShaders; } }

        static string CompileNoteText { get { return Game.Prepares ?
                string.Format(L.T("{0} usa casi todo el procesador: el PC puede ir lento mientras tanto. Lo hecho se guarda: si cancelas, la próxima vez sigue desde ahí.",
                                  "{0} uses most of the processor: the PC may be slow meanwhile. What is done is kept: cancelled, the next time goes on from there."), Engines.Active.Name) :
                L.T("Se abre la ventana del juego y larp usa todos los núcleos del procesador: el PC puede ir lento mientras tanto. Lo hecho se guarda: si cancelas, la próxima vez sigue desde ahí. Al terminar se cierra solo.",
                    "The game's window opens and larp uses every processor core: the PC may be slow meanwhile. What is done is kept: cancelled, the next time goes on from there. It closes by itself when done."); } }

        void AskCompile()
        {
            if (versionBusy || running || compiling || !GameReady || Migration.Busy || CacheInUse()) return;
            if (!ShaderReady(ShaderFolder.ActiveKey, AskCompile)) return;
            if (!Game.CanPreload(s))
            {
                Message(L.T("Primero juega una vez", "Play once first"),
                        L.T("Compilar prepara los gráficos que el juego usó en partidas anteriores, y aún no hay ninguna lista: juega una vez (hasta entrar en el mundo) y después podrás compilarlos.",
                            "Making shaders prepares the pipelines the game used in earlier sessions, and there is no list yet: play once (into the world) and you can make them after that."));
                return;
            }
            if (OtherGame()) return;
            Ask(L.T("Compilar shaders", "Make shaders"),
                Game.Prepares ? string.Format(L.T("{0} lee los shaders del juego y los prepara sin abrirlo. Usa casi todo el procesador un rato (la primera vez puede ser bastante).",
                                                  "{0} reads the game's shaders and makes them without opening it. It uses most of the processor for a while (the first time can be long)."), Engines.ActiveLabel) :
                L.T("larp abre el juego, prepara los gráficos de tus partidas anteriores mientras espera en el menú y se cierra solo al terminar. Después, JUGAR carga mucho más rápido. Usa todo el procesador un rato (la primera vez puede ser bastante).",
                    "larp opens the game, makes the pipelines of your earlier sessions while it waits at the menu, and closes by itself when done. After that, PLAY loads much faster. It uses the whole processor for a while (the first time can be long)."),
                L.T("Compilar", "Make"), L.T("Ahora no", "Not now"), StartCompile, null);
        }

        void StartCompile()
        {
            if (versionBusy || running || compiling || updating || Migration.Busy || CacheInUse() || OtherGame()) return;
            if (!ShaderReady(ShaderFolder.ActiveKey, StartCompile)) return;
            queued = -1; making = -1; inputGiven = preloadDone = false; errSeen = outSeen = -1;
            compileBegan = lastLogChange = DateTime.Now;
            preparing = Game.Prepares; prepared = toPrepare = scanFiles = madeOk = madeOf = -1; scanFound = scanDone = 0;
            try
            {
                SaveQuietly();
                compileProc = Game.Start(s, true);
            }
            catch (Exception e)
            {
                compileProc = null;
                Message(L.T("No se pudo empezar", "Could not start"), e.Message);
                return;
            }
            followErr = new LogFollower(Game.PlayLogErr(s));
            followOut = new LogFollower(Game.PlayLog(s));
            compiling = true;
            compileTitle.Text = L.T("Compilando shaders", "Making shaders");
            compileNote.Text = CompileNoteText;
            btnCompileCancel.IsEnabled = true;
            btnCompileLog.Visibility = Visibility.Visible;
            overlayCompile.Visibility = Visibility.Visible;
            ShowCompile();
            ShowPlay();
            ShowShader();
        }

        void CompileTick()
        {
            ReadCompileLogs();
            if (followErr.Length != errSeen || followOut.Length != outSeen) { errSeen = followErr.Length; outSeen = followOut.Length; lastLogChange = DateTime.Now; }

            // Followed by our larp.exe's path, as PLAY is: larp may start itself again (lifecycle.rs),
            // and that new process goes on with the preload after the first one leaves.
            if (!CompileAlive())
            {
                // What it wrote between the read above and leaving ("preload done, leaving").
                ReadCompileLogs();
                // (It may leave without an error and with little or nothing made: its last line says what there is. A few that it cannot make are normal.)
                if (preparing && compileProc != null && compileProc.ExitCode == 0) preloadDone = madeOk != 0 && (madeOk < 0 || madeOk * 10 >= madeOf * 9);
                if (preparing && preloadDone && toPrepare > 0) s.Set("PrepareTotal", toPrepare.ToString());
                // Finished: remember what it made (the list as larp left it), for the "Made ✓" state.
                if (preloadDone) { s.Set(ShadersKey, Game.ShadersMark(s, hw != null ? hw.DriverVersion : "")); SaveQuietly(); }
                EndCompile();
                if (preloadDone)
                {
                    Ask(L.T("Shaders listos", "Shaders made"),
                        preparing ? (madeOk > 0 ? string.Format(L.T("{0} preparó {1:N0} de los {2:N0} shaders del juego. Ya puedes jugar.", "{0} made {1:N0} of the game's {2:N0} shaders. You can play now."), Engines.Active.Name, madeOk, madeOf)
                            : string.Format(L.T("{0} preparó los shaders del juego. Ya puedes jugar.", "{0} made the game's shaders. You can play now."), Engines.Active.Name)) :
                        L.T("larp preparó los gráficos de tus partidas anteriores. Ya puedes jugar: cargará mucho más rápido.",
                            "larp made the pipelines of your earlier sessions. You can play now: it loads much faster."),
                        L.T("Jugar", "Play"), L.T("Cerrar", "Close"), Play, null);
                }
                else
                {
                    Message(L.T("La compilación no terminó", "The shaders were not all made"),
                            L.T("Lo hecho se guarda; puedes volver a intentarlo. Últimas líneas del registro:\n\n", "What was done is kept; you can try again. Last lines of the log:\n\n") + LogTail(6));
                }
                return;
            }
            string stopped = null;
            if (DateTime.Now - lastLogChange > HangAfter)
                stopped = string.Format(L.T("El motor no escribió nada en {0} minutos: parece colgado y se cerró.", "The engine wrote nothing in {0} minutes: it looks stuck and was closed."), (int)HangAfter.TotalMinutes);
            else if (DateTime.Now - compileBegan > CompileLimit)
                stopped = string.Format(L.T("Pasaron {0} horas sin terminar: se cerró.", "{0} hours went by without it ending: it was closed."), (int)CompileLimit.TotalHours);
            if (stopped != null)
            {
                KillCompile();
                EndCompile();
                Message(L.T("La compilación se detuvo", "Making shaders was stopped"),
                        stopped + L.T(" Lo hecho se guarda; puedes volver a intentarlo.\n\n", " What was done is kept; you can try again.\n\n") + LogTail(6));
                return;
            }
            ShowCompile();
        }

        void ReadCompileLogs()
        {
            foreach (LogFollower f in new[] { followErr, followOut })
                foreach (string raw in f.NewLines())
                {
                    string line = ReAnsi.Replace(raw, "");
                    Match m;
                    if (preparing)
                    {
                        if ((m = ReProgress.Match(line.Trim())).Success) { prepared = long.Parse(m.Groups[1].Value); toPrepare = long.Parse(m.Groups[2].Value); }
                        else if ((m = ReScan.Match(line.Trim())).Success) { scanFiles = long.Parse(m.Groups[1].Value); scanFound = long.Parse(m.Groups[2].Value); scanDone = long.Parse(m.Groups[3].Value); }
                        else if ((m = RePrepared.Match(line.Trim())).Success) { madeOk = long.Parse(m.Groups[1].Value); madeOf = long.Parse(m.Groups[2].Value); }
                    }
                    else if ((m = ReQueued.Match(line)).Success) queued = long.Parse(m.Groups[1].Value);
                    else if ((m = ReMaking.Match(line)).Success) making = long.Parse(m.Groups[1].Value);
                    else if (line.Contains(GivenLine)) inputGiven = true;
                    else if (line.Contains(DoneLine)) preloadDone = true;
                }
        }

        /// Whether the preload is still on: its first process, or any larp.exe of ours after it.
        bool CompileAlive()
        {
            if (compileProc != null && !compileProc.HasExited) return true;
            List<Process> procs = Game.Running();
            bool any = procs.Count > 0;
            foreach (Process p in procs) p.Dispose();
            return any;
        }

        /// Closes the preload: its first process and every larp.exe of ours (a relaunch of it).
        void KillCompile()
        {
            if (compileProc != null) compileProc.Kill();
            foreach (Process p in Game.Running())
            {
                try { p.Kill(); } catch (Exception) { }
                p.Dispose();
            }
        }

        void EndCompile()
        {
            compiling = false;
            ForgetCacheSizes();
            if (compileProc != null) { compileProc.Dispose(); compileProc = null; }
            Game.MergeLogs(s);
            overlayCompile.Visibility = Visibility.Collapsed;
            ShowPlay();
            ShowShader();
        }

        void ShowCompile()
        {
            double p;
            string phaseText, detail = "";
            if (preloadDone || inputGiven)
            {
                p = 1;
                phaseText = L.T("Listo. Guardando y cerrando…", "Done. Saving and closing…");
            }
            else if (preparing)
            {
                p = toPrepare <= 0 ? Math.Min(0.95, scanDone / (double)UsualShaders) : Math.Max(0, Math.Min(1, prepared / (double)toPrepare));
                phaseText = toPrepare <= 0 ? L.T("Leyendo los shaders del juego…", "Reading the game's shaders…") : L.T("Preparando los shaders del juego", "Making the game's shaders");
                if (toPrepare > 0) detail = string.Format(L.T("{0:N0} de {1:N0}", "{0:N0} of {1:N0}"), prepared, toPrepare);
                else if (scanFiles >= 0)
                {
                    phaseText = L.T("Leyendo el juego y preparando sus shaders…", "Reading the game and making its shaders…");
                    detail = string.Format(L.T("{0:N0} archivos leídos · {1:N0} shaders procesados", "{0:N0} files read · {1:N0} shaders processed"), scanFiles, scanDone);
                }
                compileNote.Text = CompileNoteText + (toPrepare <= 0 && DateTime.Now - compileBegan > TimeSpan.FromMinutes(4)
                    ? L.T(" Si el juego está en un disco duro (HDD), leerlo entero puede tardar mucho; en un SSD son unos minutos.", " If the game is on a hard disk (HDD), reading all of it can take long; on an SSD it is a few minutes.")
                    : prepared * 100 >= toPrepare * 80 && toPrepare > 0 ? L.T(" Los últimos shaders son los más pesados: van mucho más despacio, es normal.", " The last shaders are the heaviest: they go much slower, this is normal.") : "");
            }
            else if (queued < 0)
            {
                p = 0;
                phaseText = L.T("Abriendo el juego y leyendo la lista de tus partidas anteriores…", "Opening the game and reading the list of your earlier sessions…");
            }
            else
            {
                p = queued == 0 ? 1 : making < 0 ? 0 : Math.Max(0, Math.Min(1, (queued - making) / (double)queued));
                phaseText = L.T("Preparando los gráficos de tus partidas anteriores", "Making the pipelines of your earlier sessions");
                if (making >= 0) detail = string.Format(L.T("quedan {0:N0} de {1:N0}", "{0:N0} of {1:N0} left"), making, queued);
                else detail = string.Format(L.T("{0:N0} en cola", "{0:N0} queued"), queued);
            }
            compileBar.Value = Math.Max(0, Math.Min(1000, p * 1000));
            compilePercent.Text = ((int)(p * 100)) + " %";
            compilePhase.Text = phaseText;
            compileDetail.Text = detail + (detail.Length > 0 ? "  ·  " : "") + string.Format(L.T("{0} transcurrido", "{0} so far"), Clock(DateTime.Now - compileBegan));
        }

        static string Clock(TimeSpan t)
        {
            if (t.TotalHours >= 1) return string.Format("{0} h {1:00} min", (int)t.TotalHours, t.Minutes);
            if (t.TotalMinutes >= 1) return string.Format("{0} min {1:00} s", (int)t.TotalMinutes, t.Seconds);
            return string.Format("{0} s", (int)t.TotalSeconds);
        }

        void AskCancelCompile()
        {
            if (larpStop != null) { larpStop.Cancel(); compilePhase.Text = L.T("Cancelando…", "Cancelling…"); btnCompileCancel.IsEnabled = false; return; }
            if (!compiling) return;
            Ask(L.T("¿Cancelar la compilación?", "Cancel making shaders?"),
                L.T("Se cierra solo ese proceso. Lo que ya está hecho se guarda y la próxima vez sigue desde ahí.", "Only that process is closed. What is done is kept and the next time goes on from there."),
                L.T("Cancelar compilación", "Cancel it"), L.T("Seguir", "Keep going"),
                () =>
                {
                    if (!compiling) return; // (it ended meanwhile)
                    KillCompile();
                    EndCompile();
                }, null);
        }

        /// The last lines of the start's log: play.log, then play.log.err while it is not added to it yet.
        string LogTail(int count)
        {
            var lines = new List<string>();
            bool read = false;
            foreach (string path in new[] { Game.PlayLog(s), Game.PlayLogErr(s) })
            {
                try
                {
                    if (!File.Exists(path)) continue;
                    using (var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                    using (var r = new StreamReader(fs))
                    {
                        read = true;
                        string l;
                        while ((l = r.ReadLine()) != null)
                        {
                            l = ReAnsi.Replace(l, "");
                            if (l.Trim().Length == 0) continue;
                            lines.Add(l.Length > 160 ? l.Substring(0, 160) + "…" : l);
                            if (lines.Count > count) lines.RemoveAt(0);
                        }
                    }
                }
                catch (Exception) { }
            }
            if (!read) return L.T("(no se pudo leer el registro)", "(the log could not be read)");
            return lines.Count == 0 ? L.T("(sin texto)", "(no text)") : string.Join("\n", lines.ToArray());
        }

        /// Follows a log as it grows (shared with the writer).
        sealed class LogFollower
        {
            readonly string path;
            long pos;
            string rest = "";
            public long Length;

            public LogFollower(string path) { this.path = path; }

            public List<string> NewLines()
            {
                var lines = new List<string>();
                try
                {
                    using (var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                    {
                        Length = fs.Length;
                        if (fs.Length < pos) { pos = 0; rest = ""; }
                        fs.Seek(pos, SeekOrigin.Begin);
                        var buf = new byte[Math.Min(fs.Length - pos, 4 << 20)];
                        int got = fs.Read(buf, 0, buf.Length);
                        pos += got;
                        string text = rest + Encoding.UTF8.GetString(buf, 0, got);
                        string[] parts = text.Split('\n');
                        rest = parts[parts.Length - 1];
                        for (int i = 0; i < parts.Length - 1; i++) lines.Add(parts[i].TrimEnd('\r'));
                    }
                }
                catch (Exception) { }
                return lines;
            }
        }

        /// Makes the report of the last start, puts it on the clipboard and shows its file.
        void CopyReport()
        {
            string text = Report.Make(s, hw, Version);
            bool copied = false;
            try { Clipboard.SetText(text); copied = true; } catch (Exception) { }
            string file = Report.FileFor(s);
            try { Process.Start("explorer.exe", "/select,\"" + file + "\""); } catch (Exception) { }
            Message(L.T("Informe listo", "Report ready"),
                    (copied ? L.T("Copiado: pégalo en Discord (o donde pidas ayuda). ", "Copied: paste it in Discord (or wherever you ask for help). ") : "")
                    + L.T("También puedes enviar el archivo:\n", "You can also send the file:\n") + file);
        }

        // ---- Updates (GitHub releases of the launcher's repository) -------------------------------------------

        Release newer;
        string updateNote = "";
        Border updateBadge;
        TextBlock updateBadgeText;
        bool updating, checkingUpdates, updateClicked, installingUpdate;
        DateTime updateLook = DateTime.MinValue;
        bool loudWaits;
        System.Windows.Threading.DispatcherTimer updateClock;

        void ShowUpdate(Release r)
        {
            newer = r;
            updateBadgeText.Text = string.Format(L.T("Actualización {0}", "Update {0}"), r.Tag);
            updateBadge.Visibility = Visibility.Visible;
        }

        /// `loud`: asked from the settings (says what it found); else quiet, a badge if there is one.
        void CheckUpdates(bool loud)
        {
            if (checkingUpdates)
            {
                // (Asked by hand during a quiet look: its result is shown when it ends.)
                if (loud) { loudWaits = true; updateNote = L.T("Buscando…", "Checking…"); BuildSettingsLater(); }
                return;
            }
            if (Updater.Feed.Length == 0)
            {
                if (loud) { updateNote = L.T("Esta copia del launcher no tiene repositorio de actualizaciones.", "This copy of the launcher has no update repository."); BuildSettingsLater(); }
                return;
            }
            checkingUpdates = true;
            updateLook = DateTime.UtcNow;
            if (loud) { updateNote = L.T("Buscando…", "Checking…"); BuildSettingsLater(); }
            Dispatcher ui = w.Dispatcher;
            Release known = newer;
            Task.Factory.StartNew(() =>
            {
                // (Right after the PC starts there may be no connection yet: tried again.)
                for (int tries = 1; ; tries++)
                {
                    try { return Updater.Look(known, !loud); }
                    catch (Exception) { if (tries >= (loud ? 2 : 4)) throw; }
                    System.Threading.Thread.Sleep(loud ? 1500 : tries * 5000);
                }
            }).ContinueWith(t =>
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
                    if (updating) return;
                    if (r != null && r.Version > Updater.Current && !r.Partial && r.ZipUrl.Length == 0)
                    {
                        // (Its package is not up yet: no notice until it can be installed.)
                        newer = null;
                        updateBadge.Visibility = Visibility.Collapsed;
                        s.Set("UpdateSeen", ""); SaveQuietly();
                        updateNote = string.Format(L.T("La versión {0} se está publicando. Vuelve a comprobarlo en unos minutos.", "Version {0} is being published. Check again in a few minutes."), r.Tag);
                    }
                    else if (r != null && r.Version > Updater.Current)
                    {
                        ShowUpdate(r);
                        updateNote = string.Format(L.T("Hay una versión nueva: {0}.", "A new version is out: {0}."), r.Tag)
                                     + (r.Notes.Length > 0 ? "\n" + PlainNotes(r.Notes, 400) : "");
                    }
                    else if (r != null)
                    {
                        newer = null;
                        updateNote = string.Format(L.T("Tienes la última versión ({0}).", "You have the newest version ({0})."), Version);
                        updateBadge.Visibility = Visibility.Collapsed;
                    }
                    else updateNote = L.T("No se pudo comprobar: ", "Could not check: ") + error;
                    if (loud) BuildSettingsLater();
                    if (loudWaits) { loudWaits = false; if (!updateClicked) { CheckUpdates(true); return; } BuildSettingsLater(); }
                    if (updateClicked)
                    {
                        updateClicked = false;
                        if (newer != null) { ShowUpdate(newer); if (!overlayDialog.IsVisible && !WelcomeShown) AskUpdate(newer); }
                    }
                }));
            });
        }

        void AskUpdate(Release r)
        {
            if (updating) return;
            if (versionBusy || running || compiling || Game.AnyGameRunning())
            {
                Message(L.T("Primero cierra el juego", "Close the game first"),
                        L.T("El launcher se actualiza con el juego cerrado y sin compilar shaders.", "The launcher updates with the game closed and no shaders being made."));
                return;
            }
            if (!CanChangeVersion()) return;   // (a cache being cleared, the saves being moved)
            if (r.Partial) { CompleteUpdate(r); return; }
            Ask(string.Format(L.T("Actualizar a {0}", "Update to {0}"), r.Tag),
                L.T("Se descarga la versión nueva desde GitHub, el launcher se cierra y se vuelve a abrir ya actualizado. Tus ajustes y partidas se quedan como están.",
                    "The new version is downloaded from GitHub, the launcher closes and opens again updated. Your settings and saves stay as they are.")
                + (r.Notes.Length > 0 ? "\n\n" + PlainNotes(r.Notes, 500) : ""),
                L.T("Instalar (recomendado)", "Install (recommended)"), L.T("Ahora no", "Not now"), () => StartUpdate(r), null);
        }

        /// A release's notes (GitHub's Markdown) as plain text: no #, ** or blank lines, cut to that length.
        static string PlainNotes(string notes, int most)
        {
            string t = System.Text.RegularExpressions.Regex.Replace(notes.Replace("\r", ""), @"(?m)^#{1,6}[ \t]+|\*\*|`", "");
            t = System.Text.RegularExpressions.Regex.Replace(t, @"(?m)^[ \t]*[-*][ \t]+", "• ");
            t = System.Text.RegularExpressions.Regex.Replace(t, @"\n{2,}", "\n").Trim();
            return t.Length > most ? t.Substring(0, most).TrimEnd() + "…" : t;
        }

        /// Only the tag was known: its package and notes are asked for, then the question as always.
        void CompleteUpdate(Release r)
        {
            updateBadgeText.Text = L.T("Buscando…", "Checking…");
            if (checkingUpdates) { updateClicked = true; return; }   // (asked when the look going on ends)
            checkingUpdates = true;
            Task.Factory.StartNew(() => Updater.Latest()).ContinueWith(t => w.Dispatcher.BeginInvoke(new Action(() =>
            {
                checkingUpdates = false;
                if (loudWaits) { loudWaits = false; CheckUpdates(true); }
                Release full = t.Exception == null ? t.Result : null;
                // (GitHub's page may name a release a moment before its API has it.)
                bool whole = full != null && full.ZipUrl.Length > 0 && full.Version >= r.Version;
                ShowUpdate(whole ? full : r);
                if (updating || overlayDialog.IsVisible || WelcomeShown) return;   // (something else opened meanwhile: the badge stays)
                if (whole) AskUpdate(full);
                else Message(L.T("Ahora no se puede actualizar", "It cannot be updated right now"),
                             L.T("No se pudo leer la versión nueva en GitHub. Comprueba tu conexión y vuelve a intentarlo en unos minutos.", "The new version could not be read from GitHub. Check your connection and try again in a few minutes.")
                             + (t.Exception != null ? "\n\n" + t.Exception.GetBaseException().Message : ""));
            })));
        }

        void StartUpdate(Release r)
        {
            if (updating) return;
            if (!VersionIdle()) { AskUpdate(r); return; }   // (the game was opened while the question was up)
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
                            if (Game.AnyGameRunning()) { fail(L.T("El juego se abrió durante la descarga. Ciérralo y vuelve a intentarlo.", "The game was opened during the download. Close it and try again.")); return; }
                            compilePhase.Text = L.T("Instalando…", "Installing…");
                            compileBar.Value = 950; compilePercent.Text = "95 %";
                            // In the background: the window goes on answering, and does not close until it ends.
                            installingUpdate = true;
                            Task.Factory.StartNew(() => Updater.Install(r, zip)).ContinueWith(i => ui.BeginInvoke(new Action(() =>
                            {
                                installingUpdate = false;
                                if (i.IsFaulted) { fail(i.Exception.GetBaseException().Message); return; }
                                compileBar.Value = 1000; compilePercent.Text = "100 %";
                                compilePhase.Text = L.T("Listo. Reiniciando el launcher…", "Done. Restarting the launcher…");
                                closingConfirmed = true;
                                var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(600) };
                                t.Tick += (o, e) => { t.Stop(); w.Close(); };
                                t.Start();
                            })));
                        }));
                    });
            }
            catch (Exception e) { fail(e.Message); }
        }

        // ---- Settings ----------------------------------------------------------------------------------------

        void OpenSettings(string tab)
        {
            EndSearch();
            settingsTab = tab;
            OpenSettings();
        }

        void OpenSettings()
        {
            BuildSettings();
            overlaySettings.Visibility = Visibility.Visible;
        }

        void CloseSettings()
        {
            s.Sanitize();
            SaveQuietly();
            overlaySettings.Visibility = Visibility.Collapsed;
            EndSearch();
            L.Init(s.Language);
            Texts();
            Refresh();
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

        WrapPanel Choice(string label, string group, string[][] options, string current, Action<string> pick)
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
            // (KeyBox passes null and adds its own Click: without this check every click on a key box failed.)
            if (click != null) b.Click += (o, e) => click();
            return b;
        }

        void PathRow(string label, string value, string buttonText, Action change, WrapPanel buttons = null)
        {
            var g = new Grid { Margin = new Thickness(0, 6, 0, 6) };
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            var text = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 12, 0) };
            text.Children.Add(new TextBlock { Text = label, FontSize = 14, FontWeight = FontWeights.SemiBold });
            var v = new TextBlock { Text = string.IsNullOrEmpty(value) ? L.T("(sin elegir)", "(not set)") : value, TextTrimming = TextTrimming.CharacterEllipsis, ToolTip = value };
            v.Style = (Style)w.FindResource("Note");
            v.TextWrapping = buttons == null ? TextWrapping.NoWrap : TextWrapping.Wrap;
            text.Children.Add(v);
            g.Children.Add(text);
            if (buttons != null) { Grid.SetColumn(buttons, 1); g.Children.Add(buttons); }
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

        /// The menu on the left of the settings, in groups: id, name (es, en), icon (Segoe MDL2), what the page has (es, en).
        static readonly string[][] SettingsTabs = {
            new[] { "#", "LAUNCHER", "LAUNCHER" },
            new[] { "general", "General", "General", "", "Actualizaciones, idioma y el launcher", "Updates, language and the launcher" },
            new[] { "profiles", "Perfiles", "Profiles", "", "Quién juega: partidas, copias y mod menus de cada uno", "Who plays: each one's saves, backups and mod menus" },
            new[] { "files", "Carpetas y ayuda", "Folders and help", "", "Dónde está todo, registros e informe para pedir ayuda", "Where everything is, logs and a report to ask for help" },
            new[] { "#", "JUEGO", "GAME" },
            new[] { "game", "Juego", "Game", "", "Consola, FPS, texturas y teclas", "Console, frame rate, textures and keys" },
            new[] { "larp", "Motor del juego", "Game engine", "", "larp, Vodka o el que tú elijas, y sus versiones", "larp, Vodka or the one you choose, and their versions" },
            new[] { "vodka", "Ajustes de Vodka", "Vodka settings", "\uE74C", "Gráficos, pantalla, controles y componentes · Todos los perfiles", "Graphics, display, controls and components · All profiles" },
            new[] { "modmenu", "Mods", "Mods", "", "Los que trae el launcher y los tuyos", "The launcher's and your own" },
            new[] { "#", "INFORMACIÓN", "INFORMATION" },
            new[] { "about", "Acerca de", "About", "", "Versión, licencias y créditos", "Version, licences and credits" } };

        void ShowSettingsTab(string tab)
        {
            if (tab == settingsTab && !Searching) return;
            EndSearch();
            settingsTab = tab;
            BuildSettings();
            settingsScroll.ScrollToTop();
        }

        void BuildSettingsNav()
        {
            bool vodka = Engines.Active.Key == "vodka";
            if (!vodka && settingsTab == "vodka") settingsTab = "larp";
            settingsNav.Children.Clear();
            foreach (string[] t in SettingsTabs)
            {
                string id = t[0];
                if (!TabShown(id)) continue;
                if (id == "#")
                {
                    settingsNav.Children.Add(new TextBlock { Text = L.T(t[1], t[2]), FontSize = 11, FontWeight = FontWeights.Bold,
                        Foreground = (Brush)w.FindResource("Muted"), Margin = new Thickness(12, settingsNav.Children.Count == 0 ? 0 : 16, 0, 6) });
                    continue;
                }
                if (id == settingsTab) { settingsPage.Text = L.T(t[1], t[2]); settingsPageSub.Text = L.T(t[4], t[5]); }
                var label = new StackPanel { Orientation = Orientation.Horizontal };
                label.Children.Add(new TextBlock { Text = t[3], FontFamily = new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets"), FontSize = 15,
                                                   Width = 22, Margin = new Thickness(0, 1, 10, 0), VerticalAlignment = VerticalAlignment.Center });
                label.Children.Add(new TextBlock { Text = L.T(t[1], t[2]), VerticalAlignment = VerticalAlignment.Center });
                var item = new RadioButton { Content = label, GroupName = "settingsTab", IsChecked = id == settingsTab && !Searching };
                item.Style = (Style)w.FindResource("NavItem");
                item.Checked += (o, e) => ShowSettingsTab(id);
                settingsNav.Children.Add(item);
            }
            if (newer != null)
            {
                var hint = new TextBlock { Text = string.Format(L.T("● Actualización {0} lista en General", "● Update {0} ready in General"), newer.Tag),
                                           Margin = new Thickness(16, 14, 4, 0), FontSize = 12, TextWrapping = TextWrapping.Wrap };
                hint.Foreground = new SolidColorBrush(Color.FromRgb(0xFF, 0x8F, 0xB8));
                settingsNav.Children.Add(hint);
            }
            settingsFooter.Text = "ItsNotPasttelito VI " + Version + "\n" + Engines.ActiveLabel + " · " + LarpVersions.Source;
        }

        void BuildSettings()
        {
            if (Searching) IndexSettings();
            settingsBody.Children.Clear();
            if (settingsTab == "components") { settingsTab = "vodka"; vodkaPage = "components"; }
            Part<WrapPanel>("VodkaNav").Visibility = Visibility.Collapsed;
            BuildSettingsNav();
            if (Searching) { SearchResults(); return; }
            if (settingsTab == "larp") { EngineTab(); return; }
            if (settingsTab == "vodka") { VodkaTab(); return; }
            if (settingsTab == "profiles") { ProfilesTab(); return; }
            if (settingsTab == "general")
            {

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


            // Language next, so it is easy to find; it changes the whole launcher at once.
            Header(L.T("Idioma · Language", "Language · Idioma"));
            Choice(null, "lang", new[] { new[] { "en", "English", "English" }, new[] { "es", "Español", "Español" } },
                s.Language, v => { s.Language = v; L.Init(v); SaveQuietly(); Texts(); Refresh(); BuildSettingsLater(); });

            Header("Launcher");
            Switch(L.T("Fondo en movimiento", "Moving background"), L.T("El arte del juego se mueve despacio, como en la consola.", "The game art drifts slowly, as on a console."), s.Get("MovingArt", "1") == "1", v => { s.Set("MovingArt", v ? "1" : "0"); UpdateDrift(); });
            Switch(L.T("Minimizar el launcher al jugar", "Minimize the launcher while playing"), null, s.Get("MinimizeOnPlay", "1") == "1", v => s.Set("MinimizeOnPlay", v ? "1" : "0"));
            Switch(L.T("Prioridad alta para el juego", "High priority for the game"), L.T("Le da preferencia al juego en el procesador.", "Gives the game the processor first."),
                   s.Priority != "normal", v => s.Priority = v ? "above" : "normal");
            var shortcutRow = new WrapPanel { Margin = new Thickness(0, 6, 0, 0) };
            shortcutRow.Children.Add(SmallButton(Shortcut.OnDesktop() ? L.T("Rehacer el acceso directo del escritorio", "Make the desktop shortcut again")
                                                                      : L.T("Crear acceso directo en el escritorio", "Create a desktop shortcut"),
                                                 () => { MakeShortcut(); BuildSettingsLater(); }));
            settingsBody.Children.Add(shortcutRow);
            Header(L.T("Compartir ajustes", "Share settings"));
            Note(L.T("Guarda tus ajustes en un archivo para pasárselos a un amigo, o usa los suyos.", "Save your settings to a file to give a friend, or use theirs."), null);
            var shareRow = new WrapPanel { Margin = new Thickness(0, 4, 0, 0) };
            shareRow.Children.Add(SmallButton(L.T("Exportar ajustes…", "Export settings…"), ExportSettings));
            shareRow.Children.Add(SmallButton(L.T("Importar ajustes…", "Import settings…"), ImportSettings));
            settingsBody.Children.Add(shareRow);
            return;
            }

            if (settingsTab == "game")
            {
            // What larp takes at its start (Larp\options.ini and its two .cmd).
            Header(L.T("Al abrir el juego (larp)", "When the game starts (larp)"));
            LarpOptions.Caps gCaps = LarpOptions.Active;
            int gAt = settingsBody.Children.Count;
            var consoles = new List<string[]> {
                    new[] { "series-s", "Series S · recomendada para 6-12 GB", "Series S · recommended for 6-12 GB" },
                    new[] { "series-x", "Series X", "Series X" } };
            if (ProConsole.Offered) consoles.Add(new[] { "ps5-pro", "PS5 Pro · 12 GB o más", "PS5 Pro · 12 GB or more" });
            Choice(L.T("Consola", "Console"), "consoleTab", consoles.ToArray(), ProConsole.On(s) ? "ps5-pro" : s.Console, PickConsole);
            if (ProConsole.Offered)
                Note(L.T("PS5 Pro es el perfil de Vodka: el mismo juego (Series X) con casi todos los gráficos al máximo. Se guarda en los ajustes de F10 y, al volver a Series S o X, se recuperan los tuyos.",
                         "PS5 Pro is Vodka's profile: the same game (Series X) with almost every graphics setting raised. It is kept in the F10 settings and, back on Series S or X, yours return."), null);
            Note(string.Format(L.T("larp recomienda Series S para gráficas de 6 a 12 GB de memoria de vídeo (la tuya: {0:0.#} GB). Con Series X el launcher no elige consola: larp usa la que hayas elegido en F10, o Series X.",
                                   "larp recommends Series S for cards with 6 to 12 GB of video memory (yours: {0:0.#} GB). With Series X the launcher names no console: larp takes the one chosen in F10, else Series X."), hw.VramGb), null);
            Gate(gCaps.Has("console"), gAt);
            gAt = settingsBody.Children.Count;
            var rates = new List<string[]> {
                    new[] { "30", "30 (el del juego)", "30 (the game's)" }, new[] { "40", "40", "40" }, new[] { "60", "60", "60" } };
            if (ProConsole.Offered) rates.Insert(0, new[] { "20", "20", "20" });
            if (ProConsole.Offered) rates.Add(new[] { "120", "120", "120" });
            Choice(L.T("FPS que busca el juego", "Frames a second the game aims for"), "fps", rates.ToArray(),
                s.FrameRateNow.ToString(), v => s.FrameRate = int.Parse(v));
            Note(L.T("Manda sobre el límite de FPS del menú F10.", "It wins over the frame-rate cap of the F10 menu."), null);
            Gate(gCaps.HasEnv("LARP_FRAME_RATE"), gAt, true);
            gAt = settingsBody.Children.Count;

            Choice(L.T("Presupuesto de texturas (stream budget)", "Texture budget (stream budget)"), "budget", new[] {
                    new[] { "default", "El del juego", "The game's" }, new[] { "custom", "En MB", "In MB" } },
                s.StreamBudget > 0 ? "custom" : "default",
                v =>
                {
                    if (v == "default") s.StreamBudget = 0;
                    else if (s.StreamBudget <= 0) s.StreamBudget = 2000;
                    BuildSettingsLater();
                });
            if (s.StreamBudget > 0)
            {
                var box = new TextBox { Text = s.StreamBudget.ToString(), Width = 140, HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 0, 0, 6) };
                box.Style = (Style)w.FindResource("Field");
                TextBlock check = null;
                box.TextChanged += (o, e) =>
                {
                    long n;
                    bool ok = long.TryParse(box.Text.Trim(), out n) && n > 0 && n <= (Engines.Active == Engines.Vodka ? 17592186044415L : 9999999);
                    if (ok) s.StreamBudget = n;
                    if (check != null) check.Text = ok ? BudgetCheck() : L.T("Un número entero de MB, como 2000.", "A whole number of MB, as 2000.");
                };
                settingsBody.Children.Add(box);
                check = Note(BudgetCheck(), null);
            }
            Note(L.T("Para gráficas cuya memoria se llena (la fila VRAM del panel F9): el juego baja el detalle de las texturas para caber. Demasiado bajo, las texturas cargan y se van. Solo tiene efecto por debajo del del juego: 3977 MB en Series S y 6236 MB en Series X.",
                     "For a card whose memory fills (the VRAM row of the F9 panel): the game drops texture detail to fit. Too low, textures load and drop in turn. It only has an effect under the game's own: 3977 MB as a Series S, 6236 MB as a Series X."), null);
            Gate(gCaps.Has("stream-budget"), gAt);
            Switch(L.T("Ver el vídeo de introducción", "Show the intro video"),
                   L.T("Sin él, el juego va directo al menú (-skipToIIS).", "Without it, the game goes straight to the menu (-skipToIIS)."), s.Intro, v => s.Intro = v);
            Switch(L.T("Pantalla completa", "Full screen"),
                   L.T("El juego se abre a pantalla completa (sin bordes, la de larp). Apagado, se abre en ventana; en el juego también se cambia con F10 (modo de pantalla).",
                       "The game opens in full screen (borderless, larp's own). Off, it opens in a window; in the game F10 (display mode) changes it too."), s.Fullscreen, v => s.Fullscreen = v);
            Gate(gCaps.HasEnv("LARP_DISPLAY_MODE"), settingsBody.Children.Count - 1, true);
            LarpExtraOptions(gCaps);

            Header(L.T("En el juego", "In the game"));
            GameKeys();
            Header(L.T("Avanzado", "Advanced"));
            AdvancedButtons();
            return;
            }

            if (settingsTab == "modmenu") { ModMenuTab(); return; }

            if (settingsTab == "files")
            {
            Header(L.T("Carpetas y archivos", "Folders and files"));
            Folders();
            VersionsOnPc();
            StartOver();
            return;
            }

            Header(L.T("Acerca de", "About"));
            About();
        }

        void GameKeys()
        {
            Note(L.T("F10 abre los ajustes de larp: resolución, DLSS o FSR y su modo, frame gen, Reflex, idioma del juego y más. Se aplican al momento y larp los guarda en su carpeta de datos (data\\7952987A\\settings.ini); también puedes editarlos en Ajustes de Vodka si usas ese motor.",
                     "F10 opens larp's settings: resolution, DLSS or FSR and its mode, frame gen, Reflex, the game's language and more. They apply at once and larp keeps them in its data folder (data\\7952987A\\settings.ini); when using Vodka you can also edit them in Vodka settings."), null);
            Note(L.T("F9: panel de rendimiento.  F7: vista en primera persona.", "F9: performance panel.  F7: first-person view."), null);
            Note(L.T("Teclado y ratón funcionan solos. Para cambiar las teclas, edita bindings.ini (controls.ini en el larp 1.3.1 y anteriores) en la carpeta del motor que usas (en larp 1.x: copia controls.example.ini como controls.ini):\n",
                     "Keyboard and mouse work out of the box. To change keys, edit bindings.ini (controls.ini in larp 1.3.1 and earlier) in the folder of the engine you use (larp 1.x: copy controls.example.ini as controls.ini):\n") + Game.LarpDir, null);
            var larpRow = new WrapPanel();
            larpRow.Children.Add(SmallButton(L.T("Abrir la carpeta del motor", "Open the engine's folder"), () => OpenFolder(Game.LarpDir, false)));
            settingsBody.Children.Add(larpRow);
        }

        internal static Dictionary<string, string> CustomShaderNames()
        {
            var versions = LarpVersions.Local().Where(id => id.StartsWith("custom:"))
                .Select(id => new { Id = id, Version = VersionOf(id), Dir = LarpVersions.PathFor(id).TrimEnd('\\', '/') });
            var names = new Dictionary<string, string>();
            foreach (var group in versions.GroupBy(v => v.Version))
            {
                string label = "larp " + group.Key;
                if (group.Count() == 1) { names[group.First().Id] = label; continue; }
                foreach (var folder in group.GroupBy(v => Path.GetFileName(v.Dir), StringComparer.OrdinalIgnoreCase))
                    foreach (var item in folder)
                        names[item.Id] = label + " (" + (folder.Count() == 1 ? folder.Key : item.Dir) + ")";
            }
            return names;
        }

        void Folders()
        {
            PathRow(L.T("Juego", "Game"), s.GameDir, L.T("Cambiar", "Change"), () => { PickGame(); BuildSettingsLater(); });
            PathRow(L.T("Motor en uso", "Engine in use") + " (" + Engines.ActiveLabel + ")", Game.HasLarp ? Game.LarpDir : L.T("Ninguno todavía", "None yet"), L.T("Abrir", "Open"), () => OpenFolder(Game.LarpDir, false));
            PathRow(L.T("Partidas y ajustes del juego", "Saves and game settings"), s.DataDir, L.T("Abrir", "Open"), () => OpenFolder(s.DataDir, true));
            var copyRow = new WrapPanel { Margin = new Thickness(0, 2, 0, 0) };
            copyRow.Children.Add(SmallButton(L.T("Copiar partidas de Vodka, VIctory-NVIDIA o larp…", "Copy saves from Vodka, VIctory-NVIDIA or larp…"), CopySavesFromSettings));            settingsBody.Children.Add(copyRow);
            string active = ShaderFolder.ActiveKey;
            var engines = new List<Engine> { Engines.Larp, Engines.Vodka };
            engines.AddRange(Engines.Custom(s));
            var shared = new List<string>();
            foreach (var custom in CustomShaderNames())
            {
                string key = ShaderFolder.KeyOf(custom.Key), name = custom.Value;
                if (key == "larp") shared.Add(name);
                else engines.Add(new Engine { Key = key, Name = name });
            }
            foreach (Engine e in engines.OrderByDescending(x => x.Key == active))
            {
                ShaderRow(e);
                if (e.IsLarp)
                    foreach (string name in shared) Note(L.T("También los usa ", "Also used by ") + name, null);
            }
            PathRow(L.T("Registros", "Logs"), s.LogDir, L.T("Abrir", "Open"), () => OpenFolder(s.LogDir, true));
            PathRow(L.T("Copias de tus partidas", "Backups of your saves"),
                    L.T("Antes de cada inicio se copian (las 10 últimas). Actualizar el launcher no toca tus partidas.",
                        "Copied before every start (the last 10). Updating the launcher never touches your saves."),
                    L.T("Abrir", "Open"), () => OpenFolder(Profiles.Backups, true));
            PathRow(L.T("Informe para pedir ayuda", "Report to ask for help"),
                    L.T("Si el juego se cierra: el error del último inicio primero, corto para Discord", "If the game closes: the last start's error first, short for Discord"),
                    L.T("Copiar informe", "Copy report"), CopyReport);
            var logRow = new WrapPanel { Margin = new Thickness(0, 4, 0, 0) };
            logRow.Children.Add(SmallButton(L.T("Ver registro", "View log"), OpenLatestLog));
            settingsBody.Children.Add(logRow);
            SaveTools_();
        }

        void StartOver()
        {
            Header(L.T("Empezar de nuevo", "Start over"));
            Note(L.T("Restablecer devuelve los ajustes del juego (F10) a los que trae el motor. Borrar los datos deja el launcher como recién instalado; antes te pregunta si conservar tus partidas.",
                     "Reset brings the game's settings (F10) back to the engine's own. Clearing the data leaves the launcher as newly installed; it first asks whether to keep your saves."), null);
            var row = new WrapPanel { Margin = new Thickness(0, 4, 0, 0) };
            row.Children.Add(SmallButton(L.T("Restablecer ajustes del juego", "Reset the game's settings"), AskLarpDefaults));
            Button wipe = SmallButton(L.T("Borrar datos del launcher…", "Clear the launcher's data…"), AskWipe);
            wipe.Foreground = new SolidColorBrush(Color.FromRgb(0xFF, 0x8A, 0x8A));
            row.Children.Add(wipe);
            settingsBody.Children.Add(row);
        }

        void AdvancedButtons()
        {
            var buttons = new WrapPanel { Margin = new Thickness(0, 4, 0, 0) };
            buttons.Children.Add(SmallButton(L.T("Recomendado para mi PC", "Recommended for my PC"), () =>
                Ask(L.T("¿Volver a lo recomendado?", "Back to the recommended settings?"),
                    L.T("Consola según tu gráfica (" + hw.GpuName + "), 60 FPS, presupuesto de texturas del juego y sin intro. Lo del menú F10 no cambia" + (ProConsole.On(s) ? ", salvo lo que puso PS5 Pro, que vuelve a como estaba." : "."),
                        "Console by your card (" + hw.GpuName + "), 60 FPS, the game's texture budget and no intro. The F10 menu's settings stay" + (ProConsole.On(s) ? ", except what PS5 Pro set, which goes back to what it was." : ".")),
                    L.T("Sí", "Yes"), L.T("No", "No"), () =>
                    {
                        try { if (ProConsole.On(s)) ProConsole.Pick(s, "series-x", hw); }
                        catch (Exception e) { Message(L.T("No se pudo cambiar", "It could not be changed"), e.Message); return; }
                        s.ApplyDefaultsFor(hw, false); SaveQuietly(); BuildSettingsLater(); Refresh();
                    }, null)));
            settingsBody.Children.Add(buttons);
        }

        void About()
        {
            settingsBody.Children.Add(new TextBlock { Text = "ItsNotPasttelito VI", FontSize = 22, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 4, 0, 2) });
            Note(L.T("Versión ", "Version ") + Version + (Game.HasLarp ? "  ·  " + Engines.ActiveLabel : "") + "  ·  GPL-3.0", null);
            Note(L.T("Un launcher gratuito y de código abierto para jugar a GTA VI en PC con el motor que elijas (larp, Vodka u otro): lo descarga, lo configura, lo mantiene al día y cuida de tus partidas, para que solo tengas que pulsar Jugar.",
                     "A free, open-source launcher to play GTA VI on PC with the engine you choose (larp, Vodka or another): it downloads it, sets it up, keeps it up to date and looks after your saves, so all you do is press Play."), null);

            Header(L.T("Apóyanos", "Support us"));
            Note(L.T("Lo mejor que puedes hacer por el proyecto es darle una estrella en GitHub: es gratis, tarda un segundo y ayuda a que más gente lo encuentre. Si encuentras un fallo, cuéntanoslo en Discord.",
                     "The best thing you can do for the project is give it a star on GitHub: it is free, takes a second and helps more people find it. If you find a bug, tell us on Discord."), null);
            var support = new WrapPanel { Margin = new Thickness(0, 4, 0, 0) };
            Button star = SmallButton(L.T("★ Dar una estrella en GitHub", "★ Star it on GitHub"), () => OpenLink("https://github.com/" + (BuildInfo.Repo.Length > 0 ? BuildInfo.Repo : "ItsNotPasttelito/ItsNotPasttelito-VI")));
            star.Style = (Style)w.FindResource("Primary");
            star.FontSize = 13.5; star.Padding = new Thickness(16, 7, 16, 7); star.Margin = new Thickness(0, 0, 8, 0);
            support.Children.Add(star);
            support.Children.Add(SmallButton(L.T("Unirse al Discord", "Join the Discord"), () => OpenLink(DiscordInvite)));
            settingsBody.Children.Add(support);

            Header(L.T("Aviso legal", "Legal"));
            Note(L.T("No incluye el juego ni nada suyo: usa tu propia copia. Los archivos de NVIDIA (DLSS), AMD (FSR) y Microsoft que hay en la carpeta engine-files vienen tal cual del paquete oficial de larp, cada uno con su licencia.",
                     "It includes no game and nothing of it: it uses your own copy. The NVIDIA (DLSS), AMD (FSR) and Microsoft files in the engine-files folder come as they are from larp's official package, each under its licence."), null);
        }

        string BudgetCheck()
        {
            return s.StreamBudget >= s.GameStreamBudget
                ? string.Format(L.T("{0} MB no está por debajo del del juego ({1} MB en {2}): no cambia nada.", "{0} MB is not under the game's own ({1} MB as {2}): it changes nothing."),
                                s.StreamBudget, s.GameStreamBudget, ProConsole.Name(s))
                : string.Format(L.T("El juego usará {0} MB en vez de {1} MB.", "The game uses {0} MB instead of {1} MB."), s.StreamBudget, s.GameStreamBudget);
        }

        void BuildSettingsLater()
        {
            w.Dispatcher.BeginInvoke(new Action(() =>
            {
                if (overlaySettings.Visibility != Visibility.Visible) return;
                // The keyboard goes on where it was: the same control of the setting of the same name.
                var focused = Keyboard.FocusedElement as FrameworkElement;
                string name = "";
                for (DependencyObject up = focused; up != null && up != settingsBody && name.Length == 0; up = VisualTreeHelper.GetParent(up)) name = System.Windows.Automation.AutomationProperties.GetName(up);
                bool inside = focused != null && settingsBody.IsAncestorOf(focused);
                BuildSettings();
                if (!inside || name.Length == 0) return;
                settingsBody.UpdateLayout();
                var again = Within<FrameworkElement>(settingsBody).FirstOrDefault(x => System.Windows.Automation.AutomationProperties.GetName(x) == name);
                var part = again == null ? null : Within<FrameworkElement>(again).FirstOrDefault(x => x.GetType() == focused.GetType());
                if (part != null) part.Focus();
            }), DispatcherPriority.Background);
        }

        // ---- Logs, folders ------------------------------------------------------------------------------------

        /// larp's log of the last start, as launch.ps1 leaves it: play.log (with play.log.err added at its
        /// end once larp is closed). While larp runs, its log lines (play.log.err) if it has any.
        void OpenLatestLog()
        {
            string err = Game.PlayLogErr(s), outLog = Game.PlayLog(s);
            Game.MergeLogs(s); // (does nothing while a larp.exe of ours runs)
            if (File.Exists(err) && new FileInfo(err).Length > 0) OpenFile(err);
            else if (File.Exists(outLog) && new FileInfo(outLog).Length > 0) OpenFile(outLog);
            else Message(L.T("Aún no hay registros", "No logs yet"), L.T("Se crean al jugar.", "They are made when you play."));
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

        /// `make`: one of our folders, made when it is not there yet.
        static void OpenFolder(string dir, bool make)
        {
            try
            {
                if (make) Directory.CreateDirectory(dir);
                if (!Directory.Exists(dir)) return;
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
            dialogCheck.Visibility = Visibility.Collapsed;
            dialogCheck.IsChecked = false;
            dialogCheck2.Visibility = Visibility.Collapsed;
            dialogCheck2.IsChecked = false;
            dialogEscNothing = false;
            dialogYes.IsEnabled = true;
            if (dialogInput != null) dialogInput.Visibility = Visibility.Collapsed;
            ClearDialogExtra();
            overlayDialog.Visibility = Visibility.Visible;
            dialogYes.Focus();
        }

        // ---- The mod menu's notices -----------------------------------------------------------------

        string ModMenuRisks()
        {
            return L.T("• Son trucos: pueden estropear la experiencia de la historia, y es tentador activar cosas mientras juegas.\n" +
                       "• Es experimental: pueden surgir errores, fallos o cierres del juego.\n" +
                       "• Puede afectar a tus partidas guardadas si guardas con algo cambiado. El launcher guarda una copia de tus partidas cada vez que juegas (Ajustes > Carpetas y ayuda).\n" +
                       "• Solo modo historia, sin conexión.",
                       "• They are cheats: they can spoil the story, and it is tempting to turn things on while you play.\n" +
                       "• It is experimental: errors, glitches or game crashes may happen.\n" +
                       "• It can affect your saves if you save with something changed. The launcher keeps a copy of your saves every time you play (Settings > Folders and help).\n" +
                       "• Story mode only, offline.");
        }

        void AskModMenuOn(Action yes, Action no)
        {
            string text = string.Format(L.T("Kerosene permite trucos: armas, vehículos, personaje, teletransporte, noclip, clima y más. Ábrelo con {0}.\n\n",
                                            "Kerosene offers weapons, vehicles, character changes, teleport, noclip, weather and more. Open it with {0}.\n\n"), ViceX.KeroseneKey(Game.ModsDir))
                          + ModMenuRisks() + (s.Get("ViceX", "0") == "1" ? TwoMenusWarning() : "");
            List<string> other = Game.OtherMods();
            if (other.Count > 0)
            {
                var names = new List<string>();
                foreach (string f in other) names.Add(f);
                text += L.T("\n\nAtención: con el mod menu activado, larp también carga estos mods de fuera del launcher:\n",
                            "\n\nNote: with the mod menu on, larp also loads these mods from outside the launcher:\n")
                        + string.Join("\n", names.ToArray());
            }
            Ask(L.T("¿Activar Kerosene?", "Turn on Kerosene?"), text,
                L.T("Activar", "Turn on"), L.T("No activar", "Don't turn on"), yes, no);
        }

        /// At JUGAR with the mod menu on: Continue, or turn it off and play; "do not show again".
        void AskModMenuPlay(Action play)
        {
            Ask(L.T("Kerosene está activado", "Kerosene is on"),
                string.Format(L.T("Abre Kerosene con {0}.\n\n", "Open Kerosene with {0}.\n\n"), ViceX.KeroseneKey(Game.ModsDir)) + ModMenuRisks()
                    + L.T("\n\nPuedes desactivarlo ahora o cuando quieras en Ajustes.", "\n\nYou can turn it off now, or any time in Settings."),
                L.T("Continuar", "Continue"), L.T("Apagar Kerosene y jugar", "Turn off Kerosene and play"),
                () => { if (dialogCheck.IsChecked == true) { s.ModMenuPlayNotice = false; SaveQuietly(); } play(); },
                () => { s.ModMenu = false; if (dialogCheck.IsChecked == true) s.ModMenuPlayNotice = false; SaveQuietly(); ShowSummary(); play(); });
            dialogCheck.Content = L.T("No volver a mostrar este aviso", "Do not show this again");
            dialogCheck.Visibility = Visibility.Visible;
            dialogEscNothing = true;
        }

        void Message(string title, string text)
        {
            AppLog.Notice(title, text);
            Ask(title, text, L.T("Entendido", "OK"), null, null, null);
        }

        /// A message after which `then` goes on (with OK or Esc alike).
        void Message(string title, string text, Action then)
        {
            AppLog.Notice(title, text);
            Ask(title, text, L.T("Entendido", "OK"), null, then, then);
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
                    if (dialogEscNothing)
                    {
                        overlayDialog.Visibility = Visibility.Collapsed;
                        dialogYesAction = dialogNoAction = null;
                        dialogEscNothing = false;
                    }
                    else if (dialogYes.IsEnabled) CloseDialog(false);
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
            string key = state + "|" + L.Es + "|" + s.Console + s.FrameRate;
            if (key == presenceKey) return;
            if (state == "play" && !presenceKey.StartsWith("play")) playSinceUtc = DateTime.UtcNow;
            presenceKey = key;
            if (state == "compile")
                presence.Show(DiscordPresence.Activity(L.T("Compilando shaders", "Making shaders"), "Grand Theft Auto VI", null));
            else if (state == "play")
            {
                string how = ProConsole.Name(s) + " · " + s.FrameRateNow + " FPS";
                presence.Show(DiscordPresence.Activity(L.T("Jugando a Grand Theft Auto VI", "Playing Grand Theft Auto VI"), how, playSinceUtc));
            }
            else
                presence.Show(DiscordPresence.Activity(L.T("En el menú", "In the menu"), "Grand Theft Auto VI", null));
        }

        void OnClosing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            if (removingCache) { e.Cancel = true; return; }
            if (userModsInstalling) { e.Cancel = true; userModsClosing = true; larpStop.Cancel(); return; }
            if (homesteadInstalling) { e.Cancel = true; homesteadClosing = true; larpStop.Cancel(); return; }
            if (movingShaders) { e.Cancel = closeAfterMove = true; larpStop.Cancel(); return; }
            if (nrInstalling) { e.Cancel = true; nrClosing = true; larpStop.Cancel(); return; }
            if (overlaySettings.Visibility == Visibility.Visible) SaveQuietly();
            if (installingUpdate) { e.Cancel = true; return; }   // (its files are being put in place: seconds)
            if (compiling && !closingConfirmed)
            {
                e.Cancel = true;
                Ask(L.T("Se está compilando", "Shaders are being made"),
                    L.T("Si cierras el launcher, la compilación se cancela (lo hecho se guarda).", "If you close the launcher, making shaders stops (what is done is kept)."),
                    L.T("Cancelar y cerrar", "Stop and close"), L.T("Volver", "Back"),
                    () => { if (compiling) { KillCompile(); EndCompile(); } closingConfirmed = true; w.Close(); }, null);
            }
            if (!e.Cancel) StopPresence();
        }

        // ---- Tests: a picture of the window without showing it ---------------------------------------------

        public void Snapshot(string png, string view)
        {
            if (view == "settings") OpenSettings();
            else if (view.StartsWith("search:")) { OpenSettings("general"); settingsSearch.Text = view.Substring(7); BuildSettings(); }
            else if (view == "profiles") ShowProfilePicker();
            else if (view == "no-engine") Play();
            else if (view == "editor") ShowProfileEditor(CurrentProfile(), true);
            else if (view.StartsWith("settings:"))
            {
                // settings:<tab>[@<pixels>]: one section of the settings, scrolled down that far.
                string[] p = view.Substring(9).Split('@');
                if (p[0].StartsWith("larp+"))
                {
                    engineView = p[0].Substring(5); p[0] = "larp";
                    foreach (Engine e in engineView == "vodka" ? new List<Engine> { Engines.Vodka } : engineView == "custom" ? Engines.Custom(s) : new List<Engine>())
                    {
                        EngineState st = StateOf(e);
                        st.Asked = true;
                        try { st.List = Engines.Catalogue(e); st.Status = L.T("Lista actualizada.", "List updated."); } catch (Exception x) { st.Failed = true; st.Status = x.Message; }
                        st.CacheBytes = LarpVersions.ShaderCacheSize(Engines.CacheDir(e.Key));
                    }
                }
                if (p[0].StartsWith("vodka+")) { vodkaPage = p[0].Substring(6); p[0] = "vodka"; }
                settingsTab = p[0];
                showBackups = p[0] == "files";   // (the restore list shown in the picture)
                if (p[0] == "larp")
                {
                    // The releases and the cache size as they would be after "Find releases" (fetched here).
                    if (Environment.GetEnvironmentVariable("PASTTELITO_SNAPSHOT_NOSEARCH") != "1")
                    {
                        try { latestLarp = LarpVersions.Latest(); } catch (Exception) { }
                        try { SearchDone(LarpVersions.Catalogue(Variant), null); } catch (Exception e) { SearchDone(null, e); }
                    }
                    cacheBytes = LarpVersions.ShaderCacheSize(Engines.CacheDir(ShaderFolder.LarpKey));
                }
                OpenSettings();
                var fr = (FrameworkElement)w.Content;
                fr.Measure(new Size(w.Width, w.Height)); fr.Arrange(new Rect(new Size(w.Width, w.Height))); fr.UpdateLayout();
                if (p.Length > 1) settingsScroll.ScrollToVerticalOffset(double.Parse(p[1], System.Globalization.CultureInfo.InvariantCulture));
            }
            else if (view.StartsWith("settings@"))
            {
                // settings@<pixels>: the settings page scrolled down that far.
                OpenSettings();
                var sv = settingsBody.Parent as ScrollViewer;
                var fr = (FrameworkElement)w.Content;
                fr.Measure(new Size(w.Width, w.Height)); fr.Arrange(new Rect(new Size(w.Width, w.Height))); fr.UpdateLayout();
                if (sv != null) sv.ScrollToVerticalOffset(double.Parse(view.Substring(9), System.Globalization.CultureInfo.InvariantCulture));
            }
            else if (view == "larp-custom" || view == "larp-custom-error")
            {
                // "Add a custom version…": its choice (folder or larp.exe), or the message for a folder that is not larp's.
                settingsTab = "larp";
                OpenSettings();
                if (view == "larp-custom") AddCustom();
                else Message(L.T("Carpeta no válida", "Not a valid folder"), LarpVersions.AddCustom(s, Environment.GetFolderPath(Environment.SpecialFolder.Windows)) ?? "");
            }
            else if (view == "shortcut") ShortcutDialog();
            else if (view == "vodka-offer") AskVodka(() => { });
            else if (view == "language") AskLanguage();
            else if (view == "copy-saves")
                AskCopySaves(new Migration.Source { Data = @"C:\Users\Player\AppData\Roaming\app.skuza.vodka\data", IsVodka = true }, new Migration.Source { Data = Path.Combine(Game.VictoryNvidiaHome, "data") },
                             new Migration.Source { Data = @"C:\Users\you\Downloads\Larp\data", IsLarp = true }, () => { });
            else if (view == "notes" || view == "notes-end")
            {
                ShowNotes();
                var fr = (FrameworkElement)w.Content;
                fr.Measure(new Size(w.Width, w.Height)); fr.Arrange(new Rect(new Size(w.Width, w.Height))); fr.UpdateLayout();
                if (view == "notes-end") { notesScroll.ScrollToEnd(); fr.UpdateLayout(); }
            }
            else if (view == "update-badge")
            {
                // The main window with an update found: the badge beside the profile and the settings button.
                newer = new Release { Tag = "v1.0.12", Version = new Version(1, 0, 12), ZipSize = 40 << 20, Notes = "" };
                updateBadgeText.Text = string.Format(L.T("Actualización {0}", "Update {0}"), newer.Tag);
                updateBadge.Visibility = Visibility.Visible;
            }
            else if (view == "update-found" || view == "update-ask" || view == "update-progress")
            {
                // The update's steps as the window shows them, with a release made up here (nothing is fetched).
                var r = new Release { Tag = "v1.0.8", Version = new Version(1, 0, 8), ZipSize = 40 << 20,
                                      Notes = "ItsNotPasttelito VI v1.0.8: sample notes." };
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
                    compileBar.Value = 560; compilePercent.Text = "56 %"; compileDetail.Text = "40.0 MB";
                    btnCompileCancel.IsEnabled = false; btnCompileLog.Visibility = Visibility.Collapsed;
                }
            }
            else if (view == "setup") overlaySetup.Visibility = Visibility.Visible;
            else if (view == "compile")
            {
                overlayCompile.Visibility = Visibility.Visible;
                queued = 88519; making = 36919; compileBegan = DateTime.Now.AddMinutes(-7);
                ShowCompile();
            }
            else if (view.StartsWith("profile-delete"))
            {
                // profile-delete[-all][:<n>]: the delete dialog of profile n (default: the first one not in use), as
                // it opens (keep its saves) or with the second choice picked. Nothing is deleted.
                string[] p = view.Split(':');
                PlayerProfile target = null;
                int n;
                if (p.Length > 1 && int.TryParse(p[1], out n)) target = System.Linq.Enumerable.FirstOrDefault(ProfileList(), x => x.Id == n);
                if (target == null) target = System.Linq.Enumerable.FirstOrDefault(ProfileList(), x => x.Id != Profiles.Active) ?? CurrentProfile();
                OpenSettings("profiles");
                if (target != null) DeleteProfile(target);
                if (p[0] == "profile-delete-all" && snapshotPickDelete != null) snapshotPickDelete();
            }
            else if (view.StartsWith("nv-"))
            {
                // The NVIDIA crash notice with this PC's larp.exe and heap (read, never changed), and its outcomes.
                NvCrash c = NvGather() ?? new NvCrash { Exe = Game.LarpExe, Mb = NvFix.MbFor(hw), Now = 0 };
                if (view == "nv-crash") { if (c.Now >= c.Mb) c.Now = 0; ShowNvCrash(c); }   // (as on a PC still at the default)
                else if (view == "nv-crash-raised") { c.Now = c.Mb; ShowNvCrash(c); }
                else if (view == "nv-crash-real") ShowNvCrash(c);
                else if (view == "nv-wait") NvWaitDialog(c);
                else if (view == "nv-cancelled") NvResult(c, true, null, -1, c.Now, c.Said);
                else if (view == "nv-done") NvResult(c, false, null, 0, c.Mb, "");
                else if (view == "nv-failed") NvResult(c, false, null, 1, 0, "in no profile, shader heap not set (the driver's 512 MiB)");
                else if (view == "nv-plain") PlainClosedNotice(true);
            }
            else if (view == "imported") ImportedCard(CurrentProfile());
            else if (view.StartsWith("import:")) ImportSave(view.Substring(7));   // (what the window would ask; nothing imported)
            else if (view == "ultimate") { OpenSettings(); AskUltimate(() => { }); }
            else if (view == "notice") Message(NoticeTitle, NoticeText);
            else if (view == "dialog") Message(L.T("Texto de ejemplo", "Sample"), L.T("Texto de ejemplo para ver el diálogo.", "Sample text."));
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
