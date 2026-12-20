// ItsNotPasttelito VI - NVIDIA's Streamline 2.14.16, from NVIDIA's own GitHub: DLSS frame generation of the engines
// that use it (Vodka; larp has its own way). Only the files needed are read out of NVIDIA's 276 MB .zip (HTTP
// ranges), and each is checked against its SHA-256. Without it an engine works the same, without DLSS frame generation.
using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;

namespace Pasttelito
{
    internal static class Streamline
    {
        const string Url = "https://github.com/NVIDIA-RTX/Streamline/releases/download/v2.14.16/streamline-sdk-v2.14.16.zip";
        static readonly string[][] Files = {
            new[] { "bin/x64/sl.interposer.dll", "b1d7395aebd7b9722841d64dcf7433680020b6a8e421f851c16d5ba0c2182edf" },
            new[] { "bin/x64/sl.common.dll", "38eea3b4209afc455636ea372b5933d65fcc13becec6c84d101dcfc4d8648f75" },
            new[] { "bin/x64/sl.dlss_g.dll", "3ed9538df724993bea8a050195a6a78b9c8c8a566d5b05ade477aab3c390e90f" },
            new[] { "bin/x64/sl.reflex.dll", "443577e869352436ff7ec8f4d9c90418d3e95368436ce219261e0f4f07a38122" },
            new[] { "bin/x64/sl.pcl.dll", "5698c38e722318681f215c9fe68e45b9bedd51378acc699d8eee26e961e57770" },
            new[] { "bin/x64/nvngx_dlssg.dll", "8d59d49b36410dd6b62fef2503a5871d347415bd85d943fa0848563a95dd50c7" },
            new[] { "license.txt", "7b6f23e7d6f3ad6292f9308d2b42cdc3d82ae4e9b2abb55f230279d83bedd43d" },
            new[] { "3rd-party-licenses.md", "cb251639994465f31d2178c16acedf1ff4f9cef1c370a09782ed36d4c86c1dca" },
            new[] { "bin/x64/reflex.license.txt", "ebf83c07fb3b2939908c3795d887afde3161c89a28ba391724efc784ce1bdabe" } };

        internal static string Dir { get { return Path.Combine(Engines.Root, "runtimes", "streamline-2.14.16"); } }
        internal static bool Ready { get { return Files.All(f => File.Exists(Path.Combine(Dir, Path.GetFileName(f[0])))); } }

        static readonly System.Collections.Generic.Dictionary<string, bool> Uses = new System.Collections.Generic.Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);

        /// Whether the version brings it (a folder without its main file does not count: Vodka looks for that file too).
        internal static bool In(string bin) { return File.Exists(Path.Combine(bin, "streamline", "sl.interposer.dll")); }

        /// Whether the engine in that folder uses it, does not bring it, and it is not here yet.
        internal static bool WantedBy(string dir)
        {
            if (Ready || In(Path.Combine(dir, "bin"))) return false;
            lock (Uses)
            {
                string exe = Engines.ExeIn(dir);
                try { exe += "|" + File.GetLastWriteTimeUtc(exe).Ticks; } catch (Exception) { }
                bool uses;   // (read once per program: the page asks each time it is drawn)
                if (Uses.TryGetValue(exe, out uses)) return uses;
                try { return Uses[exe] = LarpOptions.Contains(File.ReadAllBytes(Engines.ExeIn(dir)), Encoding.ASCII.GetBytes("LARP_STREAMLINE_DIR")); }
                catch (Exception) { return false; }
            }
        }

        internal static void Install(CancellationToken stop, Action<int> progress)
        {
            if (Ready) return;
            string stage = LarpVersions.Stage();
            try
            {
                string x = Path.Combine(stage, "streamline");
                Directory.CreateDirectory(x);
                using (var remote = new Remote(Url, stop))
                using (var zip = new ZipArchive(remote, ZipArchiveMode.Read))
                {
                    int done = 0;
                    foreach (string[] f in Files)
                    {
                        stop.ThrowIfCancellationRequested();
                        ZipArchiveEntry item = zip.Entries.FirstOrDefault(z => z.FullName.Replace('\\', '/').Equals(f[0], StringComparison.OrdinalIgnoreCase));
                        if (item == null || item.Length > 64L << 20) throw new InvalidDataException("Streamline: " + f[0]);
                        string to = Path.Combine(x, Path.GetFileName(f[0]));
                        using (var input = item.Open())
                        using (var output = new FileStream(to, FileMode.CreateNew, FileAccess.Write)) input.CopyTo(output);
                        if (Updater.Sha256Of(to) != f[1]) throw new InvalidDataException("SHA-256: " + f[0]);
                        progress(++done * 100 / Files.Length);
                    }
                }
                Directory.CreateDirectory(Path.GetDirectoryName(Dir));
                Components.Discard(Dir, Files.Select(f => new[] { Path.GetFileName(f[0]), f[1] }));
                Directory.Move(x, Dir);
            }
            finally { try { LarpVersions.Clean(stage); } catch (Exception) { } }
        }

        internal static Stream Open(string url, CancellationToken stop) { return new Remote(url, stop); }

        /// A file on the web read where it is asked (HTTP ranges), the last 1 MB block kept.
        sealed class Remote : Stream
        {
            const int Block = 1 << 20;
            readonly string url;
            readonly CancellationToken stop;
            readonly long length;
            long at, have = -1;
            byte[] block;

            internal Remote(string url, CancellationToken stop)
            {
                this.url = url;
                this.stop = stop;
                // TLS 1.2 (GitHub's), whatever was asked before in this run.
                ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072;
                using (var r = Ask(0, 0))
                {
                    Match m = Regex.Match(r.Headers["Content-Range"] ?? "", @"/([0-9]+)$");
                    if (r.StatusCode != HttpStatusCode.PartialContent || !m.Success) throw new IOException("HTTP " + (int)r.StatusCode);
                    length = long.Parse(m.Groups[1].Value);
                }
            }

            HttpWebResponse Ask(long from, long to)
            {
                stop.ThrowIfCancellationRequested();
                var q = (HttpWebRequest)WebRequest.Create(url);
                q.UserAgent = "ItsNotPasttelito-VI-launcher";
                q.Timeout = q.ReadWriteTimeout = 20000;
                q.AddRange(from, to);
                try { using (stop.Register(q.Abort)) return (HttpWebResponse)q.GetResponse(); }
                catch (Exception) { stop.ThrowIfCancellationRequested(); throw; }
            }

            void Load(long n)
            {
                long from = n * Block, to = Math.Min(length, from + Block) - 1;
                var data = new byte[to - from + 1];
                using (var r = Ask(from, to))
                using (var s = r.GetResponseStream())
                using (stop.Register(r.Close))
                {
                    if (r.StatusCode != HttpStatusCode.PartialContent) throw new IOException("HTTP " + (int)r.StatusCode);
                    int got = 0, k;
                    try { while (got < data.Length && (k = s.Read(data, got, data.Length - got)) > 0) { stop.ThrowIfCancellationRequested(); got += k; } }
                    catch (Exception) { stop.ThrowIfCancellationRequested(); throw; }
                    stop.ThrowIfCancellationRequested();
                    if (got != data.Length) throw new EndOfStreamException(url);
                }
                block = data;
                have = n;
            }

            public override int Read(byte[] buffer, int offset, int count)
            {
                if (at >= length || count <= 0) return 0;
                long n = at / Block;
                if (n != have) Load(n);
                int from = (int)(at - n * Block), k = Math.Min(count, block.Length - from);
                Buffer.BlockCopy(block, from, buffer, offset, k);
                at += k;
                return k;
            }

            public override long Seek(long offset, SeekOrigin origin)
            {
                at = origin == SeekOrigin.Begin ? offset : origin == SeekOrigin.Current ? at + offset : length + offset;
                return at;
            }
            public override bool CanRead { get { return true; } }
            public override bool CanSeek { get { return true; } }
            public override bool CanWrite { get { return false; } }
            public override long Length { get { return length; } }
            public override long Position { get { return at; } set { at = value; } }
            public override void Flush() { }
            public override void SetLength(long value) { throw new NotSupportedException(); }
            public override void Write(byte[] buffer, int offset, int count) { throw new NotSupportedException(); }
        }
    }
}
