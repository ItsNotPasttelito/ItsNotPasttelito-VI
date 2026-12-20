// ItsNotPasttelito VI - Vodka's optional runtimes, as its own launcher offers them: what F10 turns on and needs a
// download is asked for, downloaded and put in place. Each comes from its maker's site, pinned by SHA-256
// (the list: Vodka's launcher/src-tauri/src/runtimes.rs). Kept in engines\runtimes, shared by every Vodka version.
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;

namespace Pasttelito
{
    internal sealed class Component
    {
        internal string Id, Name, Es, En, Folder, Zip, From;
        internal double Mb;
        /// Cards it is for: 0 any, 1 any RTX, 2 RTX 20/30/40, 3 RTX 20/30.
        internal int Cards;
        /// name here, name in the .zip (or the whole address), SHA-256
        internal string[][] Files;

        internal string Dir { get { return Path.Combine(Engines.Root, "runtimes", Folder); } }
        internal bool Ready
        {
            get { return Id == "streamline" ? Streamline.Ready : Files.All(f => File.Exists(Path.Combine(Dir, f[0]))); }
        }
        internal bool Suits(Hardware hw)
        {
            if (Cards == 0) return true;
            if (hw == null || !hw.IsNvidiaRtx) return false;
            return Cards == 1 || hw.RtxSeries <= (Cards == 2 ? 40 : 30);
        }

        internal void Install(CancellationToken stop, Action<int> progress)
        {
            if (Ready) return;
            if (Id == "streamline") { Streamline.Install(stop, progress); return; }
            LarpVersions.PlainPath(Dir);
            string stage = LarpVersions.Stage();
            try
            {
                string x = Path.Combine(stage, Folder);
                Directory.CreateDirectory(x);
                if (Zip != null)
                    using (var remote = Streamline.Open(Zip, stop))
                    using (var zip = new ZipArchive(remote, ZipArchiveMode.Read))
                    {
                        var items = Files.Select(f => zip.Entries.FirstOrDefault(z => z.FullName.Replace('\\', '/').Equals(f[1], StringComparison.OrdinalIgnoreCase))).ToArray();
                        if (items.Any(i => i == null || i.Length <= 0 || i.Length > 512L << 20)) throw new InvalidDataException(Name + ": .zip");
                        long all = items.Sum(i => i.Length), done = 0;
                        for (int n = 0; n < items.Length; n++)
                            using (var input = items[n].Open()) Save(input, x, Files[n], items[n].Length, stop, ref done, all, progress);
                    }
                else
                    for (int n = 0; n < Files.Length; n++)
                    {
                        ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072;
                        var q = (HttpWebRequest)WebRequest.Create(Files[n][1]);
                        q.UserAgent = "ItsNotPasttelito-VI-launcher";
                        q.Timeout = q.ReadWriteTimeout = 20000;
                        using (stop.Register(q.Abort))
                        using (var r = (HttpWebResponse)q.GetResponse())
                        using (var input = r.GetResponseStream())
                        {
                            if (r.ResponseUri.Scheme != Uri.UriSchemeHttps || r.ContentLength > 512L << 20) throw new InvalidDataException(Name);
                            int at = n;
                            long done = 0;
                            Save(input, x, Files[n], 512L << 20, stop, ref done, Math.Max(1, r.ContentLength), p => progress((at * 100 + Math.Min(100, p)) / Files.Length));
                        }
                    }
                stop.ThrowIfCancellationRequested();
                if (Game.AnyGameRunning()) throw new IOException(L.T("Cierra el juego y vuelve a intentarlo.", "Close the game and try again."));
                LarpVersions.PlainPath(Dir);
                Directory.CreateDirectory(Path.GetDirectoryName(Dir));
                Components.Discard(this);
                Directory.Move(x, Dir);
                AppLog.Write("Component: " + Folder + " installed");
            }
            finally { try { LarpVersions.Clean(stage); } catch (Exception) { } }
        }

        static void Save(Stream input, string dir, string[] f, long max, CancellationToken stop, ref long done, long all, Action<int> progress)
        {
            string to = Path.Combine(dir, f[0].Replace('/', '\\'));
            Directory.CreateDirectory(Path.GetDirectoryName(to));
            using (var output = new FileStream(to, FileMode.CreateNew, FileAccess.Write))
            {
                var buffer = new byte[81920];
                int n;
                while ((n = input.Read(buffer, 0, buffer.Length)) > 0)
                {
                    stop.ThrowIfCancellationRequested();
                    if (output.Position + n > max) throw new InvalidDataException(f[0]);
                    output.Write(buffer, 0, n);
                    done += n;
                    progress((int)(100 * done / all));
                }
            }
            if (Updater.Sha256Of(to) != f[2]) throw new InvalidDataException("SHA-256: " + f[0]);
        }
    }

    internal static class Components
    {
        internal static readonly Component[] All = {
            new Component { Id = "streamline", Name = "NVIDIA Streamline 2.14.16", Cards = 1, Mb = 10, From = "NVIDIA", Folder = "streamline-2.14.16",
                Es = "Generación de frames DLSS y NVIDIA Reflex.", En = "DLSS frame generation and NVIDIA Reflex." },
            new Component { Id = "mfg", Name = "MFG-Unlocker 1.7.3", Cards = 2, Mb = 16, From = "GitHub (dashdogy)", Folder = "mfg-1.7.3",
                Es = "Generación de frames DLSS x3 y x4 en RTX 40, y DLSS x2 a x4 en RTX 20 y 30.", En = "DLSS frame generation 3x and 4x on RTX 40, and 2x to 4x on RTX 20 and 30.",
                Zip = "https://github.com/dashdogy/MFG-Unlocker/releases/download/v1.7.3/MFGUnlocker-v1.7.3.zip",
                Files = new[] { new[] { "MFGUnlocker.dll", "MFGUnlocker.dll", "ae31d1d40ad47c017e7a61c94b40ee828475ebc544bf4a84711c70b7fa46db7c" } } },
            // (DLSS Ray Reconstruction is not one: the launcher already has it, with its DLSS 310.9.16.)
            new Component { Id = "warp", Name = "Reflex 2 Frame Warp 310.7", Cards = 1, Mb = 1, From = "GitHub (Vodka)", Folder = "frame-warp-310.7",
                Es = "Menos retraso al mover la cámara. Necesita un escalador activo.", En = "Less delay when you move the camera. Needs an active upscaler.",
                Files = new[] { new[] { "nvngx_latewarp.dll", "https://github.com/skuza-oss/vodka-runtimes/releases/download/latewarp-310.7/nvngx_latewarp.dll", "4cd075c1602458f731480db39c8c84965fb15c36e77c5ecc3304a6c199a893d2" } } },
            new Component { Id = "int8", Name = "DLSS INT8 Accelerator 0.4.3", Cards = 3, Mb = 217, From = "GitHub (sdli1995)", Folder = "dlss-int8-0.4.3-bugfix2",
                Es = "Acelera DLSS y su generación de frames en RTX 20 y 30.", En = "Speeds up DLSS and its frame generation on RTX 20 and 30.",
                Zip = "https://github.com/sdli1995/dlssg_for_sm86/releases/download/0.4.3-bugfix2/dlssg-release-0.4.3-bugfix2-x64.zip",
                Files = new[] {
                    new[] { "dlssg_sm86.dll", "version.dll", "898190fe1521027cd6b3a2a881a2558a993be7dbf9c94ec90c6128e36f634a56" },
                    new[] { "dlssg_sm86/backend/sm86_backend.dll", "dlssg_sm86/backend/sm86_backend.dll", "2e73ff16db16cf75bd9aecfdbe918520c112db4595572602bab0be311e472fdb" },
                    new[] { "dlssg_sm86/kernels/fg_kernels.dll", "dlssg_sm86/kernels/fg_kernels.dll", "1b98a185873edefbfac0fbc2874b1da85289b84c963d340f87c7cc5e7eaff7b3" },
                    new[] { "dlssg_sm86/runtime/nvngx_dlssg.dll", "dlssg_sm86/runtime/nvngx_dlssg.dll", "cadee1aa6db3907babdc3285da2aebc4553d92b89c38ba3eae8abd8bba1bea72" },
                    new[] { "dlssg_sm86/sr/nvngx_dlss.dll", "dlssg_sm86/sr/nvngx_dlss.dll", "858ccff96360c3098db9264cd6f13d04a027e09b6ce7ad5bbc297570e824b4f2" },
                    new[] { "dlssg_sm86/sr/sr_kernels.dll", "dlssg_sm86/sr/sr_kernels.dll", "da77fb2ee39137145545511b68a179c85942b32615ddc615dcc4807a9c48801c" },
                    new[] { "dlssg_sm86/rr/nvngx_dlssd.dll", "dlssg_sm86/rr/nvngx_dlssd.dll", "8be37e0da7a04852a84e45315f7d231ca59a3c3c71f6b4ea9680e883966b3cbf" },
                    new[] { "dlssg_sm86/rr/rr_kernels.dll", "dlssg_sm86/rr/rr_kernels.dll", "66450c1e516c8341323adb95eb4b872b8165ee6bec0edc0c7919368c94d4cc7a" },
                    new[] { "THIRD_PARTY_NOTICES.txt", "THIRD_PARTY_NOTICES.txt", "4963071aad4988b4b2323a35eb36ae0fbb23faba3d50be03cf0d85313f5206b9" } } },
            new Component { Id = "xess", Name = "Intel XeSS 3.0.2", Mb = 101, From = "Intel", Folder = "xess-3.0.2",
                Es = "Escalado y generación de frames de Intel. Vale para cualquier tarjeta.", En = "Intel's upscaling and frame generation. For any card.",
                Zip = "https://github.com/intel/xess/releases/download/v3.0.2/XeSS_SDK_3.0.2.zip",
                Files = new[] {
                    new[] { "libxess.dll", "bin/libxess.dll", "251659dd84a3e84de67c886a4186e01f3eca49b00641906fe38bb6b807e5d5b7" },
                    new[] { "libxess_fg.dll", "bin/libxess_fg.dll", "ec5e0c65e075570c6ede72618bb666d0be0c2e10b2ea9762c0fe8cb8e375ab27" },
                    new[] { "libxell.dll", "bin/libxell.dll", "d2030dcd694fda8f2ec7e044b13e6db8f0b56d4ba9113a5efad334e3f3ded8c7" },
                    new[] { "LICENSE.txt", "LICENSE.txt", "784be42c39a4a4d03cf85d88e15e59d75828fca773ce45b8dbfffbd7eaf208df" } } },
            new Component { Id = "sdl", Name = "SDL3 3.4.20", Mb = 3, From = "GitHub (SDL)", Folder = "sdl3-3.4.20",
                Es = "Mejor soporte de mandos de PlayStation y otros.", En = "Better support for PlayStation and other controllers.",
                Zip = "https://github.com/libsdl-org/SDL/releases/download/release-3.4.20/SDL3-3.4.20-win32-x64.zip",
                Files = new[] {
                    new[] { "SDL3.dll", "SDL3.dll", "66844f10251cc1c10619ed5d8e4e3224f564900ee6d69ba87d63de782addae40" },
                    new[] { "sdl3-license.txt", "LICENSE.txt", "1c040b8271b37e5076359f8fd54240e371114112924d2df81ef87c7d6a1dfdfd" } } } };

        internal static Component Get(string id) { return All.First(c => c.Id == id); }
        internal static readonly string[] Int8Modes = { "off", "auto-precision", "auto-performance", "m-int8", "m-perf", "l-int8", "l-perf" };
        internal static bool UseMfg(Settings s) { return s.Get("Vk.useMfgUnlocker", "true") != "false"; }
        internal static string Int8(Settings s, Hardware hw)
        {
            string mode = s.Get("VodkaInt8", "off");
            return Get("int8").Suits(hw) && Int8Modes.Contains(mode) ? mode : "off";
        }

        /// F10's settings (the last value of each key counts, as in the game).
        internal static Dictionary<string, string> Read(string file)
        {
            var all = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            if (file == null || !File.Exists(file)) return all;
            foreach (string line in File.ReadLines(file))
            {
                Match m = Regex.Match(line, @"^\s*([a-z0-9_]+)\s*=\s*([^;#]+)", RegexOptions.IgnoreCase);
                if (m.Success) all[m.Groups[1].Value] = m.Groups[2].Value.Trim().ToLowerInvariant();
            }
            return all;
        }

        static string Of(Dictionary<string, string> f10, string key, string other) { string v; return f10.TryGetValue(key, out v) ? v : other; }
        static int Rate(Dictionary<string, string> f10) { Match m = Regex.Match(Of(f10, "frame_generation", "off"), "^([2-4])x$"); return m.Success ? int.Parse(m.Groups[1].Value) : 0; }
        static bool ByDlss(Dictionary<string, string> f10) { string g = Of(f10, "frame_generator", "default"); return Rate(f10) > 0 && (g == "default" || g == "dlss"); }

        /// Whether this start loads the unlocker, INT8's frame generation or neither (Vodka's process/runtimes.rs, `dlss_fg_runtime`).
        internal static string FrameGen(Dictionary<string, string> f10, Hardware hw, string int8)
        {
            if (hw == null || !hw.IsNvidiaRtx || Of(f10, "frame_generator", "default") == "xess" && Rate(f10) > 0) return "";
            if (hw.RtxSeries == 20 || hw.RtxSeries == 30)
                return int8 != "off" ? "int8" : ByDlss(f10) || Of(f10, "neural_rendering", "off") != "on" ? "mfg" : "";
            return hw.RtxSeries == 40 && ByDlss(f10) && Rate(f10) > 2 ? "mfg" : "";
        }

        /// What F10 (and the INT8 choice) has on and is not here.
        internal static List<Component> Missing(Dictionary<string, string> f10, Hardware hw, string int8, string bin)
        {
            var ids = new List<string>();
            if (ByDlss(f10) && hw != null && hw.IsNvidiaRtx)
            {
                if (!Streamline.In(bin)) ids.Add("streamline");
                if (FrameGen(f10, hw, int8) == "mfg") ids.Add("mfg");
            }
            if (int8 != "off") ids.Add("int8");
            if (Of(f10, "frame_warp", "off") == "on" && !File.Exists(Path.Combine(bin, @"dlss\nvngx_latewarp.dll"))) ids.Add("warp");
            if ((Of(f10, "upscaler", "default") == "xess" || XessFg(f10)) && !OwnXess(f10, bin)) ids.Add("xess");
            return ids.Select(Get).Where(c => c.Suits(hw) && !c.Ready).ToList();
        }

        static bool XessFg(Dictionary<string, string> f10) { return Of(f10, "frame_generator", "default") == "xess" && Rate(f10) > 0; }
        /// Whether the version brings all the XeSS that is on.
        static bool OwnXess(Dictionary<string, string> f10, string bin)
        {
            return File.Exists(Path.Combine(bin, @"xess\libxess.dll")) && (!XessFg(f10) || File.Exists(Path.Combine(bin, @"xess\libxess_fg.dll")));
        }

        static string DlssSet { get { return Path.Combine(Engines.Root, "runtimes", "dlss-set"); } }

        /// NGX takes one folder: the bundled DLSS with the optional ones beside it (or the version's own bin\dlss, with them added;
        /// one that the version brings is never replaced: ours has a mark beside it). Files are only written when the game starts.
        static void PrepareDlss(SortedDictionary<string, string> env, string bin, bool start)
        {
            var extra = new[] { Get("warp") }.Where(c => c.Ready).ToList();
            if (extra.Count == 0) return;
            string own = Path.Combine(bin, "dlss"), to = Directory.Exists(own) ? own : DlssSet;
            if (!start) { if (to != own) env["LARP_DLSS_PATH"] = to; return; }
            LarpVersions.PlainPath(to);
            Directory.CreateDirectory(to);
            if (to != own)
                foreach (string f in Directory.GetFiles(Path.Combine(LarpVersions.Support, @"bin\dlss"))) CopyNew(f, to);
            foreach (Component c in extra)
            {
                string dll = Path.Combine(to, c.Files[0][0]);
                if (to == own && File.Exists(dll) && !(File.Exists(dll + Mark) && Updater.Sha256Of(dll) == File.ReadAllText(dll + Mark))) continue;
                CopyNew(Path.Combine(c.Dir, c.Files[0][0]), to);
                if (to == own) File.WriteAllText(dll + Mark, Updater.Sha256Of(dll));
            }
            // (Only once it is whole: until then, the launcher's own DLSS.)
            if (to != own) env["LARP_DLSS_PATH"] = to;
        }

        const string Mark = ".pasttelito";

        static void CopyNew(string file, string dir)
        {
            var from = new FileInfo(file);
            var to = new FileInfo(Path.Combine(dir, from.Name));
            if (to.Exists && to.Length == from.Length && to.LastWriteTimeUtc == from.LastWriteTimeUtc) return;
            string part = to.FullName + ".new";
            File.Copy(file, part, true);
            if (to.Exists) File.Delete(to.FullName);
            File.Move(part, to.FullName);
        }

        internal static void Vars(SortedDictionary<string, string> env, string dir, Settings s, Hardware hw, string f10File, bool preload, bool start = false)
        {
            string bin = Path.Combine(dir, "bin");
            Dictionary<string, string> f10;
            try { f10 = Read(f10File); } catch (Exception) { f10 = new Dictionary<string, string>(); }
            try { if (!preload) PrepareDlss(env, bin, start); } catch (Exception e) { AppLog.Write("Components: DLSS " + e.Message); }
            Component xess = Get("xess"), sdl = Get("sdl"), mfg = Get("mfg"), fast = Get("int8");
            bool ownXess = OwnXess(f10, bin);
            if (!ownXess && xess.Ready) env["LARP_XESS_PATH"] = xess.Dir;
            if (!preload && (ownXess || xess.Ready) && XessFg(f10)) env["LARP_XESS_FG"] = Rate(f10).ToString();
            if (!File.Exists(Path.Combine(bin, "SDL3.dll")) && sdl.Ready) env["LARP_SDL_PATH"] = sdl.Dir;
            string int8 = fast.Ready ? Int8(s, hw) : "off";
            bool streamline = env.ContainsKey("LARP_STREAMLINE_DIR") || Streamline.In(bin);
            string load = streamline ? FrameGen(f10, hw, int8) : "";
            // The two hook NGX: never both.
            string custom = s.Get("Vk.mfgUnlocker", "");
            if (custom.Length > 0 && !VodkaSettings.Options["mfgUnlocker"].Valid(custom)) custom = "";
            bool use = UseMfg(s);
            if (!use) env.Remove("LARP_MFG_UNLOCKER");
            if (use && load == "mfg" && (custom.Length > 0 || mfg.Ready))
            {
                env["LARP_MFG_UNLOCKER"] = custom.Length > 0 ? custom : Path.Combine(mfg.Dir, "MFGUnlocker.dll");
                if (!preload && start) { MenuSeen(dir); MenuSeen(bin); }
                return;
            }
            if (int8 == "off") return;
            env["LARP_DLSS_INT8"] = int8;
            env["LARP_DLSS_INT8_DIR"] = fast.Dir;
            if (load == "int8") env["LARP_DLSS_INT8_FG"] = "1";
        }

        /// The unlocker opens its own menu over the game the first time: told it was seen, as Vodka's launcher does.
        static void MenuSeen(string dir)
        {
            try
            {
                string file = Path.Combine(dir, "RTX40MFG-UI.ini"), text = File.Exists(file) ? File.ReadAllText(file) : "";
                string now = Seen(text);
                if (now != text) File.WriteAllText(file, now, new UTF8Encoding(false));
            }
            catch (Exception e) { AppLog.Write("MFG: " + e.Message); }
        }

        internal static string Seen(string text)
        {
            const string Key = "FirstLaunchMenuShown=1";
            var lines = Regex.Split(text, "\r?\n").ToList();
            int section = lines.FindIndex(l => l.Trim().Equals("[Overlay]", StringComparison.OrdinalIgnoreCase));
            if (section < 0) return (text.Length == 0 || text.EndsWith("\n") ? text : text + "\r\n") + "[Overlay]\r\n" + Key + "\r\n";
            for (int i = section + 1; i < lines.Count && !lines[i].TrimStart().StartsWith("["); i++)
                if (Regex.IsMatch(lines[i], @"^\s*FirstLaunchMenuShown\s*=", RegexOptions.IgnoreCase))
                {
                    if (Regex.IsMatch(lines[i], @"=\s*1\s*$")) return text;
                    lines[i] = Key;
                    return string.Join("\r\n", lines);
                }
            lines.Insert(section + 1, Key);
            return string.Join("\r\n", lines);
        }

        /// What the launcher put there is deleted; with anything else in it (the player's, or changed), the folder goes to the Recycle Bin.
        internal static void Discard(Component c)
        {
            Discard(c.Dir, (c.Files ?? new string[0][]).Where(k => k.Length > 2).Select(k => new[] { k[0], k[2] }));
        }

        /// `files`: the name and the SHA-256 of each one of ours.
        internal static void Discard(string dir, IEnumerable<string[]> files)
        {
            if (!Directory.Exists(dir)) return;
            LarpVersions.PlainTree(dir);
            bool ours = Directory.GetFiles(dir, "*", SearchOption.AllDirectories).All(f =>
                files.Any(k => Path.Combine(dir, k[0].Replace('/', '\\')).Equals(f, StringComparison.OrdinalIgnoreCase) && Updater.Sha256Of(f) == k[1]));
            if (ours) LarpVersions.Clean(dir);
            else Microsoft.VisualBasic.FileIO.FileSystem.DeleteDirectory(dir, Microsoft.VisualBasic.FileIO.UIOption.OnlyErrorDialogs,
                Microsoft.VisualBasic.FileIO.RecycleOption.SendToRecycleBin, Microsoft.VisualBasic.FileIO.UICancelOption.ThrowException);
        }

        internal static void Remove(Component c)
        {
            if (Game.AnyGameRunning()) throw new IOException(L.T("Cierra el juego primero.", "Close the game first."));
            LarpVersions.PlainPath(c.Dir);
            if (c.Id == "warp")
            {
                if (Directory.Exists(DlssSet)) LarpVersions.Clean(DlssSet);
                foreach (string id in Engines.Local("vodka"))
                {
                    string file = Path.Combine(LarpVersions.PathFor(id), @"bin\dlss", c.Files[0][0]);
                    LarpVersions.PlainPath(file);
                    if (!File.Exists(file + Mark)) continue;
                    if (File.Exists(file) && Updater.Sha256Of(file) == c.Files[0][2]) File.Delete(file);
                    File.Delete(file + Mark);
                }
            }
            Discard(c);
        }
    }
}
