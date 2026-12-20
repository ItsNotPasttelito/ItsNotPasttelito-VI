using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;

namespace Pasttelito
{
    public sealed partial class Ui
    {
        internal static readonly string[][] VodkaPages = {
            new[] { "graphics", "Gráficos", "Graphics" }, new[] { "display", "Pantalla", "Display" },
            new[] { "controls", "Controles", "Controls" }, new[] { "game", "Juego", "Game" },
            new[] { "advanced", "Avanzado", "Advanced" }, new[] { "components", "Componentes", "Components" }
        };
        string vodkaPage = "graphics";
        bool vodkaExpanded, vodkaModern;
        Dictionary<string,string> vodkaNow;
        Dictionary<int,Dictionary<string,string>> vodkaUndo;
        bool vodkaUndoMfg;
        int vodkaUndoAt;

        string VkValue(string key)
        {
            return VodkaSettings.Read(s, VodkaSettings.Options[key], vodkaNow);
        }

        void VodkaTab()
        {
            if (!VodkaPages.Any(p => p[0] == vodkaPage)) vodkaPage = "graphics";
            var bar = Part<WrapPanel>("VodkaNav");
            bar.Children.Clear();
            bar.Visibility = Visibility.Visible;
            foreach (var page in VodkaPages)
            {
                string id = page[0];
                var button = new RadioButton { Content = L.T(page[1], page[2]), GroupName = "VodkaPages",
                    IsChecked = id == vodkaPage, Style = (Style)w.FindResource("Pill"), Padding = new Thickness(11, 7, 11, 7) };
                button.Checked += (sender, e) => { vodkaPage = id; BuildSettingsLater(); settingsScroll.ScrollToTop(); };
                bar.Children.Add(button);
            }
            vodkaModern = ProConsole.Offered;
            if (!vodkaModern) Note(L.T("Usas una versión anterior a Vodka 0.8.0. Algunos ajustes pueden no tener efecto.",
                "You are using Vodka before 0.8.0. Some settings may have no effect."), null);
            if (vodkaPage == "components") { ComponentsTab(); return; }
            try { vodkaNow = Components.Read(NeuralRendering.F10()); }
            catch (Exception ex) { Note(ex.Message, null); return; }

            bool modes = vodkaPage == "advanced" && Game.Prepares && LarpOptions.Active.PrepareModes;
            var options = VodkaOptions.All.Where(o => o.Page == vodkaPage && o.Target != "bindings" && (o.Key != "prepareMode" || modes)).ToArray();
            foreach (var group in options.GroupBy(o => o.Group))
            {
                if (group.Key == "Controller") VodkaKeysPage();
                var first = group.First();
                if (first.Advanced && !vodkaExpanded) continue;
                SubHeader(L.T(first.GroupEs, first.Group).ToUpperInvariant());
                foreach (var o in group.Where(o => o.Kind != "fold")) VodkaRow(o);
                if (group.Key == "Overrides" && !indexing) VodkaRow(VodkaSettings.Options["experimental"]);
            }
            string page0 = vodkaPage;
            string reset = L.T("Restablecer sección", "Reset section");
            var clear = SmallButton(reset, () => Ask(reset, L.T("Se restablecerán los ajustes de esta sección en todos los perfiles.",
                "Settings in this section will be reset for all profiles."), reset, L.T("Cancelar", "Cancel"), () =>
            {
                string before = null;
                bool had = File.Exists(VodkaKeys.FileName);
                if (page0 == "controls")
                    try { if (had) before = File.ReadAllText(VodkaKeys.FileName); var keys = VodkaKeys.Load(s); keys.Reset(); keys.Save(s); }
                    catch (Exception ex) { Message("bindings.ini", ex.Message); return; }
                if (VodkaApply(options.Where(o => o.Target != "ui").ToDictionary(o => o.Key, o => o.Default), false, false) || page0 != "controls") return;
                // (The rest could not be: the keys go back too.)
                try { if (had) Profiles.Atomic(VodkaKeys.FileName, before); else File.Delete(VodkaKeys.FileName); }
                catch (Exception ex) { AppLog.Write("bindings.ini: " + ex.Message); }
            }, null));
            clear.HorizontalAlignment = HorizontalAlignment.Left;
            clear.Margin = new Thickness(0, 18, 0, 12);
            settingsBody.Children.Add(clear);
        }

        void VodkaChange(string key, string value)
        {
            if (key == "console") { PickConsole(value); return; }
            if (key == "preset")
            {
                if (value != "custom") VodkaApply(VodkaPreset(value), true, false);
                return;
            }
            var changes = new Dictionary<string,string> { {key, value} };
            // (What was bought is asked here too, as in the engine's section.)
            if (value == "true" && (key == "ultimateEdition" || key == "viceCityPack"))
            {
                Action yes = () => VodkaApply(changes, false, false);
                if (key == "ultimateEdition") AskUltimate(yes); else AskVintage(yes);
                BuildSettingsLater();
                return;
            }
            VodkaApply(changes, false, false);
        }

        bool VodkaApply(Dictionary<string,string> changes, bool preset, bool undo)
        {
            try
            {
                var next = s.Copy();
                var f10 = new Dictionary<string,string>();
                var before = new Dictionary<int,Dictionary<string,string>>();
                bool mfg = Components.UseMfg(s);
                string console = null;
                foreach (var item in changes)
                {
                    var o = VodkaSettings.Options[item.Key];
                    if (!o.Valid(item.Value)) throw new ArgumentException(L.T("Valor no válido para ", "Invalid value for ") + o.Label);
                    if (o.Key == "console") console = item.Value;
                    else if (o.Target == "launch") VodkaSettings.Launch(next, o, item.Value);
                    else f10.Add(o.Key, item.Value);
                }
                Func<int,Dictionary<string,string>,Dictionary<string,string>> edit = null;
                if (undo || f10.Count > 0) edit = (profile, now) =>
                {
                    if (undo && vodkaUndo.ContainsKey(profile)) return vodkaUndo[profile];
                    if (preset) before[profile] = f10.Keys.ToDictionary(k => k, k => now.ContainsKey(k) ? now[k] : "default");
                    // (As Vodka's launcher: the 3x or 4x the new generator does not do goes to 2x, in the profiles that have it.)
                    string gen, rate;
                    if (f10.TryGetValue("frame_generator", out gen) && !f10.ContainsKey("frame_generation") && now.TryGetValue("frame_generation", out rate) && (rate == "3x" || rate == "4x") &&
                        (gen == "fsr" || gen == "default" && !hw.IsNvidiaRtx || gen == "xess" && !hw.IsIntel))
                        return new Dictionary<string,string>(f10) { { "frame_generation", "2x" } };
                    return f10;
                };
                ProConsole.Apply(s, next, console, hw, edit);
                if (preset) { vodkaUndo = before; vodkaUndoMfg = mfg; vodkaUndoAt = Profiles.Revision; }
                else if (undo || console != null) vodkaUndo = null;
                if (console != null) BuildConsole();
                BuildSettingsLater();
                return true;
            }
            catch (Exception ex) { Message(L.T("No se pudo cambiar", "It could not be changed"), ex.Message); }
            BuildSettingsLater();
            return false;
        }

        Dictionary<string,string> VodkaPreset(string id)
        {
            var p = VodkaOptions.Presets.First(row => row[0] == id);
            bool rtx = hw.IsNvidiaRtx;
            bool int8 = Components.Int8(s, hw) != "off" && Components.Get("int8").Ready;
            bool streamline = Streamline.Ready || Streamline.In(Path.Combine(Game.LarpDir, "bin"));
            bool unlock = rtx && hw.RtxSeries < 40 && !int8 && streamline && VkValue("neural_rendering") != "on"
                && (Components.Get("mfg").Ready || File.Exists(s.Get("Vk.mfgUnlocker", "")));
            return new Dictionary<string,string> {
                { "upscaler", rtx ? "dlss" : "fsr" }, { "upscaler_mode", p[1] },
                { "frame_generation", "2x" }, { "frame_generator", streamline && (hw.HasDlssFrameGen || int8 || unlock) ? "dlss" : "fsr" },
                { "useMfgUnlocker", unlock ? "true" : "false" },
                { "texture_detail", id == "max-fps" ? "1 level down" : "full" }, { "draw_scale", p[2] },
                { "lod_scale", "default" }, { "crowd_density", p[3] }, { "traffic_density", p[3] }
            };
        }

        string VodkaCurrentPreset()
        {
            foreach (var p in VodkaOptions.Presets)
                if (VodkaPreset(p[0]).All(k => k.Key.StartsWith("frame_") || k.Key == "useMfgUnlocker" || VkValue(k.Key) == k.Value))
                    return p[0];
            return "custom";
        }

        string VodkaReason(string key, string choice)
        {
            string up = VkValue("upscaler"), gen = VkValue("frame_generator"), rate = VkValue("frame_generation");
            bool fg = rate != "default" && rate != "off", dlss = gen == "default" || gen == "dlss";
            if (choice == "ps5-pro" && !vodkaModern) return L.T("Necesita Vodka 0.8.0.", "Requires Vodka 0.8.0.");
            if (key == "frame_rate" && !vodkaModern && (choice == "120" || choice == "20")) return L.T("Necesita Vodka 0.8.0.", "Requires Vodka 0.8.0.");
            if ((choice == "3x" || choice == "4x") && (gen == "fsr" || gen == "default" && !hw.IsNvidiaRtx || gen == "xess" && !hw.IsIntel))
                return L.T("Este generador solo admite 2× en tu tarjeta.", "This generator only supports 2× on your GPU.");
            if (choice == "native" && key == "upscaler_mode" && s.Console == "series-s" &&
                (!hw.IsNvidiaRtx || up != "default" && up != "dlss" || new[] {"3840x2400","3840x2160","3440x1440","2560x1600"}.Contains(VkValue("resolution"))))
                return L.T("En Series S, DLAA requiere DLSS y hasta 2560×1440.", "Series S DLAA requires DLSS and up to 2560×1440.");
            if (choice == "cas" && (up == "fsr" || !hw.IsNvidiaRtx)) return L.T("Necesita DLSS.", "Requires DLSS.");
            if ((key == "neural_rendering" || key == "frame_warp") && VkValue(key) == "on") return null;
            if (!hw.IsNvidiaRtx && (choice == "dlss" || new[] { "dlssPreset","dlssInt8","ray_reconstruction","reflex","mfgUnlocker",
                "useMfgUnlocker","frame_warp","frame_warp_reach","neural_rendering","neural_rendering_scale" }.Contains(key)))
                return L.T("Necesita una tarjeta NVIDIA RTX.", "Requires an NVIDIA RTX GPU.");
            if (key == "driverProfile" && !hw.IsNvidia) return L.T("Necesita una tarjeta NVIDIA.", "Requires an NVIDIA GPU.");
            if (key == "dlssInt8" && !Components.Get("int8").Suits(hw)) return L.T("Solo para RTX 20 y 30.", "RTX 20 and 30 only.");
            if (key == "useMfgUnlocker" && (!Components.Get("mfg").Suits(hw) || hw.RtxSeries == 40 && (!fg || rate == "2x" || !dlss)))
                return L.T("Para RTX 20/30 o DLSS 3× y 4× en RTX 40.", "For RTX 20/30 or DLSS 3× and 4× on RTX 40.");
            if (key == "frame_generator" && !fg) return L.T("Activa la generación de fotogramas.", "Turn on frame generation first.");
            if (key.StartsWith("frame_warp") && fg && !dlss) return L.T("Frame Warp requiere generación DLSS.", "Frame Warp requires DLSS frame generation.");
            if (key == "frame_warp_reach" && VkValue("frame_warp") != "on") return L.T("Activa Frame Warp.", "Turn on Frame Warp first.");
            if (key == "neural_rendering_scale" && VkValue("neural_rendering") != "on") return L.T("Activa el renderizado neuronal.", "Turn on neural rendering first.");
            if (up == "off" && (key.StartsWith("upscaler_") || key.StartsWith("neural_") || key.StartsWith("frame_warp")))
                return L.T("Elige DLSS, FSR o XeSS.", "Choose DLSS, FSR or XeSS.");
            if (key == "upscaler_sharpener" && (up == "xess" || VkValue("upscaler_sharpening") == "off"))
                return L.T("Activa la nitidez con DLSS o FSR.", "Enable sharpening with DLSS or FSR.");
            if ((key == "dlssPreset" || key == "ray_reconstruction" || key == "dlssInt8" && !(fg && dlss)) && up != "default" && up != "dlss")
                return L.T("Elige DLSS o Auto.", "Choose DLSS or Auto.");
            if (key.StartsWith("hdr_") && VkValue("hdr") != "on") return L.T("Activa HDR.", "Turn on HDR first.");
            if (key == "first_person_fov" && VkValue("first_person") != "on") return L.T("Activa la primera persona.", "Turn on first-person view first.");
            if ((key.StartsWith("dsTrigger") || key == "dsLightbar") && VkValue("dsInput") == "sdl")
                return L.T("SDL desactiva los gatillos y la barra de luz.", "SDL disables the triggers and light bar.");
            return null;
        }

        void VodkaRow(VodkaOption o)
        {
            string value = o.Kind == "preset" ? VodkaCurrentPreset() : VkValue(o.Key);
            string reason = VodkaReason(o.Key, null);
            bool changed = o.Target != "ui" && value != o.Default;
            var row = new DockPanel { LastChildFill = true };
            var reset = SmallButton("↺", () => VodkaChange(o.Key, o.Default));
            reset.Width = 32; reset.Padding = new Thickness(3); reset.Margin = new Thickness(8,0,0,0);
            reset.FontSize = 18; reset.ToolTip = L.T("Restablecer", "Reset"); reset.VerticalAlignment = VerticalAlignment.Center;
            reset.Visibility = changed ? Visibility.Visible : Visibility.Hidden;
            if (o.Target != "ui") { DockPanel.SetDock(reset, Dock.Right); row.Children.Add(reset); }
            var control = VodkaControl(o, value);
            control.IsEnabled = reason == null;
            System.Windows.Automation.AutomationProperties.SetName(control, o.Label);
            control.Opacity = reason == null ? 1 : 0.45;
            control.VerticalAlignment = VerticalAlignment.Center;
            DockPanel.SetDock(control, Dock.Right);
            row.Children.Add(control);
            var info = new StackPanel { Margin = new Thickness(0,0,16,0) };
            var label = new TextBlock { Text = o.Label, FontSize = 14, FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap };
            if (changed) label.Foreground = Brushes.LightPink;
            info.Children.Add(label);
            string help = reason ?? o.Help;
            if (o.Kind == "folder" || o.Kind == "dll") if (value.Length > 0) help += "\n" + value;
            if (help != "") info.Children.Add(new TextBlock { Text = help, Style = (Style)w.FindResource("Note"),
                FontSize = 12.5, Margin = new Thickness(0,3,0,0), TextWrapping = TextWrapping.Wrap, ToolTip = o.Help });
            row.Children.Add(info);
            settingsBody.Children.Add(new Border { Tag = o.Values.Length == 0 ? null : string.Join(" ", o.Values.Select((v, i) => o.Caption(i))), Child = row, Background = (Brush)w.FindResource("Card"), CornerRadius = new CornerRadius(10),
                BorderBrush = (Brush)w.FindResource("Line"), BorderThickness = new Thickness(1), Padding = new Thickness(14,10,12,10), Margin = new Thickness(0,0,0,6) });
        }

        /// One row of these pages: what it is, its control and the way back to its default.
        Border VodkaCard(string title, string help, FrameworkElement control, Button reset)
        {
            var row = new DockPanel { LastChildFill = true };
            if (reset != null)
            {
                reset.Width = 32; reset.Padding = new Thickness(3); reset.Margin = new Thickness(8, 0, 0, 0); reset.FontSize = 18;
                reset.VerticalAlignment = VerticalAlignment.Center;
                DockPanel.SetDock(reset, Dock.Right);
                row.Children.Add(reset);
            }
            control.VerticalAlignment = VerticalAlignment.Center;
            if (control is CheckBox) System.Windows.Automation.AutomationProperties.SetName(control, title);
            DockPanel.SetDock(control, Dock.Right);
            row.Children.Add(control);
            var info = new StackPanel { Margin = new Thickness(0, 0, 16, 0), VerticalAlignment = VerticalAlignment.Center };
            info.Children.Add(new TextBlock { Text = title, FontSize = 14, FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap });
            if (!string.IsNullOrEmpty(help))
                info.Children.Add(new TextBlock { Text = help, Style = (Style)w.FindResource("Note"), Margin = new Thickness(0, 3, 0, 0), TextWrapping = TextWrapping.Wrap });
            row.Children.Add(info);
            var card = new Border { Child = row, Background = (Brush)w.FindResource("Card"), CornerRadius = new CornerRadius(10), BorderBrush = (Brush)w.FindResource("Line"),
                                    BorderThickness = new Thickness(1), Padding = new Thickness(14, 10, 12, 10), Margin = new Thickness(0, 0, 0, 6) };
            settingsBody.Children.Add(card);
            return card;
        }

        FrameworkElement VodkaControl(VodkaOption o, string value)
        {
            string key = o.Key;
            Action<string> set = v => VodkaChange(key, v);
            if (o.Kind == "switch" || o.Kind == "toggle")
                // (The engine's switch hides the bar; this one says whether it shows, as Vodka's own "Shown / Hidden".)
                if (key == "hidePipelineBanner") return Toggle(value != "true", on => set(on ? "false" : "true"));
                else return Toggle(value == "on" || value == "true" || value == "default" && o.Detail == "on", on =>
                {
                    if (o.Kind == "toggle") set(on ? "true" : "false");
                    else if (o.Detail == "on") set(on ? "default" : "off");
                    else set(on ? "on" : key == "hdr" ? "default" : "off");
                });
            int at = Array.IndexOf(o.Values, value);
            if (o.Kind == "slider")
            {
                var panel = new StackPanel { Orientation = Orientation.Horizontal };
                int start = at <= 0 && o.Offset == 1 ? Array.IndexOf(o.Values, key == "gamma" ? "15" : o.Detail) : at;
                start = Math.Max(0, start - o.Offset);
                var slider = new Slider { Style = (Style)w.FindResource("VodkaSlider"), Width = 120, Maximum = double.Parse(o.Max), Value = start, IsSnapToTickEnabled = true, IsMoveToPointEnabled = true };
                string caption = at <= 0 && o.Detail == "100%" ? "100%" : o.Caption(Math.Max(0, at));
                var number = new TextBlock { Width = 80, TextAlignment = TextAlignment.Right, Text = caption, FontSize = 12, VerticalAlignment = VerticalAlignment.Center };
                slider.ValueChanged += (x,e) => number.Text = o.Caption((int)slider.Value + o.Offset);
                Action save = () => { if ((int)slider.Value != start) set(o.Values[(int)slider.Value + o.Offset]); };
                slider.AddHandler(Mouse.MouseUpEvent, new MouseButtonEventHandler((x,e) => save()), true);
                slider.KeyUp += (x,e) => save();
                panel.Children.Add(slider); panel.Children.Add(number); return panel;
            }
            if (o.Kind == "integer" || o.Kind == "decimal")
            {
                var panel = new StackPanel { Orientation = Orientation.Horizontal };
                var input = new TextBox { Text = value, Width = 130, Style = (Style)w.FindResource("Field"), ToolTip = L.T("Vacío para Auto", "Blank for Auto") };
                Action save = () => { string v = input.Text.Trim().Replace(',', '.'); if (v != value) { input.Text = value; set(v); } };
                input.LostKeyboardFocus += (x,e) => save();
                input.KeyDown += (x,e) => { if (e.Key == Key.Enter) { save(); e.Handled = true; } };
                panel.Children.Add(input); panel.Children.Add(new TextBlock { Text = "  " + o.Unit, Width = 45, VerticalAlignment = VerticalAlignment.Center });
                return panel;
            }
            if (o.Kind == "fold") return SmallButton(vodkaExpanded ? L.T("Ocultar  ▴","Hide  ▴") : L.T("Mostrar  ▾","Show  ▾"),
                () => { vodkaExpanded = !vodkaExpanded; BuildSettingsLater(); });
            if (o.Kind == "action") return SmallButton(L.T("Aplicar perfil", "Apply profile"), () =>
            {
                string exe = NvFix.VodkaExe();
                if (exe != null && !Game.AnyGameRunning()) Ask(o.Label, o.Help, L.T("Aplicar", "Apply"), L.T("Cancelar", "Cancel"),
                    () => NvApply(new NvCrash { Vodka = true, Exe = exe, Mb = 1024 }), null);
                else Message(o.Label, L.T("Comprueba el motor y cierra el juego.", "Check the engine and close the game."));
            });
            if (o.Kind == "folder" || o.Kind == "dll") return SmallButton(L.T("Elegir…", "Choose…"), () =>
            {
                if (o.Kind == "folder")
                {
                    string folder = FolderPicker.Pick(new System.Windows.Interop.WindowInteropHelper(w).Handle, o.Label, L.T("Elegir","Choose"), value);
                    if (folder != null) set(folder);
                }
                else
                {
                    var dialog = new Microsoft.Win32.OpenFileDialog { Filter = "DLL|*.dll", Title = o.Label };
                    if (dialog.ShowDialog(w) == true) set(dialog.FileName);
                }
            });

            var pick = SmallButton((at < 0 ? value : o.Caption(at)) + "   ▾", null);
            pick.Margin = new Thickness(0); pick.MinWidth = 142; pick.MaxWidth = 245;
            pick.Click += (x,e) =>
            {
                var menu = new ContextMenu { PlacementTarget = pick, Placement = PlacementMode.Bottom, MinWidth = pick.ActualWidth };
                for (int i = 0; i < o.Values.Length; ++i)
                {
                    if (i > 0 && o.English[i] == o.English[0]) continue;
                    string v = o.Values[i], why = VodkaReason(key, v);
                    var item = new MenuItem { Header = o.Caption(i), IsChecked = i == at || (i == 0 && at > 0 && o.English[at] == o.English[0]), IsEnabled = why == null && v != "custom", ToolTip = why };
                    ToolTipService.SetShowOnDisabled(item, true);
                    item.Click += (a,b) => set(v);
                    menu.Items.Add(item);
                }
                menu.IsOpen = true;
            };
            if (o.Kind != "preset") return pick;
            var tools = new StackPanel { Orientation = Orientation.Horizontal };
            tools.Children.Add(pick);
            var back = SmallButton(L.T("Deshacer","Undo"), () => VodkaApply(new Dictionary<string,string> {
                { "useMfgUnlocker", vodkaUndoMfg ? "true" : "false" } }, false, true));
            if (vodkaUndoAt != Profiles.Revision) vodkaUndo = null;   // (of profiles that are no longer the same)
            back.IsEnabled = vodkaUndo != null; back.Margin = new Thickness(8,0,0,0);
            tools.Children.Add(back);
            return tools;
        }
    }
}
