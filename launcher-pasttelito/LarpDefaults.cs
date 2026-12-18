// ItsNotPasttelito VI - The values larp-more-better's own launcher starts its larp with (steadiness and speed; one for
// AMD cards). Its larp.exe does not know them by itself, and this launcher starts larp.exe directly: they are read from the
// player's package, as its author wrote them (bin\launch.ps1 up to 0.6.x, inside larp-launcher.exe from 0.7.0 on). Here, only what it works
// out for each PC and the options it ships with (options.ini, the same in both).
using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;

namespace Pasttelito
{
    internal static class LarpDefaults
    {
        static string readFrom = "";
        static Dictionary<string, string> read;
        static Hardware card;

        /// Added to the environment of a larp-more-better's larp.exe; what is already there stays. Nothing for any other engine.
        internal static void Vars(SortedDictionary<string, string> env, string dir, bool seriesS, string cache, string f10)
        {
            Dictionary<string, string> values = Of(dir);
            if (values.Count == 0) return;
            if (card == null) card = Hardware.Detect();
            foreach (string[] o in Shipped) if (!values.ContainsKey(o[0])) values[o[0]] = o[1];
            Adjust(values, card, seriesS, Environment.ProcessorCount, FreeGb(cache));
            if (HybridIntel()) values["LARP_CORES"] = "free";
            string bin = Path.Combine(dir, "bin"), streamline = Path.Combine(bin, "streamline");
            if (File.Exists(Path.Combine(bin, "SDL3.dll"))) values["LARP_SDL_PATH"] = bin;
            if (File.Exists(Path.Combine(streamline, "sl.interposer.dll"))) values["LARP_STREAMLINE_DIR"] = streamline;
            string replace = Path.Combine(bin, "shader-replace");
            values["LARP_SHADER_REPLACE"] = Directory.Exists(replace) && Directory.GetFiles(replace, "*.dxil").Length > 0 ? replace : "off";
            string style = Path.Combine(Path.GetDirectoryName(f10), "menu_style.ini");
            FrameGeneration(values, card.GpuName, Text(f10), Text(style),
                Unlocker(dir), Directory.Exists(Path.Combine(bin, "dlss-unlocked")), values.ContainsKey("LARP_STREAMLINE_DIR"));
            foreach (var v in values) if (!env.ContainsKey(v.Key)) env[v.Key] = v.Value;
        }

        /// A settings file that cannot be read never stops the game's start.
        static string Text(string file)
        {
            try { return File.Exists(file) ? File.ReadAllText(file) : ""; }
            catch (Exception) { return ""; }
        }

        /// What its launcher works out for each PC (launch.ps1: Apply-AdapterRuntimeDefaults, Apply-MemoryRuntimeDefaults, Resolve-StreamPool12G,
        /// Resolve-SubrenderWorkers, Resolve-MimallocPurgeDelay).
        internal static void Adjust(Dictionary<string, string> values, Hardware pc, bool seriesS, int threads, double freeGb)
        {
            double ramMb = pc.RamGb * 1024, vramMb = pc.VramGb * 1024;
            if (!values.ContainsKey("LARP_SUBRENDER_WORKERS")) values["LARP_SUBRENDER_WORKERS"] = threads <= 12 ? "5" : threads < 16 ? "6" : "8";
            if (ramMb > 0 && ramMb <= 16384) values["MIMALLOC_PURGE_DELAY"] = "10";
            if (pc.IsAmd) values["LARP_RT_OWN_COMPACTION"] = "0";
            else if (!pc.IsNvidia && !pc.IsIntel) values.Remove("LARP_RT_OWN_COMPACTION");
            if (ramMb > 0 && ramMb <= 32768) values["LARP_KEEP_LASTING_PIPELINES"] = "0";
            if (ramMb >= 22528 && ramMb <= 32768) values["LARP_INFLATE_CACHE_MB"] = "192";
            values["LARP_STREAM_POOL_12G"] = !seriesS && vramMb >= 11000 ? "1" : "0";
            if (freeGb >= 0 && freeGb < 64) values["LARP_DSTORAGE_CACHE_GB"] = ((int)Math.Max(0, Math.Floor(freeGb - 10))).ToString();
        }

        /// Set-FrameGenerationEnvironment, with the F10 settings of the game and of its menu (menu_style.ini: the player's own choice of
        /// multi frame generation on cards before RTX 50, which is never gone against).
        internal static void FrameGeneration(Dictionary<string, string> values, string gpu, string f10, string style, bool unlocker, bool dlssUnlocked, bool streamline)
        {
            string times = F10(f10, "frame_generation"), generator = F10(f10, "frame_generator");
            string menu = F10(style, "mfg_unlocker");
            bool asked = menu == "1" && unlocker, many = Regex.IsMatch(times, "^[3-6]x$");
            if (menu != "0" && menu != "1" && (unlocker && !Regex.IsMatch(gpu ?? "", @"GeForce RTX\s*50\d\d", RegexOptions.IgnoreCase)
                || many && Regex.IsMatch(gpu ?? "", @"GeForce RTX\s+40\d\d", RegexOptions.IgnoreCase)))
            {
                values["LARP_MFG_UNLOCKER"] = "1";
                asked = true;
            }
            if (!asked && !dlssUnlocked && many && (generator.Length == 0 || generator == "default") && Regex.IsMatch(gpu ?? "", @"GeForce RTX\s*(20|30)\d\d", RegexOptions.IgnoreCase))
                values["LARP_FRAME_GENERATOR"] = "mvfg";
            if (generator != "skodar") values["LARP_FG_BACKEND"] = "streamline";
            else if (asked && streamline) values["LARP_FG_BACKEND"] = "native";
        }

        /// Find-MfgUnlockerDll.
        static bool Unlocker(string dir)
        {
            string app = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "larp");
            foreach (string d in new[] { Path.Combine(dir, @"bin\mfg"), Path.Combine(dir, "mfg"), Path.Combine(app, "mfg"), Path.Combine(app, "mfg-unlocker") })
                if (File.Exists(Path.Combine(d, "winmm.dll")) || File.Exists(Path.Combine(d, "MFGUnlocker.dll"))) return true;
            return File.Exists(Path.Combine(dir, @"bin\winmm.dll"));
        }

        static string F10(string text, string name)
        {
            // The last one counts.
            Match m = Regex.Match(text, @"(?mi)^\s*" + name + @"\s*=\s*([^;#\r\n]*)", RegexOptions.RightToLeft);
            return m.Success ? m.Groups[1].Value.Trim().ToLowerInvariant() : "";
        }

        /// The options it ships with that it hands to larp.exe.
        static readonly string[][] Shipped = {
            new[] { "LARP_ANISO_16", "1" }, new[] { "LARP_WEATHER_FIX", "1" }, new[] { "LARP_HAIR_TILE_SHADOWS", "1" },
            new[] { "LARP_RT_ULTRA", "off" }, new[] { "LARP_RT_EXPERIMENTAL", "off" }, new[] { "LARP_RT_Q3_PROBES", "32" },
            new[] { "LARP_FG_TARGET", "off" }, new[] { "LARP_FG_MIN_FPS", "off" }, new[] { "LARP_LOD_SCALE_DEFAULT", "1.00" },
            new[] { "LARP_DS_TRIGGER_STRENGTH", "strong" }, new[] { "LARP_HAPTICS_GAIN_DB", "8" }, new[] { "LARP_DLSS_PRESET", "k" },
        };

        static double FreeGb(string dir)
        {
            try { return new DriveInfo(Path.GetPathRoot(Path.GetFullPath(dir))).AvailableFreeSpace / 1073741824.0; }
            catch (Exception) { return -1; }
        }

        [DllImport("kernel32.dll")]
        static extern bool GetSystemCpuSetInformation(byte[] info, int length, out int needed, IntPtr process, int flags);

        /// An Intel processor with cores of more than one class (Test-IntelHybridCpu).
        static bool HybridIntel()
        {
            try
            {
                if (!(Environment.GetEnvironmentVariable("PROCESSOR_IDENTIFIER") ?? "").EndsWith("GenuineIntel", StringComparison.Ordinal)) return false;
                int size;
                GetSystemCpuSetInformation(null, 0, out size, IntPtr.Zero, 0);
                var info = new byte[size];
                if (size == 0 || !GetSystemCpuSetInformation(info, size, out size, IntPtr.Zero, 0)) return false;
                int first = -1;
                // SYSTEM_CPU_SET_INFORMATION: Size at 0, EfficiencyClass at 18.
                for (int at = 0; at + 18 < size; )
                {
                    int one = BitConverter.ToInt32(info, at);
                    if (one < 19) return false;
                    if (first >= 0 && info[at + 18] != first) return true;
                    first = info[at + 18];
                    at += one;
                }
            }
            catch (Exception) { }
            return false;
        }

        /// A copy of the package's values; empty when it has none (the earlier larp, Vodka, another engine).
        internal static Dictionary<string, string> Of(string dir)
        {
            var none = new Dictionary<string, string>();
            try
            {
                if (Engines.ReceiptOf(dir) != null || LarpVersions.BuildLine(dir, "version").Length == 0 && LarpVersions.Earlier(dir)) return none;
                string script = Path.Combine(dir, @"bin\launch.ps1"), exe = Path.Combine(dir, "larp-launcher.exe");
                var file = new FileInfo(File.Exists(script) ? script : exe);
                if (!file.Exists || file.Length > 200L << 20) return none;
                string key = file.FullName + "|" + file.Length + "|" + file.LastWriteTimeUtc.Ticks;
                if (read == null || readFrom != key)
                {
                    read = file.FullName.EndsWith(".ps1", StringComparison.OrdinalIgnoreCase) ? FromScript(File.ReadAllText(script)) : FromProgram(File.ReadAllBytes(exe));
                    readFrom = key;
                }
                return new Dictionary<string, string>(read);
            }
            catch (Exception e) { AppLog.Write("larp defaults: " + e.Message); return none; }
        }

        const string Name = "LARP_[A-Z0-9_]+", Value = "[A-Za-z0-9_.-]+";

        /// Its table ($runtimeDefaults) and the plain values set after it. Read as text: nothing of the script is run.
        internal static Dictionary<string, string> FromScript(string text)
        {
            var d = new Dictionary<string, string>();
            int at = text.IndexOf("$runtimeDefaults = [ordered]@{", StringComparison.Ordinal), end = at < 0 ? -1 : text.IndexOf("\n}", at, StringComparison.Ordinal);
            if (end < 0) return d;
            foreach (Match m in Regex.Matches(text.Substring(at, end - at), @"(?m)^\s+(" + Name + ") = '(" + Value + @")'\s*$")) d[m.Groups[1].Value] = m.Groups[2].Value;
            foreach (Match m in Regex.Matches(text.Substring(end), @"(?m)^\$env:(" + Name + ") = '(" + Value + @")'\s*$")) d[m.Groups[1].Value] = m.Groups[2].Value;
            foreach (Match m in Regex.Matches(text.Substring(end), @"(?m)^if \(-not \$env:(" + Name + @")\) \{ \$env:\1 = '(" + Value + @")' \}\s*$")) d[m.Groups[1].Value] = m.Groups[2].Value;
            return d;
        }

        /// The "defaults" of the run-v1 document inside larp-launcher.exe.
        internal static Dictionary<string, string> FromProgram(byte[] bytes)
        {
            var d = new Dictionary<string, string>();
            int at = Find(bytes, "\"protocol\": \"run-v1\"", 0), start = at < 0 ? -1 : Find(bytes, "\"defaults\": {", at), end = start < 0 || start - at > 65536 ? -1 : Find(bytes, "}", start);
            if (end < 0 || end - start > 65536) return d;
            foreach (Match m in Regex.Matches(Encoding.ASCII.GetString(bytes, start, end - start), "\"(" + Name + ")\": \"(" + Value + ")\"")) d[m.Groups[1].Value] = m.Groups[2].Value;
            return d;
        }

        static int Find(byte[] bytes, string what, int from)
        {
            byte[] w = Encoding.ASCII.GetBytes(what);
            for (int i = Array.IndexOf(bytes, w[0], from); i >= 0 && i <= bytes.Length - w.Length; i = Array.IndexOf(bytes, w[0], i + 1))
            {
                int n = 1;
                while (n < w.Length && bytes[i + n] == w[n]) n++;
                if (n == w.Length) return i;
            }
            return -1;
        }
    }
}
