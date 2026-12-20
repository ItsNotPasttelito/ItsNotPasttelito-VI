// ItsNotPasttelito VI - updates from the repository's GitHub releases.
// The newest release (api.github.com/repos/<repo>/releases/latest) has a zip with the program
// files (the launcher, its engine-files folder, ...). Updating: download it (checked against the SHA-256
// GitHub publishes for it), unpack it beside, put the running launcher aside (Windows lets a
// running exe be renamed), copy the new files over the program's folder, start the new launcher
// and close. Settings, saves, shaders and logs live outside the program's folder
// (%LOCALAPPDATA%\ItsNotPasttelito, larp's data, cache and logs included), so an update never touches them.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Linq;
using System.Security.Cryptography;
using System.Web.Script.Serialization;

namespace Pasttelito
{
    public sealed class Release
    {
        public string Tag = "", Name = "", Notes = "", ZipUrl = "", ZipName = "", Sha256 = "";
        public long ZipSize;
        public Version Version;
        public bool Partial;   // only its tag is known (the package is looked up when the player installs it)
    }

    public static class Updater
    {
        /// "owner/name" of the repository (BuildInfo.Repo, set when the launcher is built), or the
        /// feed PASTTELITO_UPDATE_FEED names (a file or URL with the same JSON: for testing).
        public static string Feed
        {
            get
            {
                string named = Environment.GetEnvironmentVariable("PASTTELITO_UPDATE_FEED");
                if (!string.IsNullOrEmpty(named)) return named;
                return BuildInfo.Repo.Length == 0 ? "" : "https://api.github.com/repos/" + BuildInfo.Repo + "/releases/latest";
            }
        }

        /// How often an open launcher looks for a new version (PASTTELITO_UPDATE_EVERY, in seconds: for testing).
        internal static TimeSpan Every
        {
            get
            {
                int s;
                return int.TryParse(Environment.GetEnvironmentVariable("PASTTELITO_UPDATE_EVERY"), out s) && s > 0 ? TimeSpan.FromSeconds(s) : TimeSpan.FromMinutes(12);
            }
        }

        public static Version Current { get { return Parse(BuildInfo.Version) ?? new Version(0, 0); } }

        static Version Parse(string tag)
        {
            string t = (tag ?? "").Trim().TrimStart('v', 'V');
            int dash = t.IndexOfAny(new[] { '-', '+', ' ' });
            if (dash >= 0) t = t.Substring(0, dash);
            Version v;
            if (!Version.TryParse(t, out v))
            {
                int n;
                if (int.TryParse(t, out n)) return new Version(n, 0);
                return null;
            }
            return v;
        }

        sealed class TimedClient : WebClient
        {
            protected override WebRequest GetWebRequest(Uri uri)
            {
                WebRequest request = base.GetWebRequest(uri);
                request.Timeout = 12000;
                return request;
            }
        }
        internal static WebClient Client()
        {
            // GitHub wants TLS 1.2 and a user agent.
            ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072;
            var c = new TimedClient { Encoding = System.Text.Encoding.UTF8 };
            c.Headers[HttpRequestHeader.UserAgent] = "ItsNotPasttelito-VI-launcher";
            c.Headers[HttpRequestHeader.Accept] = "application/vnd.github+json";
            return c;
        }

        /// What the notice needs. The repository's page says which release is the newest, with no limit on how often
        /// it is asked (GitHub's API allows 60 an hour for the whole connection); the API is asked only for a newer one.
        /// `known`: the newer one already found; while it is still the newest the API is not asked again.
        /// `quiet`: not asked by the player; with the page out of reach it uses the API once an hour at most.
        static DateTime lastFallback = DateTime.MinValue;
        public static Release Look(Release known, bool quiet)
        {
            if (Environment.GetEnvironmentVariable("PASTTELITO_UPDATE_FEED") != null || BuildInfo.Repo.Length == 0) return Latest();
            Release page = null;
            try { page = ByPage(); } catch (Exception) { }
            if (page == null)
            {
                if (quiet && known != null) return known;
                if (quiet && DateTime.UtcNow - lastFallback < TimeSpan.FromHours(1)) throw new WebException(L.T("GitHub no responde.", "GitHub does not answer."));
                lastFallback = DateTime.UtcNow;   // (before: a refusal counts too)
                return Latest();
            }
            if (page.Version <= Current) return page;
            if (known != null && !known.Partial && known.Version == page.Version) return known;
            try { Release r = Latest(); return r.Version >= page.Version ? r : page; }
            catch (Exception) { return page; }
        }

        static Release ByPage()
        {
            ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072;
            var q = (HttpWebRequest)WebRequest.Create("https://github.com/" + BuildInfo.Repo + "/releases/latest");
            q.Method = "HEAD"; q.AllowAutoRedirect = false; q.Timeout = 12000; q.UserAgent = "ItsNotPasttelito-VI-launcher";
            using (var a = (HttpWebResponse)q.GetResponse())
            {
                string to = a.Headers[HttpResponseHeader.Location] ?? "";
                int i = to.LastIndexOf("/releases/tag/", StringComparison.OrdinalIgnoreCase);
                return i < 0 ? null : OnlyTag(Uri.UnescapeDataString(to.Substring(i + 14)));
            }
        }

        /// A release of which only the tag is known, or null when it is no version.
        internal static Release OnlyTag(string tag)
        {
            Version v = Parse(tag);
            return v == null ? null : new Release { Tag = tag, Version = v, Partial = true };
        }

        /// The newest release, or throws with a reason to show.
        public static Release Latest()
        {
            string feed = Feed;
            if (feed.Length == 0) throw new InvalidOperationException(L.T("Esta copia del launcher no tiene repositorio de actualizaciones.", "This copy of the launcher has no update repository."));
            string json;
            using (WebClient c = Client()) json = c.DownloadString(feed);
            var js = new JavaScriptSerializer();
            var root = js.DeserializeObject(json) as Dictionary<string, object>;
            if (root == null) throw new InvalidOperationException(L.T("Respuesta de GitHub no válida.", "GitHub's answer is not valid."));
            var r = new Release();
            r.Tag = Str(root, "tag_name");
            r.Name = Str(root, "name");
            r.Notes = Str(root, "body");
            r.Version = Parse(r.Tag);
            var assets = root.ContainsKey("assets") ? root["assets"] as IEnumerable : null;
            if (assets != null)
                foreach (object o in assets)
                {
                    var a = o as Dictionary<string, object>;
                    if (a == null) continue;
                    string name = Str(a, "name");
                    if (name != "ItsNotPasttelito-VI-" + r.Tag.TrimStart('v', 'V') + ".zip") continue;
                    Release asset = ReadAsset(a);
                    r.ZipName = asset.ZipName;
                    r.ZipUrl = asset.ZipUrl;
                    r.ZipSize = asset.ZipSize;
                    r.Sha256 = asset.Sha256;
                    break;
                }
            if (r.Version == null) throw new InvalidOperationException(L.T("La última versión publicada no tiene un número de versión válido: ", "The newest release has no valid version number: ") + r.Tag);
            return r;
        }

        internal static Release ReadAsset(Dictionary<string, object> a)
        {
            string digest = Str(a, "digest");
            long size;
            long.TryParse(Str(a, "size"), out size);
            return new Release { ZipName = Str(a, "name"), ZipUrl = Str(a, "browser_download_url"), ZipSize = size,
                Sha256 = digest.StartsWith("sha256:", StringComparison.OrdinalIgnoreCase) ? digest.Substring(7).ToLowerInvariant() : "" };
        }

        internal static string Str(Dictionary<string, object> d, string k)
        {
            object v;
            return d.TryGetValue(k, out v) && v != null ? Convert.ToString(v, System.Globalization.CultureInfo.InvariantCulture) : "";
        }

        public static string UpdateDir { get { return Path.Combine(Settings.Home, "update"); } }

        /// Starts the download; `progress` gets 0..1, `done` the zip's path or the error.
        public static WebClient Download(Release r, Action<double> progress, Action<string, Exception> done)
        {
            if (r.ZipUrl.Length == 0) throw new InvalidOperationException(L.T("La versión nueva no trae el paquete del launcher (.zip).", "The new release has no launcher package (.zip)."));
            if (Directory.Exists(UpdateDir)) Directory.Delete(UpdateDir, true);
            Directory.CreateDirectory(UpdateDir);
            string zip = Path.Combine(UpdateDir, "update.zip");
            WebClient c = Client();
            c.Headers.Remove(HttpRequestHeader.Accept);
            c.DownloadProgressChanged += (o, e) =>
            {
                long total = e.TotalBytesToReceive > 0 ? e.TotalBytesToReceive : r.ZipSize;
                if (total > 0) progress(Math.Min(1.0, e.BytesReceived / (double)total));
            };
            c.DownloadFileCompleted += (o, e) =>
            {
                c.Dispose();
                if (e.Cancelled) { done(null, new OperationCanceledException()); return; }
                if (e.Error != null) { done(null, e.Error); return; }
                done(zip, null);
            };
            c.DownloadFileAsync(new Uri(r.ZipUrl), zip);
            return c;
        }

        internal static string Sha256Of(string path)
        {
            using (var sha = SHA256.Create())
            using (var f = File.OpenRead(path))
                return BitConverter.ToString(sha.ComputeHash(f)).Replace("-", "").ToLowerInvariant();
        }

        /// Checks and unpacks the zip, puts the files in the program's folder and starts the new
        /// launcher. Returns when the caller should close; throws (nothing changed) on a problem.
        public static void Install(Release r, string zip)
        {
            if (r.Sha256.Length != 64 || Sha256Of(zip) != r.Sha256)
                throw new InvalidOperationException(L.T("El archivo descargado no coincide con el que publicó GitHub (SHA-256). No se instaló nada.",
                                                        "The download does not match what GitHub published (SHA-256). Nothing was installed."));
            string unpacked = Path.Combine(UpdateDir, "new");
            string unpackedFull = Path.GetFullPath(unpacked) + Path.DirectorySeparatorChar;
            using (ZipArchive a = ZipFile.OpenRead(zip))
            {
                foreach (ZipArchiveEntry e in a.Entries)
                {
                    string to = Path.GetFullPath(Path.Combine(unpacked, e.FullName));
                    if (!to.StartsWith(unpackedFull, StringComparison.OrdinalIgnoreCase)) throw new InvalidOperationException("zip: " + e.FullName);
                    if (e.FullName.EndsWith("/") || e.FullName.EndsWith("\\")) { Directory.CreateDirectory(to); continue; }
                    Directory.CreateDirectory(Path.GetDirectoryName(to));
                    e.ExtractToFile(to, true);
                }
            }
            // The package's files may sit in one folder inside the zip.
            string top = unpacked;
            const string exeName = "ItsNotPasttelito VI.exe";
            if (!File.Exists(Path.Combine(top, exeName)))
            {
                string[] dirs = Directory.GetDirectories(unpacked);
                if (dirs.Length == 1 && File.Exists(Path.Combine(dirs[0], exeName))) top = dirs[0];
                else throw new InvalidOperationException(L.T("El paquete no tiene \"" + exeName + "\".", "The package has no \"" + exeName + "\"."));
            }

            string here = Game.LauncherDir;
            string self = Process.GetCurrentProcess().MainModule.FileName;
            // Can we write there? (A launcher put under Program Files cannot update itself.)
            string probe = Path.Combine(here, ".write-test");
            try { File.WriteAllText(probe, ""); File.Delete(probe); }
            catch (Exception)
            {
                throw new InvalidOperationException(L.T("No se puede escribir en la carpeta del launcher (" + here + "). Muévelo a otra carpeta (por ejemplo Documentos) y vuelve a intentarlo.",
                                                        "The launcher's folder cannot be written (" + here + "). Move it elsewhere (Documents, say) and try again."));
            }

            // Files in use get set aside first (.old, deleted at the next start); then the new ones go in.
            var placed = new List<KeyValuePair<string, string>>(); // (target, its .old)
            string part = null;
            File.WriteAllText(KeepMods, "");
            if (File.Exists(AsideList)) File.Delete(AsideList); // an older update's
            try
            {
                foreach (string from in Directory.GetFiles(top, "*", SearchOption.AllDirectories))
                {
                    string rel = from.Substring(top.Length).TrimStart('\\', '/');
                    if (IsModPath(rel)) continue;
                    string to = Path.Combine(here, rel);
                    Directory.CreateDirectory(Path.GetDirectoryName(to));
                    // (Whole beside it first: cut short here, what was there still works.)
                    File.Copy(from, part = to + Part, true);
                    if (File.Exists(to))
                    {
                        string old = to + ".old";
                        if (File.Exists(old)) File.Delete(old);
                        File.Move(to, old);
                        placed.Add(new KeyValuePair<string, string>(to, old));
                    }
                    else placed.Add(new KeyValuePair<string, string>(to, null));
                    File.Move(part, to);
                }
            }
            catch (Exception)
            {
                try { if (part != null) File.Delete(part); } catch (Exception) { }
                // Put back what was there: the launcher stays as it was.
                for (int i = placed.Count - 1; i >= 0; i--)
                {
                    try
                    {
                        if (File.Exists(placed[i].Key)) File.Delete(placed[i].Key);
                        if (placed[i].Value != null) File.Move(placed[i].Value, placed[i].Key);
                    }
                    catch (Exception) { }
                }
                throw;
            }
            // The files set aside, so the next start removes exactly those (nothing else of the folder).
            var aside = new List<string>();
            foreach (var p in placed) if (p.Value != null) aside.Add(p.Value);
            try { File.WriteAllLines(AsideList, aside.ToArray()); } catch (Exception) { }
            Process.Start(new ProcessStartInfo(Path.Combine(here, exeName), "--updated") { UseShellExecute = false, WorkingDirectory = here });
        }

        internal static bool IsModPath(string relative)
        {
            return relative.Split('\\', '/').Any(part => part.Equals("mods", StringComparison.OrdinalIgnoreCase));
        }

        const string Part = ".pasttelito-new";   // a file of the update, until it is whole

        static string AsideList { get { return Path.Combine(Settings.Home, "update-aside.txt"); } }

        /// An update cut short (a power cut): the new .exe goes in first and the list is written last, so this is the new
        /// launcher, over a half-updated folder, with no whole list. Its checked package is still unpacked: the same
        /// pass is finished. Files go in one by one in the same order, so all before the cut are the package's.
        static void FinishCut()
        {
            string unpacked = Path.Combine(UpdateDir, "new"), here = Game.LauncherDir;
            const string exeName = "ItsNotPasttelito VI.exe";
            if (!Directory.Exists(unpacked)) return;
            string top = File.Exists(Path.Combine(unpacked, exeName)) ? unpacked :
                Directory.GetDirectories(unpacked).FirstOrDefault(d => File.Exists(Path.Combine(d, exeName)));
            string exe = Path.Combine(here, exeName);
            if (top == null || !File.Exists(exe) || Sha256Of(exe) != Sha256Of(Path.Combine(top, exeName))) return;
            if (File.Exists(AsideList))
            {
                // Whole only if it has every .old beside a file of the package.
                var listed = new HashSet<string>(File.ReadAllLines(AsideList), StringComparer.OrdinalIgnoreCase);
                if (Directory.GetFiles(top, "*", SearchOption.AllDirectories)
                    .Select(f => Path.Combine(here, f.Substring(top.Length).TrimStart('\\', '/')) + ".old")
                    .All(old => listed.Contains(old) || !File.Exists(old))) return;
            }
            if (Game.AnyGameRunning()) throw new IOException(L.T("Cierra el juego primero.", "Close the game first."));
            var aside = new List<string>();
            bool cut = false;
            foreach (string from in Directory.GetFiles(top, "*", SearchOption.AllDirectories))
            {
                string rel = from.Substring(top.Length).TrimStart('\\', '/');
                if (IsModPath(rel) && File.Exists(KeepMods)) continue;
                string to = Path.Combine(here, rel), old = to + ".old";
                if (!File.Exists(to) || Sha256Of(to) != Sha256Of(from))
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(to));
                    // Where it stopped: the player's copy is already the .old, and what is there is a part of the new one.
                    if (!cut && File.Exists(old)) { if (File.Exists(to)) File.Delete(to); }
                    else if (File.Exists(to))
                    {
                        if (File.Exists(old)) File.Delete(old);
                        File.Move(to, old);
                    }
                    if (File.Exists(to + Part)) File.Delete(to + Part);
                    File.Copy(from, to, false);
                    cut = true;
                }
                if (File.Exists(old)) aside.Add(old);
            }
            File.WriteAllLines(AsideList, aside.ToArray());
            AppLog.Write(L.T("Se terminó una actualización que se había cortado.", "Finished an update that had been cut short."));
        }

        /// Beside the unpacked package: its update leaves the mods to MenuUpdate (1.0.14 and earlier put them in too).
        static string KeepMods { get { return Path.Combine(UpdateDir, "keep-mods"); } }

        /// At start: the files the last update set aside (and only those), and its download.
        public static void CleanUp()
        {
            try
            {
                FinishCut();
                if (File.Exists(AsideList))
                {
                    if (Game.AnyGameRunning()) return;
                    PreserveOldMods(File.ReadAllLines(AsideList));
                    var left = new List<string>();
                    foreach (string f in File.ReadAllLines(AsideList))
                    {
                        if (!f.EndsWith(".old", StringComparison.OrdinalIgnoreCase)) continue;
                        // Only what an update of ours set aside: in the launcher's folder, nowhere else.
                        if (!Game.IsInside(f, Game.LauncherDir)) continue;
                        if (IsModPath(Path.GetFullPath(f).Substring(Game.LauncherDir.Length))) continue;
                        try { if (File.Exists(f)) File.Delete(f); }
                        catch (Exception) { left.Add(f); } // still in use: next time
                    }
                    if (left.Count == 0) File.Delete(AsideList); else File.WriteAllLines(AsideList, left.ToArray());
                }
                if (Directory.Exists(UpdateDir)) Directory.Delete(UpdateDir, true);
            }
            catch (Exception e) { AppLog.Write(e.Message); }
            PruneShaderReplace();
        }

        /// An update puts the new files over the old ones and deletes none, but larp uses every file in
        /// bin\shader-replace (shader_replace.rs): a replacement larp 1.1.12 had and 1.3.0 dropped would
        /// still be used. Only those four, by name and by their SHA-256 in larp 1.1.12's official package.
        static readonly string[][] DroppedReplacements =
        {
            new[] { "0aa7934094794dbf.compute.dxil", "2b648af97334ef7a3784544820bb995d4343f3eaa5eb07496dffe0271a6f025c" },
            new[] { "6871d6e4b3ac9a10.compute.interface", "1236a3850212853a9c51654088a3550a3f39490739e5000df7650e454bab15d0" },
            new[] { "926c46bab3b86bd6.compute.interface", "1236a3850212853a9c51654088a3550a3f39490739e5000df7650e454bab15d0" },
            new[] { @"heap-2097152\0aa7934094794dbf.compute.dxil", "ca5af60a68dada2c7949c11635910922b377fcad90008aa6f581e6dd9e0a1418" },
        };
        static void PruneShaderReplace()
        {
            try
            {
                string dir = Path.Combine(LarpVersions.Bundled, @"bin\shader-replace");
                if (!ShaderImport.AtLeastSince(Game.LarpVersionIn(LarpVersions.Bundled)) || !Directory.Exists(dir)) return;
                foreach (string[] d in DroppedReplacements)
                {
                    try
                    {
                        string f = Path.Combine(dir, d[0]);
                        if (!File.Exists(f) || (File.GetAttributes(f) & FileAttributes.ReparsePoint) != 0
                            || (File.GetAttributes(Path.GetDirectoryName(f)) & FileAttributes.ReparsePoint) != 0) continue;
                        string h;
                        using (var sha = SHA256.Create()) using (var s = File.OpenRead(f))
                            h = BitConverter.ToString(sha.ComputeHash(s)).Replace("-", "").ToLowerInvariant();
                        if (h == d[1]) File.Delete(f);
                    }
                    catch (Exception) { } // in use (larp running): next start
                }
            }
            catch (Exception) { }
        }

        // The 1.0.14 updater may already have displaced player files before this process starts.
        internal static void PreserveOldMods(IEnumerable<string> aside)
        {
            string dir = LarpVersions.Bundled, mods = Path.Combine(dir, "mods");
            if (Game.AnyGameRunning() || !Directory.Exists(mods)) return;
            ChangeSet.Run(dir, changes =>
            {
                foreach (string old in aside)
                {
                    if (!old.EndsWith(".old", StringComparison.OrdinalIgnoreCase) ||
                        !Game.IsInside(old, mods) || !File.Exists(old)) continue;
                    string path = Path.GetFullPath(old.Substring(0, old.Length - 4));
                    string key = path.Substring(mods.Length + 1);
                    string hash = ModFiles.Hash(old);
                    if (key.Equals(@"plugins\Kerosene\locations.txt", StringComparison.OrdinalIgnoreCase) ||
                        (key.EndsWith(".ini", StringComparison.OrdinalIgnoreCase) && !Kerosene.Factory(key)) || !File.Exists(path))
                    {
                        if (File.Exists(path)) changes.Stash(path, ModFiles.Hash(path));
                        changes.Move(old, path, hash);
                    }
                    else changes.Stash(old, hash);
                }
                var menu = new ModFiles(mods, ModFiles.Menu);
                LegacyMods.Reconcile(changes, mods, "ViceHook.dll", menu);
                LegacyMods.Reconcile(changes, mods, ModFiles.Asi, menu);
            });
        }
    }
}
