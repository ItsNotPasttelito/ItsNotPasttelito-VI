using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;

namespace Pasttelito
{
    internal sealed class VodkaOption
    {
        internal readonly string Page, Group, GroupEs, Key, Target, Kind, SourceDefault, Min, Max, Step, Unit, Detail;
        // The existing prepare-shaders command explicitly requests balanced, even though Vodka defaults to full.
        internal string Default { get { return Key == "prepareMode" ? "balanced" : SourceDefault; } }
        internal readonly int Offset;
        internal readonly bool Advanced;
        internal readonly string[] Values, English, Spanish;
        readonly string name, nombre, description, descripcion;
        internal string Label { get { return L.T(nombre, name); } }
        internal string Help { get { return L.T(descripcion, description); } }

        internal VodkaOption(string page, string group, string groupEs, string key, string target, string kind,
            string baseline, string values, string en, string es, string min, string max, string step,
            string name, string nombre, string description, string descripcion, string unit, string detail, string offset, bool advanced)
        {
            Page = page; Group = group; GroupEs = groupEs; Key = key; Target = target; Kind = kind;
            SourceDefault = baseline; Values = values == "" ? new string[0] : values.Split('|');
            English = en.Split('|'); Spanish = es.Split('|'); Min = min; Max = max; Step = step;
            this.name = name; this.nombre = nombre; this.description = description; this.descripcion = descripcion; Unit = unit;
            Advanced = advanced; Detail = detail; Offset = int.Parse(offset);
        }

        internal string Caption(int i) { return L.T(Spanish[i], English[i]); }

        internal bool Valid(string value)
        {
            if (value == Default) return true;
            if (Kind == "integer")
            {
                ulong n;
                return ulong.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out n) &&
                    n >= ulong.Parse(Min) && n <= ulong.Parse(Max);
            }
            if (Kind == "decimal")
            {
                float n;
                return float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out n) && !float.IsNaN(n) && !float.IsInfinity(n);
            }
            if (Kind == "dll" || Kind == "folder")
                return Path.IsPathRooted(value) && (Kind == "folder" ? Directory.Exists(value) :
                    value.EndsWith(".dll", StringComparison.OrdinalIgnoreCase) && File.Exists(value));
            return Values.Contains(value);
        }
    }

    internal static class VodkaSettings
    {
        internal static readonly Dictionary<string,VodkaOption> Options = VodkaOptions.All.ToDictionary(o => o.Key);

        internal static string Read(Settings s, VodkaOption o, Dictionary<string,string> now)
        {
            string v;
            if (o.Target == "F10") return now.TryGetValue(o.Key, out v) ? v : o.Default;
            switch (o.Key)
            {
                case "console": return ProConsole.On(s, now) ? "ps5-pro" : s.Console;
                case "display_mode": return s.Fullscreen ? "borderless" : "windowed";
                case "frame_rate": return s.FrameRateNow.ToString();
                case "streamBudget": return s.StreamBudget == 0 ? "" : s.StreamBudget.ToString();
                case "skipIntro": return s.Intro ? "false" : "true";
                case "ultimateEdition": return Engines.UltimateOwned(s) ? "true" : "false";
                case "viceCityPack": return Engines.VintageOwned(s) ? "true" : "false";
                case "dlssInt8": return s.Get("VodkaInt8", "off");
                case "cardBudget": return s.Get("Vk.cardBudget", s.Get("LarpFlag.card-budget", ""));
                default: return s.Get("Vk." + o.Key, o.Default);
            }
        }

        internal static void Launch(Settings s, VodkaOption o, string v)
        {
            if (o.Target != "launch" || !o.Valid(v)) throw new ArgumentException(o.Label);
            switch (o.Key)
            {
                case "console": throw new ArgumentException(o.Key); // ProConsole owns the F10 transaction.
                case "display_mode": s.Fullscreen = v == "borderless"; return;
                case "frame_rate": s.FrameRate = int.Parse(v); return;
                case "streamBudget": s.StreamBudget = v == "" ? 0 : long.Parse(v); return;
                case "skipIntro": s.Intro = v != "true"; return;
                case "ultimateEdition": s.Set("VodkaUltimate", v == "true" ? "1" : "0"); return;
                case "viceCityPack": s.Set("VodkaVintage", v == "true" ? "1" : "0"); return;
                case "dlssInt8": s.Set("VodkaInt8", v); return;
                case "cardBudget": s.Remove("LarpFlag.card-budget"); break;
            }
            if (v == o.Default) s.Remove("Vk." + o.Key);
            else s.Set("Vk." + o.Key, v);
        }

        internal static string PrepareArgument(Settings s, LarpOptions.Caps caps)
        {
            string mode = s.Get("Vk.prepareMode", "balanced");
            if (Engines.Active == Engines.Vodka && caps.PrepareModes && Options["prepareMode"].Valid(mode))
                return " --prepare-mode " + mode;
            return caps.Balanced ? " --prepare-mode balanced" : "";
        }

        internal static string CardArgument(Settings s)
        {
            string v = s.Get("Vk.cardBudget", "");
            return v.Length > 0 && Options["cardBudget"].Valid(v) ? " --card-budget " + v : "";
        }

        // Unset options leave the engine's current defaults (including hardware adjustments) intact.
        static readonly string[][] Vars = {
            new[] { "shaderReplace", "SHADER_REPLACE" }, new[] { "resolution", "RESOLUTION" },
            new[] { "ultrawide", "ULTRAWIDE" }, new[] { "mipBias", "MIP_BIAS" },
            new[] { "gpuCrashDiagnostics", "D3D12_DRED" }, new[] { "dlssPreset", "DLSS_PRESET" },
            new[] { "subrenderWorkers", "SUBRENDER_WORKERS" }, new[] { "lazyPipelines", "LAZY_PIPELINES" },
            new[] { "perfOverlay", "PERF_OVERLAY" }, new[] { "hidePipelineBanner", "HIDE_PIPELINE_BANNER" },
            new[] { "gameLanguage", "GAME_LANGUAGE" }, new[] { "allowTearing", "NO_TEARING" },
            new[] { "vsync", "VSYNC" }, new[] { "asyncCompute", "ASYNC_COMPUTE" },
            new[] { "weatherFix", "WEATHER_FIX" }, new[] { "rainFix", "RAIN_FIX" },
            new[] { "dsTriggers", "DS_TRIGGERS" }, new[] { "dsHaptics", "DS_HAPTICS" },
            new[] { "dsTriggerStrength", "DS_TRIGGER_STRENGTH" }, new[] { "dsLightbar", "DS_LIGHTBAR" },
            new[] { "keptMipsMb", "KEPT_MIPS_MB" }, new[] { "dstorageCacheGb", "DSTORAGE_CACHE_GB" },
            new[] { "prompts", "PROMPTS" }
        };

        internal static void Environment(Settings s, IDictionary<string,string> env, bool shaders)
        {
            // Left unset on Auto, as its own launcher does (environment.rs): the first would lock the button icons chosen in F10 or in the
            // keys file, the second would force the PS5 triggers and rumble with any other pad.
            env.Remove("LARP_PROMPTS");
            env.Remove("LARP_DS_TRIGGERS");
            if (shaders && s.Has("Vk.prepareMode") && LarpOptions.Active.PrepareModes && s.Get("Vk.prepareMode", "") != "balanced")
            {
                string folder = s.Get("Vk.shaderReplace", "");
                if (folder.Length > 0 && Directory.Exists(folder)) env["LARP_SHADER_REPLACE"] = folder;
                return;
            }
            string input = s.Get("Vk.dsInput", "auto");
            if (input == "native" || input == "sdl")
            {
                env["LARP_DUALSENSE"] = input == "native" ? "native" : "auto";
                env["LARP_DS_SDL"] = input == "native" ? "0" : "1";
            }
            if (!shaders && !s.Fullscreen) env["LARP_DISPLAY_MODE"] = "windowed";
            foreach (string[] item in Vars)
            {
                if (shaders && item[0] == "dlssPreset") break;
                var o = Options[item[0]];
                string v = s.Get("Vk." + o.Key, o.Default);
                if (v == o.Default || !o.Valid(v)) continue;
                env["LARP_" + item[1]] = v == "true" || o.Key == "allowTearing" ? "1" : v == "false" ? "0" : v;
            }
            if (env.ContainsKey("LARP_RESOLUTION") || s.Get("Vk.ultrawide", "") == "true" || Engines.Compare(Engines.TagOf(LarpVersions.Active), "v0.8.0") < 0) return;
            int width, height;
            string size = Screen(out width, out height) ? AutoSize(s.Console, width, height) : "";
            if (size.Length > 0 && size != (s.Console == "series-x" ? "3840x2160" : "1920x1080")) env["LARP_RESOLUTION"] = size;
        }

        /// The resolution "Auto" is, as Vodka's own launcher works it out (hardware.rs `default_resolution`): the biggest one that fits the
        /// screen and the console's budget, one of the screen's own shape first.
        internal static string AutoSize(string console, int width, int height)
        {
            int cap = console == "series-x" ? 3840 * 2400 : 2560 * 1440, best = -1;
            bool bestSame = false;
            string found = "1280x720";
            foreach (string choice in Options["resolution"].Values)
            {
                string[] p = choice.Split('x');
                int w, h;
                if (p.Length != 2 || !int.TryParse(p[0], out w) || !int.TryParse(p[1], out h) || w > width || h > height || w * h > cap) continue;
                bool same = (long)w * height == (long)h * width;
                if (best >= 0 && (bestSame && !same || bestSame == same && w * h <= best)) continue;
                best = w * h; bestSame = same; found = choice;
            }
            return found;
        }

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        static extern bool EnumDisplaySettingsW(string device, int mode, byte[] devmode);

        /// The main screen's real pixels (a DEVMODEW by its offsets: dmSize 68, dmPelsWidth 172, dmPelsHeight 176).
        static bool Screen(out int width, out int height)
        {
            var mode = new byte[220];
            mode[68] = 220;
            bool ok = EnumDisplaySettingsW(null, -1, mode);
            width = BitConverter.ToInt32(mode, 172);
            height = BitConverter.ToInt32(mode, 176);
            return ok && width > 0 && height > 0;
        }
    }
}
