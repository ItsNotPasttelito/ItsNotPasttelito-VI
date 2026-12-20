// ItsNotPasttelito VI - Vodka's optional DLSS 5 runtime. Only the signed build belongs in an NGX search path.
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;

namespace Pasttelito
{
    internal sealed class NeuralRendering
    {
        const string Url = "https://github.com/ShyVortex/dlss-unlocked/releases/download/NR-v0.10.11/dlss-unlocked-standalone-NR-v0.10.11.zip";
        const long Size = 745405590;
        const string ZipHash = "ccdaeed76f8a1cf4247909b11635b79aa23a727012a7baf867c8b4796f7488e4";
        const string Signed = "2bc19bc09a7b89dd44f73e2ac0108fcc586e2154bdd0830f242f4f040e28789f";
        const string Compat = "cdfa6c1ec784867182164c7836f324f087b5c9f374d0c9fe46f54999feabf3ed";
        const string Dll = "nvngx_dlssnr.dll", BaseDll = "nvngx_dlss.dll";
        const string Dlss = "dlss", OpenNr = "dlss-nr-compat";
        static string Cache { get { return Path.Combine(Engines.Root, "runtimes", "dlss-nr-0.10.11"); } }
        static string Bundled { get { return Path.Combine(LarpVersions.Support, "bin", Dlss); } }

        readonly string bin, folder, hash, game;
        bool reuseInstalled;
        internal readonly string Id;
        internal readonly bool Native;
        internal NeuralRendering(Settings s, Hardware hw)
        {
            Id = LarpVersions.Active;
            bin = Path.Combine(Engines.PathFor(Id), "bin");
            Native = hw.RtxSeries == 50;
            folder = Native ? Dlss : OpenNr;
            hash = Native ? Signed : Compat;
            game = s.GameDir;
        }

        internal static bool Applies(Hardware hw)
        {
            return hw != null && hw.IsNvidiaRtx && (hw.RtxSeries == 20 || hw.RtxSeries == 30 || hw.RtxSeries == 40 || hw.RtxSeries == 50)
                && Environment.OSVersion.Platform == PlatformID.Win32NT && Engines.Active == Engines.Vodka;
        }

        // The first handover inherits the live settings if Vodka has no copy yet.
        internal static string F10() { return F10(Profiles.Active, Engines.Active.Key); }

        internal static string F10(int profile, string engine)
        {
            string title = ProConsole.Title(profile), live = Path.Combine(title, "settings.ini");
            Local(title);
            string file = Engines.F10In(title, engine);
            if (!File.Exists(file)) file = live;
            if (!File.Exists(file)) return null;
            Local(file);
            return file;
        }

        /// Whether its download is here already (the settings page's badge; the hash is checked when it is installed).
        internal static bool Downloaded(Hardware hw)
        {
            return File.Exists(Path.Combine(Cache, hw.RtxSeries == 50 ? Dlss : OpenNr, Dll));
        }

        internal static bool Enabled()
        {
            string file = F10();
            if (file == null) return false;
            bool on = false;
            foreach (string line in File.ReadLines(file))
            {
                Match m = Regex.Match(line, @"^\s*neural_rendering\s*=\s*([^;#\s]+)\s*([;#].*)?$", RegexOptions.IgnoreCase);
                if (m.Success) on = m.Groups[1].Value.Equals("on", StringComparison.OrdinalIgnoreCase);
            }
            return on;
        }

        static void Local(string path)
        {
            string root = Path.GetPathRoot(Path.GetFullPath(path));
            if (root.StartsWith(@"\\") || new DriveInfo(root).DriveType == DriveType.Network) throw new IOException();
            LarpVersions.PlainPath(path);
            if (File.Exists(path) && SharedSettings.Linked(path)) throw new IOException();
        }

        void Destination(string path)
        {
            if (!Game.IsInside(path, Settings.Home) || (game.Length > 0 && (Game.IsInside(path, game) || Game.IsInside(game, path))))
                throw new IOException();
            Local(path);
        }

        static bool CheckHash(string what, string actual, string expected)
        {
            bool ok = actual == expected;
            AppLog.Write("DLSS 5 NR: " + what + " SHA-256 " + (ok ? "OK" : "mismatch"));
            return ok;
        }

        // A file already checked (same path, size and time) is not hashed again on each Play.
        static readonly Dictionary<string, string> checkedFiles = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        bool Valid(string dir, string what)
        {
            string file = Path.Combine(dir, Dll);
            Destination(file);
            if (!File.Exists(file)) return false;
            var info = new FileInfo(file);
            string stamp = info.Length + "|" + info.LastWriteTimeUtc.Ticks + "|" + hash, seen;
            lock (checkedFiles) if (checkedFiles.TryGetValue(file, out seen) && seen == stamp) return true;
            if (!CheckHash(what + "/" + folder, Updater.Sha256Of(file), hash)) return false;
            lock (checkedFiles) checkedFiles[file] = stamp;
            return true;
        }

        static bool HasBase(string dir)
        {
            string file = Path.Combine(dir, BaseDll);
            Local(file);
            return File.Exists(file) && new FileInfo(file).Length > 0;
        }

        internal enum State { Unsupported, Ready, Cached, Missing }
        static string checkedExe;
        static bool supported;

        internal State Inspect()
        {
            string exe = Engines.ExeIn(Engines.PathFor(Id));
            Destination(bin);
            Local(exe);
            string key = exe + "|" + File.GetLastWriteTimeUtc(exe).Ticks + "|" + new FileInfo(exe).Length;
            if (key != checkedExe)
            {
                supported = LarpOptions.Contains(File.ReadAllBytes(exe), Encoding.ASCII.GetBytes("neural_rendering"));
                checkedExe = key;
            }
            if (!supported) return State.Unsupported;
            string dest = Path.Combine(bin, folder);
            reuseInstalled = Valid(dest, "bin");
            if (reuseInstalled && (!Native || HasBase(dest))) return State.Ready;
            if (reuseInstalled) return State.Cached;   // Only the base DLSS files need restoring.
            Destination(Cache);
            Destination(LarpVersions.Staging);
            return Valid(Path.Combine(Cache, folder), "cache") ? State.Cached : State.Missing;
        }

        // Follow only HTTPS redirects, including GitHub's hop to the release asset.
        static void Download(Stream output, CancellationToken stop, Action<int> progress)
        {
            ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072;
            Uri url = new Uri(Url);
            for (int hop = 0; hop < 6 && url.Scheme == Uri.UriSchemeHttps; hop++)
            {
                stop.ThrowIfCancellationRequested();
                var q = (HttpWebRequest)WebRequest.Create(url);
                q.AllowAutoRedirect = false;
                q.Timeout = q.ReadWriteTimeout = 20000;
                q.UserAgent = "ItsNotPasttelito-VI-launcher";
                using (stop.Register(q.Abort))
                using (var response = (HttpWebResponse)q.GetResponse())
                {
                    int status = (int)response.StatusCode;
                    if (status == 301 || status == 302 || status == 303 || status == 307 || status == 308)
                    {
                        url = new Uri(url, response.Headers["Location"]);
                        continue;
                    }
                    if (status != 200 || response.ContentLength >= 0 && response.ContentLength != Size)
                        throw new InvalidDataException(L.T("La descarga no coincide con el paquete esperado.", "The download does not match the expected package."));
                    using (var input = response.GetResponseStream()) Copy(input, output, Size, stop, progress);
                    return;
                }
            }
            throw new InvalidDataException("HTTPS");
        }

        static void Copy(Stream input, Stream output, long size, CancellationToken stop, Action<int> progress)
        {
            byte[] buffer = new byte[81920];
            int n, last = -1;
            while ((n = input.Read(buffer, 0, buffer.Length)) > 0)
            {
                stop.ThrowIfCancellationRequested();
                if (output.Position + n > size) throw new InvalidDataException();
                output.Write(buffer, 0, n);
                int percent = (int)(100 * output.Position / size);
                if (progress != null && last != percent) { progress(percent); last = percent; }
            }
            if (output.Position != size) throw new InvalidDataException(L.T("Descarga incompleta.", "Incomplete download."));
        }

        static void Extract(ZipArchive archive, string member, string dir, string expected, CancellationToken stop)
        {
            stop.ThrowIfCancellationRequested();
            ZipArchiveEntry entry = archive.GetEntry(member);
            if (entry == null || entry.Length <= 0 || entry.Length > 1L << 30) throw new InvalidDataException();
            Directory.CreateDirectory(dir);
            string file = Path.Combine(dir, Dll);
            using (var input = entry.Open())
            using (var output = new FileStream(file, FileMode.CreateNew, FileAccess.Write))
                Copy(input, output, entry.Length, stop, null);
            if (!CheckHash(member, Updater.Sha256Of(file), expected)) throw new InvalidDataException("SHA-256");
        }

        static void Fetch(string stage, CancellationToken stop, Action<int> progress)
        {
            Directory.CreateDirectory(stage);
            AppLog.Write("DLSS 5 NR: download NR-v0.10.11 (745405590 bytes)");
            using (var zip = new FileStream(Path.Combine(stage, "download.part"), FileMode.CreateNew, FileAccess.ReadWrite,
                                            FileShare.None, 81920, FileOptions.DeleteOnClose))
            {
                Download(zip, stop, progress);
                stop.ThrowIfCancellationRequested();
                zip.Position = 0;
                using (var sha = SHA256.Create())
                    if (!CheckHash("ZIP", BitConverter.ToString(sha.ComputeHash(zip)).Replace("-", "").ToLowerInvariant(), ZipHash))
                        throw new InvalidDataException("SHA-256");
                zip.Position = 0;
                using (var archive = new ZipArchive(zip, ZipArchiveMode.Read))
                {
                    Extract(archive, "OptiScaler/streamline/" + Dll, Path.Combine(stage, Dlss), Signed, stop);
                    Extract(archive, Dll, Path.Combine(stage, OpenNr), Compat, stop);
                }
            }
        }

        // Publish a complete directory, restoring the previous one if the rename fails.
        static void Publish(string from, string to, string old)
        {
            if (Directory.Exists(to)) { LarpVersions.PlainTree(to); Directory.Move(to, old); }
            try { Directory.Move(from, to); }
            catch (Exception) { if (Directory.Exists(old) && !Directory.Exists(to)) Directory.Move(old, to); throw; }
        }

        internal void Install(bool download, CancellationToken stop, Action<int> progress)
        {
            Destination(LarpVersions.Staging);
            string stage = LarpVersions.Stage();
            try
            {
                string dest = Path.Combine(bin, folder), cache = Path.Combine(stage, "cache");
                Destination(dest);
                Destination(Cache);
                bool replaceDir = !Directory.Exists(dest) || Native && !HasBase(dest);
                if (Native && replaceDir && !HasBase(Bundled))
                    throw new FileNotFoundException(L.T("Falta nvngx_dlss.dll junto al launcher. Descarga de nuevo el paquete completo de ItsNotPasttelito VI.", "nvngx_dlss.dll is missing beside the launcher. Get the whole ItsNotPasttelito VI package again."));
                if (download) Fetch(cache, stop, progress);
                stop.ThrowIfCancellationRequested();
                string source = reuseInstalled ? Path.Combine(dest, Dll) : Path.Combine(download ? cache : Cache, folder, Dll);
                Local(source);
                string ready = Path.Combine(stage, "ready");
                if (Native && replaceDir)
                {
                    // Engines.Vars stops using the bundled DLSS as soon as bin\dlss exists.
                    LarpVersions.CopyTree(Bundled, ready);
                    if (Directory.Exists(dest)) LarpVersions.CopyTree(dest, ready);
                    if (!HasBase(ready)) throw new FileNotFoundException(BaseDll);
                }
                Directory.CreateDirectory(ready);
                stop.ThrowIfCancellationRequested();
                File.Copy(source, Path.Combine(ready, Dll), true);
                if (!Valid(ready, "stage")) throw new InvalidDataException("SHA-256");
                if (!Directory.Exists(bin) || Game.AnyGameRunning())
                    throw new IOException(L.T("Comprueba la versión de Vodka y cierra el juego.", "Check the Vodka version and close the game."));
                stop.ThrowIfCancellationRequested();
                Destination(dest);
                if (download)
                {
                    Destination(Cache);
                    Directory.CreateDirectory(Path.GetDirectoryName(Cache));
                    Publish(cache, Cache, Path.Combine(stage, "previous-cache"));
                    AppLog.Write("DLSS 5 NR: engines/runtimes/dlss-nr-0.10.11 OK");
                }
                if (replaceDir) Publish(ready, dest, Path.Combine(stage, "previous-dlss"));
                else
                {
                    string target = Path.Combine(dest, Dll), file = Path.Combine(ready, Dll);
                    Local(target);
                    if (File.Exists(target)) File.Replace(file, target, null);
                    else File.Move(file, target);
                }
                AppLog.Write("DLSS 5 NR: " + (reuseInstalled ? "restored DLSS" : download ? "installed" : "from cache")
                             + " -> engines/vodka/versions/" + Engines.TagOf(Id) + "/bin/" + folder + "/" + Dll);
            }
            finally
            {
                try { LarpVersions.Clean(stage); }
                catch (Exception) { AppLog.Write("DLSS 5 NR: staging cleanup pending"); }
            }
        }
    }

    public sealed partial class Ui
    {
        readonly HashSet<int> nrAsked = new HashSet<int>();
        int nrPending = -1;
        bool nrInstalling, nrClosing;

        async void CheckNeuralRendering(Action then)
        {
            nrPending = -1;
            NeuralRendering nr = null;
            NeuralRendering.State state = NeuralRendering.State.Unsupported;
            if (!NeuralRendering.Applies(hw) || !VersionIdle()) { then(); return; }
            try
            {
                if (!NeuralRendering.Enabled())
                {
                    nrAsked.Remove(Profiles.Active);
                    if (s.Has("VodkaNrSkip")) { s.Remove("VodkaNrSkip"); SaveQuietly(); }
                }
                else
                {
                    int profile = Profiles.Active;
                    nr = new NeuralRendering(s, hw);
                    versionBusy = true;
                    try { state = await Task.Run(() => nr.Inspect()); }
                    finally { versionBusy = false; }
                    if (!w.IsVisible || profile != Profiles.Active || nr.Id != LarpVersions.Active || !VersionIdle() || overlayDialog.IsVisible) return;
                }
            }
            catch (Exception e)
            {
                AppLog.Write("DLSS 5 NR: check failed (" + e.GetType().Name + ")");
                then();
                return;
            }
            if (state == NeuralRendering.State.Cached) { InstallNr(nr, false, then); return; }
            if (state != NeuralRendering.State.Missing || s.Get("VodkaNrSkip", "0") == "1" || !nrAsked.Add(Profiles.Active))
            { then(); return; }

            Ask(L.T("¿Instalar DLSS 5 para Vodka?", "Install DLSS 5 for Vodka?"),
                L.T("Activaste Neural Rendering en F10. Necesita un escalador activo y una descarga de 745 MB desde GitHub (ShyVortex/dlss-unlocked).",
                    "You turned on Neural Rendering in F10. It needs an active upscaler and a 745 MB download from GitHub (ShyVortex/dlss-unlocked).")
                + "\n\n" + (nr.Native ? L.T("Se instalará la DLL firmada por NVIDIA.", "The DLL signed by NVIDIA will be installed.")
                                      : L.T("Tu RTX usa openNR, una DLL sin firma. Se instalará por separado.", "Your RTX uses openNR, an unsigned DLL. It will be installed separately.")),
                L.T("Descargar", "Download"), L.T("Ahora no", "Not now"),
                () => InstallNr(nr, true, then),
                () => { if (dialogCheck.IsChecked == true) { s.Set("VodkaNrSkip", "1"); SaveQuietly(); } then(); });
            dialogCheck.Content = L.T("No volver a preguntar hasta que lo reactive en F10", "Don't ask again until I turn it back on in F10");
            dialogCheck.Visibility = Visibility.Visible;
        }

        async void InstallNr(NeuralRendering nr, bool download, Action then)
        {
            if (nr.Id != LarpVersions.Active || !VersionIdle()) return;
            nrInstalling = versionBusy = true;
            larpStop = new CancellationTokenSource();
            var stop = larpStop;
            string checking = L.T("Comprobando e instalando…", "Checking and installing…");
            ShowProgress("DLSS 5 · Neural Rendering", download ? L.T("Descargando de GitHub (745 MB)…", "Downloading from GitHub (745 MB)…") : checking,
                         L.T("Se comprueba el SHA-256 de cada archivo. Puedes jugar aunque canceles.",
                             "Each file is checked against its SHA-256. You can play even if you cancel."), 0);
            Exception error = null;
            try
            {
                await Task.Run(() => nr.Install(download, stop.Token, n => w.Dispatcher.BeginInvoke(new Action(() =>
                {
                    if (larpStop != stop || stop.IsCancellationRequested) return;
                    if (n >= 100) compilePhase.Text = checking;
                    SetProgress(Math.Min(99, n));
                }))));
            }
            catch (Exception e)
            {
                if (stop.IsCancellationRequested) AppLog.Write("DLSS 5 NR: cancelled");
                else { error = e; AppLog.Write("DLSS 5 NR: install failed (" + e.GetType().Name + ")"); }
            }
            finally
            {
                nrInstalling = versionBusy = false;
                larpStop = null;
                stop.Dispose();
                HideProgress();
            }
            if (nrClosing) { w.Close(); return; }
            if (error != null)
                Message(L.T("No se pudo instalar DLSS 5", "DLSS 5 could not be installed"),
                        error.Message + L.T("\n\nPuedes jugar sin Neural Rendering.", "\n\nYou can play without Neural Rendering."), then);
            else then();
        }
    }
}
