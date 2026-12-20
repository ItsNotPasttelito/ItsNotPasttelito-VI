// Controls and INI compatibility adapted from skuza-oss/vodka 0.8.1
// launcher (GPL-3.0): bindings.rs, controls.ts, pages/settings and locales/es.ts.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace Pasttelito
{
    internal sealed class VodkaKeys
    {
        internal static readonly string[] Options = {
            "Enabled", "Sensitivity", "NativeAim", "AimSensitivity", "InvertY", "MenuMouse", "Prompts",
            "KeyboardDriving", "VehicleAutoCenter", "NativeActions", "AutoPadLayout", "WheelWeaponSwitch", "SprintMode"
        };
        internal static readonly string[] Actions = {
            "Headlights", "QuickThrow", "SwitchShoulder", "Dive", "VehicleAim", "Horn",
            "Handbrake", "AircraftYawLeft", "AircraftYawRight", "AircraftPitchForward", "AircraftPitchBack", "AircraftGear",
            "Focus", "RightStickMouse", "MoveUp", "MoveDown", "MoveLeft", "MoveRight",
            "Sprint", "RT", "LT", "A", "B", "X",
            "Y", "LB", "RB", "LS", "RS", "Menu",
            "View", "DpadUp", "DpadDown", "DpadLeft", "DpadRight", "LookUp",
            "LookDown", "LookLeft", "LookRight",
        };
        internal static readonly HashSet<string> Single = new HashSet<string> {
            "Headlights", "QuickThrow", "SwitchShoulder", "Dive", "VehicleAim", "Horn", "Handbrake", "AircraftYawLeft", "AircraftYawRight", "AircraftGear", "RightStickMouse"
        };
        static readonly HashSet<string> Backfill = new HashSet<string> {
            "Headlights", "QuickThrow", "SwitchShoulder", "Dive", "VehicleAim", "Horn", "Handbrake", "AircraftYawLeft", "AircraftYawRight", "AircraftPitchForward", "AircraftPitchBack", "AircraftGear", "Focus", "RightStickMouse"
        };
        internal static readonly Dictionary<string,string> Defaults = new Dictionary<string,string> {
            { "Enabled", "1" }, { "Sensitivity", "0.135" }, { "NativeAim", "1" }, { "AimSensitivity", "0.0015" },
            { "InvertY", "0" }, { "MenuMouse", "1" }, { "Prompts", "auto" }, { "KeyboardDriving", "1" },
            { "VehicleAutoCenter", "auto" }, { "NativeActions", "1" }, { "AutoPadLayout", "1" },
            { "WheelWeaponSwitch", "1" }, { "SprintMode", "tap" },
            { "Headlights", "H" },
            { "QuickThrow", "G" },
            { "SwitchShoulder", "X" },
            { "Dive", "Ctrl" },
            { "VehicleAim", "Mouse2" },
            { "Horn", "N" },
            { "Handbrake", "Space" },
            { "AircraftYawLeft", "Q" },
            { "AircraftYawRight", "E" },
            { "AircraftPitchForward", "Shift" },
            { "AircraftPitchBack", "Ctrl" },
            { "AircraftGear", "G" },
            { "Focus", "CapsLock, Mouse4" },
            { "RightStickMouse", "Alt" },
            { "MoveUp", "W" },
            { "MoveDown", "S" },
            { "MoveLeft", "A" },
            { "MoveRight", "D" },
            { "Sprint", "" },
            { "RT", "Mouse1" },
            { "LT", "Mouse2" },
            { "A", "Shift, Enter" },
            { "B", "R, Backspace" },
            { "X", "Space, X" },
            { "Y", "F" },
            { "LB", "Tab" },
            { "RB", "Q, Mouse5" },
            { "LS", "Ctrl" },
            { "RS", "C, Mouse3" },
            { "Menu", "Esc" },
            { "View", "V" },
            { "DpadUp", "Up" },
            { "DpadDown", "Down" },
            { "DpadLeft", "Left" },
            { "DpadRight", "E, Right" },
            { "LookUp", "I" },
            { "LookDown", "K" },
            { "LookLeft", "J" },
            { "LookRight", "L" },
        };
        const string Header =
            "# Edit while the game is closed, or live via F10 -> Key bindings.\n" +
            "# Multiple keys for one button are separated by commas. Mouse1 = left, Mouse2 = right.\n" +
            "# These actions accept only one key each: Headlights, QuickThrow, SwitchShoulder, Dive, VehicleAim, Horn, Handbrake, AircraftYawLeft, AircraftYawRight, AircraftGear, RightStickMouse\n" +
            "# A-Z, 0-9, named keys (CapsLock, Shift, Ctrl, Alt, Mouse1..5, WheelUp/WheelDown, F1..F12,\n" +
            "# Num0..Num9, Arrows), or Windows virtual key codes such as 0xA2.\n" +
            "# Live hotkeys: F5 = on-foot mode, F6 = cursor lock, F7 = first-person, F8 = auto-center, [/] = AimSensitivity\n" +
            "# Enabled = 0 disables VODKA's mouse and keyboard input.\n";

        static void Names(Dictionary<string,string> map, string value, params string[] aliases)
        {
            foreach (string alias in aliases) map[alias] = value;
        }

        static Dictionary<string,string> KeyNames()
        {
            var map = new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
            Names(map, "Mouse1", "MOUSE1", "LMB", "LEFTMOUSE");
            Names(map, "Mouse2", "MOUSE2", "RMB", "RIGHTMOUSE");
            Names(map, "Mouse3", "MOUSE3", "MMB");
            Names(map, "Mouse4", "MOUSE4", "MB4", "XBUTTON1");
            Names(map, "Mouse5", "MOUSE5", "MB5", "XBUTTON2");
            Names(map, "WheelUp", "WHEELUP");
            Names(map, "WheelDown", "WHEELDOWN");
            Names(map, "Backspace", "BACKSPACE", "BKSP", "BACK");
            Names(map, "Tab", "TAB");
            Names(map, "Enter", "ENTER", "RETURN");
            Names(map, "Shift", "SHIFT");
            Names(map, "LShift", "LSHIFT", "LEFT_SHIFT", "LEFTSHIFT");
            Names(map, "RShift", "RSHIFT", "RIGHT_SHIFT", "RIGHTSHIFT");
            Names(map, "Ctrl", "CTRL", "CONTROL");
            Names(map, "LCtrl", "LCTRL", "LCONTROL", "LEFT_CTRL", "LEFTCTRL");
            Names(map, "RCtrl", "RCTRL", "RCONTROL", "RIGHT_CTRL", "RIGHTCTRL");
            Names(map, "Alt", "ALT", "MENU");
            Names(map, "LAlt", "LALT", "LMENU", "LEFT_ALT", "LEFTALT");
            Names(map, "RAlt", "RALT", "RMENU", "RIGHT_ALT", "RIGHTALT");
            Names(map, "CapsLock", "CAPSLOCK", "CAPS");
            Names(map, "Esc", "ESC", "ESCAPE");
            Names(map, "Space", "SPACE", "SPACEBAR");
            Names(map, "PageUp", "PAGEUP", "PGUP");
            Names(map, "PageDown", "PAGEDOWN", "PGDN");
            Names(map, "End", "END");
            Names(map, "Home", "HOME");
            Names(map, "Insert", "INSERT", "INS");
            Names(map, "Delete", "DELETE", "DEL");
            Names(map, "Left", "LEFT", "ARROW_LEFT");
            Names(map, "Up", "UP", "ARROW_UP");
            Names(map, "Right", "RIGHT", "ARROW_RIGHT");
            Names(map, "Down", "DOWN", "ARROW_DOWN");
            Names(map, "0xBA", "SEMICOLON");
            Names(map, "0xBB", "EQUALS", "PLUS");
            Names(map, "0xBC", "COMMA");
            Names(map, "0xBD", "MINUS");
            Names(map, "0xBE", "PERIOD", "DOT");
            Names(map, "0xBF", "SLASH");
            Names(map, "0xC0", "GRAVE", "TILDE");
            Names(map, "0xDB", "LBRACKET");
            Names(map, "0xDC", "BACKSLASH");
            Names(map, "0xDD", "RBRACKET");
            Names(map, "0xDE", "QUOTE", "APOSTROPHE");
            return map;
        }

        static readonly Dictionary<string,string> NamesByKey = KeyNames();
        static readonly Dictionary<string,string> Fields = FieldNames();
        static Dictionary<string,string> FieldNames()
        {
            var map = Defaults.Keys.ToDictionary(k => k, StringComparer.OrdinalIgnoreCase);
            map["quick_throw"] = "QuickThrow";
            map["switch_shoulder"] = "SwitchShoulder";
            map["vehicle_aim"] = "VehicleAim";
            map["aircraft_yaw_left"] = "AircraftYawLeft";
            map["YawLeft"] = "AircraftYawLeft";
            map["aircraft_yaw_right"] = "AircraftYawRight";
            map["YawRight"] = "AircraftYawRight";
            map["aircraft_gear"] = "AircraftGear";
            map["LandingGear"] = "AircraftGear";
            map["right_stick_mouse"] = "RightStickMouse";
            map["MouseSensitivity"] = "AimSensitivity";
            map["keyboard_driving"] = "KeyboardDriving";
            map["vehicle_auto_center"] = "VehicleAutoCenter";
            map["native_actions"] = "NativeActions";
            map["auto_pad_layout"] = "AutoPadLayout";
            map["wheel_weapon_switch"] = "WheelWeaponSwitch";
            return map;
        }

        internal static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
        static string Token(string input)
        {
            string key = input.Trim().ToUpperInvariant(), name;
            if (key == "" || key == "NONE" || key == "UNBOUND" || key == "OFF") return "";
            if (NamesByKey.TryGetValue(key, out name)) return name;
            if (key.Length == 1 && "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789".Contains(key)) return key;
            byte n;
            if (key.StartsWith("0X") && byte.TryParse(key.Substring(2), NumberStyles.HexNumber, Inv, out n) && n > 0 && n < 255)
                return "0x" + n.ToString("X2");
            if (key.StartsWith("F") && byte.TryParse(key.Substring(1), NumberStyles.None, Inv, out n) && n >= 1 && n <= 12)
                return "F" + n;
            if (key.StartsWith("NUMPAD")) key = "NUM" + key.Substring(6);
            if (key.StartsWith("NUM") && key.Length == 4 && "0123456789".Contains(key[3])) return "Num" + key[3];
            throw new InvalidDataException("bindings.ini — " + input);
        }

        static string Option(string id, string input)
        {
            string v = input.Trim().ToLowerInvariant();
            if (id == "Sensitivity" || id == "AimSensitivity")
            {
                decimal d;
                if (decimal.TryParse(v, NumberStyles.Float, Inv, out d) && d > 0) return d.ToString("0.############################", Inv);
            }
            else if (id == "SprintMode")
            {
                if (v == "holdls") return "hold";
                if (v == "tapa") return "tap";
                if (v == "tap" || v == "holda" || v == "click" || v == "hold") return v;
            }
            else if (id == "Prompts")
            {
                if (v == "auto" || v == "xbox") return v;
                if (v == "keyboard" || v == "keys" || v == "keycaps" || v == "kb") return "keys";
                if (v == "ps" || v == "playstation" || v == "dualsense") return "playstation";
            }
            else
            {
                bool center = id == "VehicleAutoCenter";
                if (center && (v == "delay" || v == "auto" || v == "pc")) return "auto";
                if (v == "on" || v == "1" || v == "yes" || v == "true" || (center && v == "stock")) return center ? "on" : "1";
                if (v == "off" || v == "0" || v == "no" || v == "false" || (center && v == "never")) return center ? "off" : "0";
            }
            throw new InvalidDataException("bindings.ini — " + id + " = " + input);
        }

        internal readonly Dictionary<string,string> Values = new Dictionary<string,string>(Defaults);
        readonly List<string> extras = new List<string>();
        readonly Dictionary<string,string> comments = new Dictionary<string,string>();
        string source, original;

        internal static List<string> Tokens(string list)
        {
            return list.Split(',').Select(Token).Where(x => x.Length != 0).Distinct().ToList();
        }

        internal VodkaKeys(string text)
        {
            if (text == null) return;
            var seen = new HashSet<string>();
            foreach (string id in Actions) Values[id] = "";
            string body = text.TrimStart('\uFEFF').Replace("\r\n", "\n");
            if (body.StartsWith(Header, StringComparison.Ordinal)) body = body.Substring(Header.Length);
            using (var reader = new StringReader(body))
            {
                string raw;
                while ((raw = reader.ReadLine()) != null)
                {
                    int hash = raw.IndexOf('#');
                    string line = (hash < 0 ? raw : raw.Substring(0, hash)).Trim();
                    int eq = line.IndexOf('=');
                    if (line.Length == 0 || line.StartsWith(";") || line.StartsWith("["))
                    {
                        extras.Add(raw);
                        continue;
                    }
                    if (eq < 0) throw new InvalidDataException("bindings.ini — " + line);
                    string id;
                    if (!Fields.TryGetValue(line.Substring(0, eq).Trim(), out id))
                    {
                        extras.Add(raw);
                        continue;
                    }
                    if (hash >= 0)
                    {
                        if (comments.ContainsKey(id)) extras.Add(comments[id]);
                        comments[id] = raw.Substring(hash);
                    }
                    seen.Add(id);
                    string value = line.Substring(eq + 1);
                    Values[id] = Options.Contains(id) ? Option(id, value) :
                        string.Join(", ", Tokens((Single.Contains(id) ? "" : Values[id] + ",") + value));
                }
            }
            bool any = seen.Overlaps(Actions);
            if (!any && Values["Enabled"] == "1")
            {
                foreach (string id in Actions) Values[id] = Defaults[id];
                return;
            }
            // The runtime treats a partial map differently from a fresh file.
            if (!seen.Contains("Sensitivity")) Values["Sensitivity"] = "0.045";
            var used = new HashSet<string>(Actions.SelectMany(id => Tokens(Values[id])).Select(Physical));
            foreach (string id in Backfill)
            {
                if (seen.Contains(id) || id == "Horn" && used.Contains("N")) continue;
                if (id.StartsWith("AircraftPitch") && (seen.Contains("AircraftPitchForward") || seen.Contains("AircraftPitchBack"))) continue;
                Values[id] = id == "Focus" ? "CapsLock" : Defaults[id];
            }
            if (any && !seen.Contains("AutoPadLayout"))
                Values["AutoPadLayout"] = seen.Contains("Focus") && Actions.All(id =>
                    Effective(id).Select(Physical).Distinct().SequenceEqual(Tokens(Defaults[id]))) ? "1" : "0";
        }

        /// Everything as Vodka has it, but for whether it is on at all.
        internal void Reset() { foreach (string id in Options.Concat(Actions)) if (id != "Enabled") Values[id] = Defaults[id]; }

        internal IEnumerable<string> Effective(string id)
        {
            return Tokens(Values[id]).Take(Single.Contains(id) ? 1 : int.MaxValue);
        }

        internal string Format()
        {
            var output = new StringBuilder(Header);
            foreach (string id in Options.Where(k => k != "SprintMode").Concat(Actions))
            {
                string value = Values[id];
                if (Options.Contains(id)) value = Option(id, value);
                else
                {
                    var keys = Tokens(value);
                    if (Single.Contains(id) && keys.Count > 1)
                        throw new InvalidDataException(id + " — " + L.T("Deja solo una tecla asignada a esta acción.", "Keep only one key for this action."));
                    value = keys.Count > 0 ? string.Join(", ", keys) : Backfill.Contains(id) || id == "Sprint" ? "none" : "";
                }
                if (id == "Sensitivity" && decimal.Parse(value, Inv) > 5 ||
                    id == "AimSensitivity" && (decimal.Parse(value, Inv) < .00005m || decimal.Parse(value, Inv) > .05m))
                    throw new InvalidDataException(id + " = " + value);
                if (value.Length > 0) output.Append(id + " = " + value);
                if (comments.ContainsKey(id)) output.Append((value.Length > 0 ? " " : "") + comments[id]);
                if (value.Length > 0 || comments.ContainsKey(id)) output.Append('\n');
                if (id == "Sprint")
                {
                    output.Append("SprintMode = " + Option("SprintMode", Values["SprintMode"]));
                    if (comments.ContainsKey("SprintMode")) output.Append(" " + comments["SprintMode"]);
                    output.Append('\n');
                }
            }
            foreach (string line in extras) output.Append(line).Append('\n');
            return output.ToString();
        }

        internal static string FileName { get { return Path.Combine(Settings.Home, "engines", "vodka", "bindings.ini"); } }

        // Check even dangling junctions and symlinks. Only an absent component is safe to create.
        static bool Existing(string path)
        {
            var parts = new Stack<string>();
            for (string p = Path.GetFullPath(path); p != null; p = Path.GetDirectoryName(p)) parts.Push(p);
            while (parts.Count > 0)
            {
                string p = parts.Pop();
                try
                {
                    var attr = File.GetAttributes(p);
                    if ((attr & FileAttributes.ReparsePoint) != 0) throw new IOException(L.T("Ruta enlazada: ", "Linked path: ") + p);
                    if (parts.Count == 0) return (attr & FileAttributes.Directory) == 0;
                }
                catch (FileNotFoundException) { return false; }
                catch (DirectoryNotFoundException) { return false; }
            }
            return false;
        }

        static bool InGame(Settings s)
        {
            if (string.IsNullOrWhiteSpace(s.GameDir)) return false;
            string game = Path.GetFullPath(s.GameDir).TrimEnd('\\', '/') + "\\";
            return Path.GetFullPath(FileName).StartsWith(game, StringComparison.OrdinalIgnoreCase);
        }

        internal static void EnvironmentFor(Settings s, IDictionary<string,string> env)
        {
            if (Engines.Active != Engines.Vodka) return;
            try { if (!InGame(s) && Existing(FileName)) env["LARP_MNK_BINDINGS"] = FileName; }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        internal static VodkaKeys Load(Settings s)
        {
            var paths = new List<string> { FileName };
            if (Engines.Active == Engines.Vodka)
            {
                paths.Add(Path.Combine(Game.LarpDir, "bindings.ini"));
                paths.Add(Path.Combine(Game.LarpDir, "bin", "bindings.ini"));
            }
            paths.Add(Path.Combine(s.DataDir, "larp", "bindings.ini"));
            string path = paths.FirstOrDefault(Existing);
            string text = path == null ? null : File.ReadAllText(path, new UTF8Encoding(false, true));
            return new VodkaKeys(text) { source = path, original = text };
        }

        internal void Save(Settings s)
        {
            if (InGame(s)) throw new IOException(L.T("No se puede guardar en la carpeta del juego.", "Cannot save in the game folder."));
            var current = Load(s);
            if (source != current.source || original != current.original)
                throw new IOException(L.T("Las asignaciones cambiaron en disco. Vuelve a abrir los ajustes.", "Bindings changed on disk. Reopen settings."));
            string content = Format();
            if (Game.AnyGameRunning()) throw new IOException(L.T("Cierra el juego para cambiar los controles.", "Close the game to change controls."));
            Directory.CreateDirectory(Path.GetDirectoryName(FileName));
            Existing(FileName);
            Profiles.Atomic(FileName, content);
            source = FileName;
            original = content;
        }

        static readonly Dictionary<int,string> Virtual = new Dictionary<int,string> {
            {1,"Mouse1"}, {2,"Mouse2"}, {4,"Mouse3"}, {5,"Mouse4"}, {6,"Mouse5"}, {8,"Backspace"},
            {9,"Tab"}, {13,"Enter"}, {16,"Shift"}, {17,"Ctrl"}, {18,"Alt"}, {20,"CapsLock"}, {27,"Esc"},
            {32,"Space"}, {33,"PageUp"}, {34,"PageDown"}, {35,"End"}, {36,"Home"}, {37,"Left"},
            {38,"Up"}, {39,"Right"}, {40,"Down"}, {45,"Insert"}, {46,"Delete"}, {160,"LShift"},
            {161,"RShift"}, {162,"LCtrl"}, {163,"RCtrl"}, {164,"LAlt"}, {165,"RAlt"}
        };

        static string Physical(string token)
        {
            if (!token.StartsWith("0x")) return token;
            int vk = Convert.ToInt32(token.Substring(2), 16);
            if (vk >= 65 && vk <= 90 || vk >= 48 && vk <= 57) return ((char)vk).ToString();
            if (vk >= 96 && vk <= 105) return "Num" + (vk - 96);
            if (vk >= 112 && vk <= 123) return "F" + (vk - 111);
            string name;
            return Virtual.TryGetValue(vk, out name) ? name : token;
        }

        internal static string Capture(Key key)
        {
            int vk = KeyInterop.VirtualKeyFromKey(key);
            if (vk >= 160 && vk <= 165) return Virtual[16 + (vk - 160) / 2];
            string hex = "0x" + vk.ToString("X2");
            if (vk >= 33 && vk <= 36 || vk == 45 || vk == 46 || vk >= 186 && vk <= 192 || vk >= 219 && vk <= 222) return hex;
            string name = Physical(hex);
            return name == hex ? null : name;
        }

        internal static bool Overlap(string a, string b)
        {
            a = Physical(a);
            b = Physical(b);
            return a == b || new[] { "Shift", "Ctrl", "Alt" }.Any(m =>
                a == m && (b == "L" + m || b == "R" + m) || b == m && (a == "L" + m || a == "R" + m));
        }

        internal sealed class Binding
        {
            internal readonly string Id, Group, Label, Pad, Description;
            internal readonly int Context;
            internal Binding(string id, string group, string label, string pad, string description, int context)
            {
                Id = id; Group = group; Label = label; Pad = pad; Description = description; Context = context;
            }
        }

        internal static IEnumerable<Binding> Groups()
        {
            const int foot = 1, aim = 2, swim = 4, vehicle = 8, boat = 16, aircraft = 32, menu = 64, stick = 128;
            const int onFoot = foot | aim, driving = vehicle | boat, gameplay = onFoot | driving;
            const int movement = gameplay | swim | aircraft, navigation = gameplay | menu;
            yield return new Binding("Headlights", L.T("Teclas adicionales de PC", "Extra PC keys"), L.T("Faros", "Headlights"), L.T("Tecla de PC", "PC key"),
                L.T("Enciende o apaga los faros del vehículo sin agacharte (H por defecto).", "Toggles vehicle headlights without ducking (H by default)."), driving);
            yield return new Binding("QuickThrow", L.T("Teclas adicionales de PC", "Extra PC keys"), L.T("Lanzamiento rápido / Detonar", "Quick throw / Detonate"), L.T("Tecla de PC", "PC key"),
                L.T("Lanza el objeto arrojadizo equipado al apuntar y detona explosivos (G por defecto).", "Throws equipped throwable while aiming and detonates explosives (G by default)."), onFoot);
            yield return new Binding("SwitchShoulder", L.T("Teclas adicionales de PC", "Extra PC keys"), L.T("Cambiar de hombro", "Switch shoulder"), L.T("Tecla de PC", "PC key"),
                L.T("Cambia el hombro desde el que apuntas sin saltar (X por defecto).", "Swaps left/right aiming shoulder without jumping (X by default)."), aim);
            yield return new Binding("Dive", L.T("Teclas adicionales de PC", "Extra PC keys"), L.T("Sumergirse", "Dive underwater"), L.T("Tecla de PC", "PC key"),
                L.T("Permite sumergirte al nadar (Ctrl por defecto).", "Dives underwater while swimming (Ctrl by default)."), swim);
            yield return new Binding("VehicleAim", L.T("Teclas adicionales de PC", "Extra PC keys"), L.T("Apuntar desde un vehículo", "Aim from vehicle"), L.T("Tecla de PC", "PC key"),
                L.T("Permite apuntar desde autos y barcos sin frenar ni abrir la rueda de armas (RMB por defecto).", "Aims from cars and boats without braking or opening the Weapon Wheel (RMB by default)."), driving);
            yield return new Binding("Focus", L.T("Teclas adicionales de PC", "Extra PC keys"), L.T("Concentración / Habilidad especial", "Focus / Special ability"), "LS+RS",
                L.T("Activa la concentración o la habilidad especial con un botón (CapsLock o Mouse4 por defecto).", "Single-button Focus / Special trigger (CapsLock or Mouse4 by default)."), gameplay);
            yield return new Binding("Horn", L.T("Vehículos y aeronaves", "Vehicles and aircraft"), L.T("Bocina", "Horn"), "LS",
                "", driving);
            yield return new Binding("Handbrake", L.T("Vehículos y aeronaves", "Vehicles and aircraft"), L.T("Freno de mano", "Handbrake"), L.T("Auto A", "Car A"),
                L.T("Freno de mano al conducir. A pie y en barcos, Space sigue sirviendo para saltar.", "Car handbrake while driving; Space stays Jump on foot and boats."), vehicle);
            yield return new Binding("AircraftYawLeft", L.T("Vehículos y aeronaves", "Vehicles and aircraft"), L.T("Guiñada a la izquierda", "Aircraft yaw left"), L.T("Aeronave X", "Air X"),
                L.T("Gira el timón a la izquierda en aviones, helicópteros o dirigibles (Q por defecto).", "Rudder yaw left while flying planes, helicopters, or blimps (Q by default)."), aircraft);
            yield return new Binding("AircraftYawRight", L.T("Vehículos y aeronaves", "Vehicles and aircraft"), L.T("Guiñada a la derecha", "Aircraft yaw right"), L.T("Aeronave B", "Air B"),
                L.T("Gira el timón a la derecha en aviones, helicópteros o dirigibles (E por defecto).", "Rudder yaw right while flying planes, helicopters, or blimps (E by default)."), aircraft);
            yield return new Binding("AircraftPitchForward", L.T("Vehículos y aeronaves", "Vehicles and aircraft"), L.T("Bajar el morro", "Aircraft pitch forward"), L.T("Stick izquierdo arriba", "LS Up"),
                L.T("Baja el morro. Asigna ambas direcciones de cabeceo para controlar el empuje con las teclas de avance y retroceso.", "Lower the nose. Bind both pitch directions to use forward/back for throttle."), aircraft);
            yield return new Binding("AircraftPitchBack", L.T("Vehículos y aeronaves", "Vehicles and aircraft"), L.T("Subir el morro", "Aircraft pitch back"), L.T("Stick izquierdo abajo", "LS Down"),
                L.T("Sube el morro. Borra una de las dos asignaciones para volver a controlar el cabeceo con avance y retroceso.", "Raise the nose. Clear either pitch direction to restore forward/back for pitch."), aircraft);
            yield return new Binding("AircraftGear", L.T("Vehículos y aeronaves", "Vehicles and aircraft"), L.T("Tren de aterrizaje", "Landing gear"), "LS",
                L.T("Extiende o retrae el tren de aterrizaje al pilotar. Esta tecla tiene prioridad sobre el lanzamiento rápido.", "Toggle landing gear while piloting. This key takes priority over Quick Throw."), aircraft);
            yield return new Binding("MoveUp", L.T("Movimiento y carrera", "Movement and sprint"), L.T("Avanzar / Acelerar", "Move forward / Accelerate"), L.T("Stick izquierdo arriba", "LS Up"),
                "", movement);
            yield return new Binding("MoveDown", L.T("Movimiento y carrera", "Movement and sprint"), L.T("Retroceder / Frenar", "Move backward / Brake"), L.T("Stick izquierdo abajo", "LS Down"),
                "", movement);
            yield return new Binding("MoveLeft", L.T("Movimiento y carrera", "Movement and sprint"), L.T("Moverse / Girar a la izquierda", "Move left / Steer left"), L.T("Stick izquierdo a la izquierda", "LS Left"),
                "", movement);
            yield return new Binding("MoveRight", L.T("Movimiento y carrera", "Movement and sprint"), L.T("Moverse / Girar a la derecha", "Move right / Steer right"), L.T("Stick izquierdo a la derecha", "LS Right"),
                "", movement);
            yield return new Binding("Sprint", L.T("Movimiento y carrera", "Movement and sprint"), L.T("Tecla de carrera automática (opcional)", "Auto-sprint (optional)"), L.T("Carrera", "Sprint"),
                "", onFoot);
            yield return new Binding("RT", L.T("Combate y acciones", "Combat and actions"), L.T("Disparar / Atacar", "Fire / Attack"), "RT",
                L.T("Disparar o acelerar. Mantén O (+ 9/0) para apretar parcialmente el gatillo.", "Fire or accelerate. Hold O (+ 9/0) for partial trigger pressure."), movement);
            yield return new Binding("LT", L.T("Combate y acciones", "Combat and actions"), L.T("Apuntar / Frenar", "Aim / Brake"), "LT",
                L.T("Apuntar o frenar. Mantén U (+ 7/8) para apretar parcialmente el gatillo.", "Aim or brake. Hold U (+ 7/8) for partial trigger pressure."), onFoot);
            yield return new Binding("A", L.T("Combate y acciones", "Combat and actions"), L.T("Correr / Esprintar / Confirmar", "Run / Sprint / Confirm"), "A",
                L.T("Shift para esprintar. Enter para confirmar en los menús.", "Shift sprints. Enter confirms menus."), onFoot | menu);
            yield return new Binding("B", L.T("Combate y acciones", "Combat and actions"), L.T("Recargar / Cancelar / Cuerpo a cuerpo", "Reload / Cancel / Melee"), "B",
                "", navigation);
            yield return new Binding("X", L.T("Combate y acciones", "Combat and actions"), L.T("Saltar / Trepar / Saltar en barco", "Jump / Climb / Boat jump"), "X",
                "", foot | boat);
            yield return new Binding("Y", L.T("Combate y acciones", "Combat and actions"), L.T("Entrar / Salir del vehículo", "Enter / Exit vehicle"), "Y",
                "", movement);
            yield return new Binding("LB", L.T("Combate y acciones", "Combat and actions"), L.T("Rueda de armas", "Weapon wheel"), "LB",
                L.T("Mantén pulsada Tab para abrir la rueda de armas. Selecciona con el ratón y cambia de objeto con la rueda.", "Hold Tab for Weapon Wheel (mouse selects; scroll cycles items)."), gameplay);
            yield return new Binding("RB", L.T("Combate y acciones", "Combat and actions"), L.T("Cubrirse / Disparar desde el auto", "Take cover / Fire from vehicle"), "RB",
                "", gameplay);
            yield return new Binding("LS", L.T("Combate y acciones", "Combat and actions"), L.T("Agacharse / Tren de aterrizaje", "Crouch / Gear"), "LS",
                L.T("Al conducir, Ctrl y Mayús solo sirven para inclinarse.", "Ctrl and Shift only lean while driving."), onFoot);
            yield return new Binding("RS", L.T("Combate y acciones", "Combat and actions"), L.T("Mirar atrás", "Look behind"), "RS",
                L.T("Mira atrás a pie y en vehículos (C o clic central).", "Look behind on foot and in vehicles (C or Middle Click)."), gameplay);
            yield return new Binding("Menu", L.T("Teléfono y menús", "Phone and menus"), L.T("Menú de pausa", "Pause menu"), L.T("Menú", "Menu"),
                "", movement | menu);
            yield return new Binding("View", L.T("Teléfono y menús", "Phone and menus"), L.T("Mapa / Vista", "Map / View"), L.T("Vista", "View"),
                L.T("Abre el mapa. Mantén Cruceta abajo + Space para cambiar de cámara.", "Opens the map. Hold D-Pad Down + Space to cycle cameras."), movement);
            yield return new Binding("DpadUp", L.T("Teléfono y menús", "Phone and menus"), L.T("Cruceta arriba / Teléfono", "D-Pad Up / Phone"), L.T("Cruceta arriba", "D-Up"),
                L.T("Abre el teléfono o sube en los menús.", "Opens phone / navigates up."), navigation);
            yield return new Binding("DpadDown", L.T("Teléfono y menús", "Phone and menus"), L.T("Cruceta abajo", "D-Pad Down"), L.T("Cruceta abajo", "D-Down"),
                L.T("Mantén pulsado para abrir la navegación rápida. Sin soltar, pulsa Space para cambiar de cámara.", "Hold for Quick Navigation. Press Space while holding to cycle cameras."), navigation);
            yield return new Binding("DpadLeft", L.T("Teléfono y menús", "Phone and menus"), L.T("Cruceta izquierda", "D-Pad Left"), L.T("Cruceta izquierda", "D-Left"),
                L.T("Acción contextual izquierda / Radio.", "Left contextual action / radio."), navigation);
            yield return new Binding("DpadRight", L.T("Teléfono y menús", "Phone and menus"), L.T("Interactuar / Cruceta derecha", "Interact / D-Pad Right"), L.T("Cruceta derecha", "D-Right"),
                L.T("Interacción contextual, menú de compañero y control alternativo de los faros (E o Right).", "Context interact, partner menu, and headlights fallback (E or Right)."), navigation);
            yield return new Binding("RightStickMouse", L.T("Controles del stick derecho en minijuegos", "Minigame right stick controls"), L.T("Mantener para usar el ratón como stick derecho", "Hold for Mouse Right-Stick"), L.T("Stick derecho 360°", "360° RS"),
                L.T("Mantén pulsado para controlar el stick derecho con el ratón en los minijuegos.", "Hold to steer the right stick with mouse during minigames."), stick);
            yield return new Binding("LookUp", L.T("Controles del stick derecho en minijuegos", "Minigame right stick controls"), L.T("Stick derecho arriba", "Right stick up"), L.T("Stick derecho arriba", "RS Up"),
                L.T("Alternativa con teclado para mover el stick derecho hacia arriba (I por defecto).", "Keyboard Right Stick up fallback (I by default)."), stick);
            yield return new Binding("LookDown", L.T("Controles del stick derecho en minijuegos", "Minigame right stick controls"), L.T("Stick derecho abajo", "Right stick down"), L.T("Stick derecho abajo", "RS Down"),
                L.T("Alternativa con teclado para mover el stick derecho hacia abajo (K por defecto).", "Keyboard Right Stick down fallback (K by default)."), stick);
            yield return new Binding("LookLeft", L.T("Controles del stick derecho en minijuegos", "Minigame right stick controls"), L.T("Stick derecho a la izquierda", "Right stick left"), L.T("Stick derecho a la izquierda", "RS Left"),
                L.T("Alternativa con teclado para mover el stick derecho a la izquierda (J por defecto).", "Keyboard Right Stick left fallback (J by default)."), stick);
            yield return new Binding("LookRight", L.T("Controles del stick derecho en minijuegos", "Minigame right stick controls"), L.T("Stick derecho a la derecha", "Right stick right"), L.T("Stick derecho a la derecha", "RS Right"),
                L.T("Alternativa con teclado para mover el stick derecho a la derecha (L por defecto).", "Keyboard Right Stick right fallback (L by default)."), stick);
        }
    }

    public sealed partial class Ui
    {
        bool vodkaKeysOpen;

        void VodkaKeysPage()
        {
            try { new VodkaKeyEditor(this, VodkaKeys.Load(s)).Draw(); }
            catch (Exception ex) { Note("bindings.ini — " + ex.Message, null); }
        }

        sealed class VodkaKeyEditor
        {
            readonly Ui ui;
            readonly VodkaKeys file;
            readonly Dictionary<string,string> values;
            readonly StackPanel rows = new StackPanel();
            readonly VodkaKeys.Binding[] actions = VodkaKeys.Groups().ToArray();
            bool loose;

            internal VodkaKeyEditor(Ui owner, VodkaKeys bindings)
            {
                ui = owner;
                file = bindings;
                values = file.Values;
            }

            internal void Draw()
            {
                ui.SubHeader(L.T("Ratón", "Mouse").ToUpperInvariant());
                if (values["Enabled"] == "0") ui.Note(L.T("Ratón y teclado desactivados en bindings.ini (Enabled = 0).", "Mouse and keyboard disabled in bindings.ini (Enabled = 0)."), null);
                Flag("NativeAim", L.T("Apuntado nativo 1:1 con ratón", "Raw mouse aim"),
                    L.T("Apunta directamente con el ratón sin la aceleración del mando.", "Aims with direct mouse input, without controller-style acceleration."));
                Number("AimSensitivity", L.T("Sensibilidad de apuntado 1:1", "Aim sensitivity"),
                    L.T("Velocidad del ratón con el apuntado nativo 1:1 activado.", "Mouse aim speed when Native 1:1 Aim is on."));
                Number("Sensitivity", L.T("Sensibilidad de la rueda de armas", "Weapon wheel sensitivity"),
                    L.T("Velocidad del ratón en menús, rueda de armas o con el apuntado nativo desactivado.", "Camera speed in menus and the weapon wheel, and when raw mouse aim is off."));
                Flag("InvertY", L.T("Invertir eje Y", "Invert Y axis"),
                    "");
                Flag("MenuMouse", L.T("Cursor del ratón en menús y mapa", "Mouse cursor in menus"),
                    L.T("Haz clic en los menús y arrastra el mapa con el ratón.", "Click menus and drag the map with the mouse."));
                Flag("WheelWeaponSwitch", L.T("Cambiar de arma con la rueda", "Scroll wheel switches weapons"),
                    L.T("La rueda del ratón cambia de arma a pie y en la rueda de armas.", "Scroll wheel cycles weapons on foot and in the Weapon Wheel."));
                ui.SubHeader(L.T("Teclado", "Keyboard").ToUpperInvariant());
                Flag("NativeActions", L.T("Teclas adicionales de PC", "Extra PC keys"),
                    L.T("Asigna teclas propias a acciones que comparten un botón del mando, como encender los faros o bucear.", "Adds dedicated keys for actions a controller shares on one button, such as headlights and diving."));
                Flag("AutoPadLayout", L.T("Distribución automática del mando", "Match controller layout"),
                    L.T("Adapta las teclas a la configuración del mando en el juego.", "Keeps keyboard keys in step with the controller layout chosen in game."));
                Flag("KeyboardDriving", L.T("Conducción y vuelo con teclado según el asiento", "Keyboard vehicle controls"),
                    L.T("Activa los controles de conducción y vuelo de PC. Pulsa F5 en el juego para alternar.", "PC-style controls for driving and flying. F5 toggles them in game."));
                Pick("VehicleAutoCenter", L.T("Centrado automático de cámara en vehículos", "Vehicle camera auto-center"),
                    L.T("Vuelve a centrar la cámara del coche tras mover el ratón. F8 para alternar.", "Recenters the vehicle camera after you stop moving the mouse. Console uses the original timing. F8 toggles it in game."),
                    new[] { new[] { "auto", "Auto (1,5 s)", "Auto (1.5s)" }, new[] { "off", "Desactivado", "Off" }, new[] { "on", "Original", "Stock" } });
                Pick("SprintMode", L.T("Modo de carrera", "Sprint input"),
                    L.T("Cómo se envía la tecla de esprint al juego. Usa la distribución del mando del juego.", "How the Sprint key is sent to the game. Match your in-game controller layout."),
                    new[] { new[] { "tap", "Pulsar A", "Tap A" }, new[] { "holda", "Mantener A", "Hold A" }, new[] { "click", "Pulsar LS", "Click LS" }, new[] { "hold", "Mantener LS", "Hold LS" } });
                ui.SubHeader(L.T("Asignación de teclas", "Key bindings").ToUpperInvariant());
                if (ui.indexing)
                {
                    // (The search shows each key by itself.)
                    DrawRows();
                    foreach (UIElement row in rows.Children.Cast<UIElement>().ToList()) { rows.Children.Remove(row); ui.settingsBody.Children.Add(row); }
                    loose = true;
                    return;
                }
                var fold = ui.SmallButton("", null);
                Action show = () => {
                    fold.Content = ui.vodkaKeysOpen ? L.T("Ocultar  ▴", "Hide  ▴") : L.T("Mostrar  ▾", "Show  ▾");
                    rows.Visibility = ui.vodkaKeysOpen ? Visibility.Visible : Visibility.Collapsed;
                    if (ui.vodkaKeysOpen && rows.Children.Count == 0) DrawRows();
                };
                fold.Margin = new Thickness(0);
                fold.Click += delegate { ui.vodkaKeysOpen = !ui.vodkaKeysOpen; show(); };
                ui.VodkaCard(L.T("Cambiar las teclas", "Change the keys"), L.T("Las 39 acciones del juego: pulsa una tecla para cambiarla.", "The 39 actions of the game: press a key to change it."), fold, null);
                show();
                ui.settingsBody.Children.Add(rows);
            }

            bool Change(string id, string value)
            {
                if (id != null && values[id] == value) return true;
                var before = new Dictionary<string,string>(values);
                try
                {
                    if (!ui.VersionIdle()) throw new IOException(L.T("Espera a que termine la operación y cierra el juego.", "Wait for the operation to finish and close the game."));
                    if (id == null) foreach (string action in VodkaKeys.Actions) values[action] = VodkaKeys.Defaults[action];
                    else values[id] = value;
                    file.Save(ui.s);
                    return true;
                }
                catch (Exception ex)
                {
                    foreach (var item in before) values[item.Key] = item.Value;
                    ui.Message("bindings.ini", ex.Message);
                    return false;
                }
            }

            Button Reset(string id, Action restore)
            {
                var button = ui.SmallButton("↺", restore);
                button.ToolTip = L.T("Restablecer", "Reset") + " · " + (VodkaKeys.Defaults[id] == "" ? "—" : VodkaKeys.Defaults[id]);
                button.Padding = new Thickness(9, 4, 9, 4);
                return button;
            }

            // The same rows as the other pages of Vodka's settings.
            void Flag(string id, string title, string description)
            {
                CheckBox toggle = null;
                toggle = ui.Toggle(values[id] == "1", on => {
                    if (!Change(id, on ? "1" : "0")) toggle.IsChecked = !on;
                });
                ui.VodkaCard(title, description, toggle, Reset(id, () => toggle.IsChecked = VodkaKeys.Defaults[id] == "1"));
            }

            void Pick(string id, string title, string description, string[][] options)
            {
                var pick = ui.SmallButton("", null);
                pick.Margin = new Thickness(0); pick.MinWidth = 142;
                Action show = () => { string[] o = options.FirstOrDefault(x => x[0] == values[id]); pick.Content = (o == null ? values[id] : L.T(o[1], o[2])) + "   ▾"; };
                show();
                pick.Click += delegate
                {
                    var menu = new ContextMenu { PlacementTarget = pick, Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom, MinWidth = pick.ActualWidth };
                    foreach (string[] o in options)
                    {
                        string choice = o[0];
                        var item = new MenuItem { Header = L.T(o[1], o[2]), IsChecked = choice == values[id] };
                        item.Click += delegate { Change(id, choice); show(); };
                        menu.Items.Add(item);
                    }
                    menu.IsOpen = true;
                };
                ui.VodkaCard(title, description, pick, Reset(id, () => { Change(id, VodkaKeys.Defaults[id]); show(); })).Tag = string.Join(" ", options.Select(o => L.T(o[1], o[2])));
            }

            void Number(string id, string title, string description)
            {
                bool aim = id == "AimSensitivity";
                decimal min = aim ? .00005m : .005m, max = aim ? .05m : 5m;
                var box = new TextBox { Text = values[id], Style = (Style)ui.w.FindResource("Field"), Width = 92,
                    ToolTip = min.ToString(VodkaKeys.Inv) + " – " + max.ToString(VodkaKeys.Inv) };
                var slider = new Slider { Minimum = aim ? .0001 : .01, Maximum = aim ? .01 : .5,
                    TickFrequency = aim ? .0001 : .005, IsSnapToTickEnabled = true, VerticalAlignment = VerticalAlignment.Center, Width = 120, Style = (Style)ui.w.FindResource("VodkaSlider"),
                    SmallChange = aim ? .0001 : .005, Margin = new Thickness(0, 0, 14, 0) };
                bool syncing = false;
                Action sync = () => {
                    syncing = true;
                    box.Text = values[id];
                    slider.Value = double.Parse(box.Text, VodkaKeys.Inv);
                    syncing = false;
                };
                sync();
                Action commit = () => {
                    decimal d;
                    if (decimal.TryParse(box.Text.Replace(',', '.'), NumberStyles.Float, VodkaKeys.Inv, out d))
                        Change(id, Math.Max(min, Math.Min(max, d)).ToString("0.############################", VodkaKeys.Inv));
                    sync();
                };
                box.LostKeyboardFocus += delegate { if (box.Text != values[id]) commit(); };
                box.PreviewKeyDown += (o, e) => {
                    if (e.Key == Key.Enter) { e.Handled = true; commit(); }
                    if (e.Key == Key.Escape) { e.Handled = true; sync(); }
                    if (e.Key == Key.Up || e.Key == Key.Down)
                    {
                        e.Handled = true;
                        box.Text = (decimal.Parse(values[id], VodkaKeys.Inv) + (e.Key == Key.Up ? min : -min)).ToString(VodkaKeys.Inv);
                        commit();
                    }
                };
                slider.ValueChanged += delegate {
                    if (syncing) return;
                    box.Text = slider.Value.ToString("0.#####", VodkaKeys.Inv);
                    if (!slider.IsMouseCaptureWithin) commit();
                };
                slider.LostMouseCapture += delegate { if (box.Text != values[id]) commit(); };
                var both = new StackPanel { Orientation = Orientation.Horizontal };
                both.Children.Add(slider);
                both.Children.Add(box);
                ui.VodkaCard(title, description, both, Reset(id, () => { Change(id, VodkaKeys.Defaults[id]); sync(); }));
            }

            void DrawRows()
            {
                if (loose) { ui.BuildSettingsLater(); return; }
                rows.Children.Clear();
                var resetAll = ui.SmallButton(L.T("Restablecer todas las teclas", "Reset all bindings"), () =>
                    ui.Ask(L.T("Asignación de teclas", "Key bindings"), L.T("¿Restablecer todas las teclas?", "Reset all bindings?"),
                        L.T("Restablecer", "Reset"), L.T("Cancelar", "Cancel"), () => { if (Change(null, null)) DrawRows(); }, null));
                resetAll.HorizontalAlignment = HorizontalAlignment.Left;
                rows.Children.Add(resetAll);
                var effective = actions.ToDictionary(a => a.Id, a => file.Effective(a.Id).ToArray());
                foreach (var group in actions.GroupBy(a => a.Group))
                {
                    rows.Children.Add(new TextBlock { Text = group.Key.ToUpperInvariant(), Style = (Style)ui.w.FindResource("Label"), Margin = new Thickness(0, 12, 0, 6) });
                    foreach (var action in group)
                    {
                        string id = action.Id;
                        var card = new StackPanel();
                        rows.Children.Add(new Border { Child = card, CornerRadius = new CornerRadius(10), Padding = new Thickness(14, 10, 14, 4),
                            Margin = new Thickness(0, 2, 0, 4), BorderThickness = new Thickness(1), BorderBrush = (Brush)ui.w.FindResource("Line"),
                            Background = (Brush)ui.w.FindResource("Card") });
                        var head = new DockPanel();
                        var reset = Reset(id, () => { if (Change(id, VodkaKeys.Defaults[id])) DrawRows(); });
                        DockPanel.SetDock(reset, Dock.Right);
                        head.Children.Add(reset);
                        var pad = new TextBlock { Text = action.Pad, Foreground = (Brush)ui.w.FindResource("Muted"), Margin = new Thickness(8, 0, 12, 0), FontSize = 12 };
                        DockPanel.SetDock(pad, Dock.Right);
                        head.Children.Add(pad);
                        head.Children.Add(new TextBlock { Text = action.Label, TextWrapping = TextWrapping.Wrap, FontSize = 14, FontWeight = FontWeights.SemiBold });
                        card.Children.Add(head);
                        if (action.Description != "") ui.Note(action.Description, card);
                        foreach (string key in effective[id])
                        {
                            var others = actions.Where(a => a.Id != id && (a.Context & action.Context) != 0 &&
                                effective[a.Id].Any(k => VodkaKeys.Overlap(key, k))).Select(a => a.Label).ToArray();
                            if (others.Length != 0) ui.Note(key + " · " + L.T("También se usa para ", "Also bound to ") + string.Join(", ", others), card).Foreground = Brushes.Orange;
                        }
                        var keys = VodkaKeys.Tokens(values[id]);
                        var buttons = new WrapPanel();
                        card.Children.Add(buttons);
                        for (int i = 0; i < keys.Count; i++)
                        {
                            int index = i;
                            var pair = new StackPanel { Orientation = Orientation.Horizontal };
                            var keyButton = ui.SmallButton(KeyLabel(keys[i]), null);
                            keyButton.Click += delegate { Listen(keyButton, token => Assign(id, index, token)); };
                            keyButton.Margin = new Thickness(0, 0, 2, 8);
                            pair.Children.Add(keyButton);
                            var remove = ui.SmallButton("×", () => Assign(id, index, null));
                            remove.ToolTip = L.T("Quitar ", "Remove ") + keys[i];
                            remove.Padding = new Thickness(8, 5, 8, 5);
                            pair.Children.Add(remove);
                            buttons.Children.Add(pair);
                        }
                        if (keys.Count == 0 || !VodkaKeys.Single.Contains(id))
                        {
                            var add = ui.SmallButton(keys.Count == 0 ? L.T("+ Asignar", "+ Bind") : L.T("+ Añadir", "+ Add"), null);
                            add.Click += delegate { Listen(add, token => Assign(id, -1, token)); };
                            buttons.Children.Add(add);
                        }
                        else if (keys.Count > 1) ui.Note(L.T("Deja solo una tecla asignada a esta acción.", "Keep only one key for this action."), card).Foreground = Brushes.Orange;
                    }
                }
            }

            static string KeyLabel(string key)
            {
                switch (key)
                {
                    case "Mouse1": return "LMB";
                    case "Mouse2": return "RMB";
                    case "Mouse3": return "MMB";
                    case "Mouse4": return "MB4";
                    case "Mouse5": return "MB5";
                    case "WheelUp": return L.T("Rueda ↑", "Wheel ↑");
                    case "WheelDown": return L.T("Rueda ↓", "Wheel ↓");
                    case "CapsLock": return "Caps";
                    case "Backspace": return "Bksp";
                    case "Left": return "←";
                    case "Right": return "→";
                    case "Up": return "↑";
                    case "Down": return "↓";
                    default: return key;
                }
            }

            void Assign(string id, int index, string token)
            {
                var keys = VodkaKeys.Tokens(values[id]);
                if (index < 0)
                {
                    if (!keys.Contains(token)) keys.Add(token);
                }
                else if (token == null || keys.Contains(token) && keys[index] != token) keys.RemoveAt(index);
                else keys[index] = token;
                if (Change(id, string.Join(", ", keys))) DrawRows();
            }

            void Listen(Button button, Action<string> picked)
            {
                var window = ui.w;
                var prompt = new WrapPanel();
                var escape = ui.SmallButton("Esc", null);
                var cancel = ui.SmallButton(L.T("Cancelar", "Cancel"), null);
                prompt.Children.Add(new TextBlock { Text = L.T("Pulsa una tecla o un botón del ratón…", "Press key / mouse…"), TextWrapping = TextWrapping.Wrap });
                prompt.Children.Add(escape);
                prompt.Children.Add(cancel);
                var parent = (Panel)button.Parent;
                int index = parent.Children.IndexOf(button);
                parent.Children.RemoveAt(index);
                parent.Children.Insert(index, prompt);
                KeyEventHandler keyboard = null;
                MouseButtonEventHandler mouse = null;
                MouseWheelEventHandler wheel = null;
                EventHandler blur = null;
                RoutedEventHandler unload = null;
                Action<string> finish = token => {
                    window.PreviewKeyDown -= keyboard;
                    window.PreviewMouseDown -= mouse;
                    window.PreviewMouseWheel -= wheel;
                    window.Deactivated -= blur;
                    prompt.Unloaded -= unload;
                    parent.Children.Remove(prompt);
                    parent.Children.Insert(index, button);
                    if (token != null) picked(token);
                };
                keyboard = (o, e) => {
                    e.Handled = true;
                    if (e.IsRepeat) return;
                    Key key = e.Key == Key.System ? e.SystemKey : e.Key;
                    string token = VodkaKeys.Capture(key);
                    if (key == Key.Escape) finish(null);
                    else if (token != null) finish(token);
                };
                mouse = (o, e) => {
                    if (escape.IsMouseOver || cancel.IsMouseOver) return;
                    e.Handled = true;
                    finish(new[] { "Mouse1", "Mouse3", "Mouse2", "Mouse4", "Mouse5" }[(int)e.ChangedButton]);
                };
                wheel = (o, e) => { e.Handled = true; finish(e.Delta > 0 ? "WheelUp" : "WheelDown"); };
                blur = delegate { finish(null); };
                unload = delegate { finish(null); };
                escape.Click += delegate { finish("Esc"); };
                cancel.Click += delegate { finish(null); };
                window.PreviewKeyDown += keyboard;
                window.PreviewMouseDown += mouse;
                window.PreviewMouseWheel += wheel;
                window.Deactivated += blur;
                prompt.Unloaded += unload;
                cancel.Focus();
            }
        }
    }
}
