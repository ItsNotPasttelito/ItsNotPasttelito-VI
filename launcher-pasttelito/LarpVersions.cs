using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;

namespace Pasttelito
{
    internal static class LarpVersions
    {
        internal static Settings Config;
        /// The larp that came beside the launcher up to 1.0.15 (id "bundled"): kept by those who update. Since 1.0.16 none comes:
        /// with no bin\larp.exe there, "bundled" means that no engine has been chosen yet (Game.HasLarp is false).
        internal static string Bundled { get { return Path.Combine(Game.LauncherDir, "larp"); } }
        internal const string Tested = "";        // the larp played with this launcher before it was published ("": none yet of the new source)
        /// What the engines need and may not bring (Vodka): bin\dlss, bin\fsr, bin\D3D12 and the C++ runtime; and menu\ (FreshMods).
        internal static string Support
        {
            get
            {
                string dir = Path.Combine(Game.LauncherDir, "engine-files");
                return Directory.Exists(Path.Combine(dir, "bin")) ? dir : Bundled;
            }
        }
        /// The menus as they come, copied into each new engine. (In a folder not called "mods": the updater up to 1.0.15 skips any of that name.)
        internal static string FreshMods
        {
            get
            {
                string menu = Path.Combine(Game.LauncherDir, "engine-files", "menu");
                return Directory.Exists(menu) ? menu : Path.Combine(Support, "mods");
            }
        }
        internal static string Library { get { return Path.Combine(Settings.Home, "larp-versions"); } }
        internal static string Staging { get { return Path.Combine(Library, ".staging"); } }
        const string Releases = "https://api.github.com/repos/larp-more-better/larp-more-better/releases";
        const string Tags = "https://api.github.com/repos/larp-more-better/larp-more-better/tags";
        const string TagPattern = @"[vV]?[0-9]+(?:\.[0-9]+)+(?:[-+][0-9A-Za-z.-]+)?";
        internal static bool HasExe(string dir) { return !string.IsNullOrEmpty(dir) && File.Exists(Engines.ExeIn(dir)); }
        internal static string PathFor(string id)
        {
            if (id == "bundled") return Bundled;
            if (Engines.IsId(id)) return Engines.PathFor(id);
            if (Regex.IsMatch(id, "^dl:" + TagPattern + "-(amd|nvidia)$")) return Path.Combine(Library, id.Substring(3));
            if (Regex.IsMatch(id, @"^custom:\d+$")) return Config.Get("LarpCustom." + id.Substring(7), "");
            return "";
        }
        const string Receipt = ".pasttelito-version";
        internal static bool Installed(string id)
        {
            if (Engines.IsId(id)) return Engines.Installed(id);
            string dir = PathFor(id);
            if (!HasExe(dir)) return false;
            if (!id.StartsWith("dl:")) return true;
            try
            {
                PlainPath(dir);
                string receipt = Path.Combine(dir, Receipt);
                return File.Exists(receipt) && new FileInfo(receipt).Length < 256 && File.ReadAllText(receipt) == id;
            }
            catch (IOException) { return false; }
            catch (UnauthorizedAccessException) { return false; }
        }
        internal static string Requested { get { return Config == null ? "bundled" : Config.Get("LarpActive", "bundled"); } }
        internal static string Active { get { string id = Requested; return id == "bundled" || Installed(id) ? id : "bundled"; } }
        internal static string Source
        {
            get
            {
                string id = Active;
                return id == "bundled" ? (Installed(id) ? L.T("incluida", "included") : L.T("ninguna", "none")) : id.StartsWith("dl:") || Engines.IsId(id) ? L.T("descargada", "downloaded") : L.T("personalizada", "custom");
            }
        }
        internal static IEnumerable<string> Local()
        {
            if (Installed("bundled")) yield return "bundled";
            if (Directory.Exists(Library))
                foreach (string dir in Directory.GetDirectories(Library))
                {
                    string id = "dl:" + Path.GetFileName(dir);
                    if (Installed(id)) yield return id;
                }
            foreach (string key in Config.Keys)
                if (Regex.IsMatch(key, @"^LarpCustom\.\d+$")) yield return "custom:" + key.Substring(11);
        }
        internal sealed class Entry
        {
            internal string Tag;
            internal bool Preview;
            internal bool TagOnly;     // a tag with no release: nothing to download (only GitHub's source archive)
            internal bool Unchecked;   // a tag not asked yet (GitHub's hourly limit) or whose question failed (Error)
            internal string Error;
            internal string Notes, Url;   // the release's text (GitHub markdown) and page
            internal DateTime Published;
            internal Dictionary<string, Release> Assets = new Dictionary<string, Release>(StringComparer.Ordinal);
            internal Release Asset(string variant)
            {
                // larp named its packages differently over time: larp-v1.1.12-windows-nvidia-FULL.zip,
                // larp-v1.3.0-windows-FULL.zip, larp-v1.2.4-amd-windows-amd-FULL.zip, larp-v1.1.12.2-windows-amd-FULL.zip...
                // The Windows FULL one for the card: "amd" in its name for AMD, neither AMD, Arc nor Linux for NVIDIA.
                if ((variant != "amd" && variant != "nvidia") || !Regex.IsMatch(Tag, "^" + TagPattern + "$")) return null;
                foreach (var kv in Assets.OrderBy(a => a.Key, StringComparer.Ordinal))
                {
                    string n = kv.Key.ToLowerInvariant();
                    // larp-more-better: one package, whatever the card (larp-more-better-v0.6.3-universal.zip, LarpMoreBetter-0.7.0-experimental.zip).
                    if (Regex.IsMatch(n, @"^larp-?more-?better-v?[0-9].*\.zip$") && !Regex.IsMatch(n, "source|src|symbols|linux|proton|arm64")) return kv.Value;
                    if (!n.StartsWith("larp-") || !n.EndsWith("-full.zip") || !n.Contains("windows") || n.Contains("linux") || n.Contains("proton") || n.Contains("arc")) continue;
                    bool amd = Regex.IsMatch(n, @"(^|-)amd(-|.|$)");
                    if (amd == (variant == "amd")) return kv.Value;
                }
                return null;
            }
        }
        internal static Entry Parse(Dictionary<string, object> obj)
        {
            if (obj == null || object.Equals(obj["draft"], true)) return null;
            var entry = new Entry { Tag = Updater.Str(obj, "tag_name"), Preview = object.Equals(obj["prerelease"], true) };
            if (entry.Tag.Length == 0) return null;
            entry.Notes = Updater.Str(obj, "body");
            entry.Url = Updater.Str(obj, "html_url");
            DateTime when;
            if (DateTime.TryParse(Updater.Str(obj, "published_at"), System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.AdjustToUniversal | System.Globalization.DateTimeStyles.AssumeUniversal, out when))
                entry.Published = DateTime.SpecifyKind(when, DateTimeKind.Utc);
            foreach (Dictionary<string, object> asset in (object[])obj["assets"])
            {
                Release r = Updater.ReadAsset(asset);
                entry.Assets[r.ZipName] = r;
            }
            return entry;
        }
        internal static object Json(string url)
        {
            using (var c = Updater.Client())
                return new JavaScriptSerializer { MaxJsonLength = 16000000 }.DeserializeObject(c.DownloadString(url));
        }

        // ---- GitHub, asked sparingly -----------------------------------------------------------------------
        // Without an account GitHub answers 60 questions an hour per IP (shared with the launcher's own update
        // and mod menu checks). Every answer is kept on disk with its ETag: a copy still fresh is used as is, an
        // older one is asked again with If-None-Match, and a "not modified" (304) does not count against the 60.

        /// GitHub said no more questions until Reset (local time).
        /// GitHub answered 451: it took the repository's page down (a legal claim). What was kept of it is not offered: nothing can be downloaded.
        internal sealed class Blocked : Exception
        {
            internal Blocked() : base(L.T("GitHub ha bloqueado la página de este motor por una reclamación legal (HTTP 451), así que no se puede descargar. No es un problema de tu conexión. Elige otro motor; las versiones que ya tengas en tu PC siguen en la lista.",
                                          "GitHub has blocked this engine's page over a legal claim (HTTP 451), so it cannot be downloaded. It is not your connection. Choose another engine; the versions already on your PC are still in the list.")) { }
        }
        internal sealed class RateLimited : Exception
        {
            internal readonly DateTime Reset;
            internal RateLimited(DateTime reset)
                : base(string.Format(L.T("GitHub permite 60 consultas por hora sin cuenta y ya se han usado. Vuelve a intentarlo después de las {0:HH:mm}.",
                                         "GitHub allows 60 queries an hour without an account and they are used up. Try again after {0:HH:mm}."), reset))
            { Reset = reset; }
        }

        static readonly object cacheLock = new object();
        static Dictionary<string, object> cache;
        static int remaining = -1;            // GitHub's X-RateLimit-Remaining of the last answer (-1: none yet)
        static DateTime resetAt = DateTime.MinValue;
        const int Reserve = 8;                // left for the launcher's start-up checks
        static string CacheFile { get { return Path.Combine(Settings.Home, "larp-releases-cache.json"); } }
        internal static int RateRemaining { get { return remaining; } }
        internal static DateTime RateReset { get { return resetAt; } }

        static Dictionary<string, object> Cache()
        {
            if (cache != null) return cache;
            try
            {
                if (File.Exists(CacheFile) && new FileInfo(CacheFile).Length < 32000000)
                    cache = new JavaScriptSerializer { MaxJsonLength = 32000000 }.DeserializeObject(File.ReadAllText(CacheFile)) as Dictionary<string, object>;
            }
            catch (Exception) { cache = null; }   // a damaged copy: asked again
            return cache ?? (cache = new Dictionary<string, object>(StringComparer.Ordinal));
        }

        internal static void SaveCache()
        {
            lock (cacheLock)
            {
                if (cache == null) return;
                try
                {
                    Directory.CreateDirectory(Settings.Home);
                    string tmp = CacheFile + ".tmp";
                    File.WriteAllText(tmp, new JavaScriptSerializer { MaxJsonLength = 32000000 }.Serialize(cache));
                    if (File.Exists(CacheFile)) File.Replace(tmp, CacheFile, null); else File.Move(tmp, CacheFile);
                }
                catch (Exception) { }   // only a cache: next time it is asked again
            }
        }

        static DateTime When(Dictionary<string, object> row)
        {
            DateTime at;
            return row != null && DateTime.TryParse(Updater.Str(row, "at"), System.Globalization.CultureInfo.InvariantCulture,
                                                    System.Globalization.DateTimeStyles.RoundtripKind, out at) ? at.ToUniversalTime() : DateTime.MinValue;
        }

        static Dictionary<string, object> Cached(string url)
        {
            lock (cacheLock) { object o; return Cache().TryGetValue(url, out o) ? o as Dictionary<string, object> : null; }
        }

        /// Kept: an answer (200) for `found`, a "there is none" (404) for `missing`.
        static bool Fresh(Dictionary<string, object> row, TimeSpan found, TimeSpan missing)
        {
            return row != null && DateTime.UtcNow - When(row) < (Updater.Str(row, "status") == "404" ? missing : found);
        }

        /// GitHub's answer to url (the kept one while fresh): the body, or null when it is not there (404).
        internal static string Get(string url, TimeSpan found, TimeSpan missing)
        {
            Dictionary<string, object> row = Cached(url);
            if (Fresh(row, found, missing)) return Updater.Str(row, "status") == "404" ? null : Updater.Str(row, "body");
            try { return Ask(url, row); }
            catch (Exception e)
            {
                // GitHub's limit reached or no connection: the copy kept, however old, is better than nothing.
                if (row == null || !(e is RateLimited || e is WebException || e is IOException)) throw;
                return Updater.Str(row, "status") == "404" ? null : Updater.Str(row, "body");
            }
        }

        /// GitHub's limit was met during the current search (until that time), or MinValue.
        static DateTime limitedUntil = DateTime.MinValue;

        static RateLimited Limited(DateTime until)
        {
            limitedUntil = until;
            return new RateLimited(until);
        }

        /// For tests only: PASTTELITO_GH_FAKE=<folder> answers every GitHub question from files there, named
        /// after the URL without "https://" (anything not a letter, digit, '.' or '-' as '_'): <name> is a 200
        /// with that body, <name>.403 GitHub's limit, no file a 404. Downloads (Fetch) are never faked.
        static string Fake(string url, out bool limited)
        {
            limited = false;
            string dir = Environment.GetEnvironmentVariable("PASTTELITO_GH_FAKE");
            if (string.IsNullOrEmpty(dir)) return null;
            string name = Path.Combine(dir, Regex.Replace(url.Replace("https://", ""), "[^A-Za-z0-9.-]+", "_"));
            if (File.Exists(name + ".403")) { limited = true; return null; }
            return File.Exists(name) ? File.ReadAllText(name) : "";
        }

        static string Ask(string url, Dictionary<string, object> row)
        {
            bool fakeLimited;
            string fake = Fake(url, out fakeLimited);
            if (fakeLimited) { remaining = 0; resetAt = DateTime.Now.AddMinutes(25); throw Limited(resetAt); }
            if (fake != null)
            {
                var faked = new Dictionary<string, object> { { "at", DateTime.UtcNow.ToString("o") }, { "status", fake.Length > 0 ? "200" : "404" }, { "etag", "" }, { "body", fake } };
                lock (cacheLock) Cache()[url] = faked;
                return fake.Length > 0 ? fake : null;
            }
            ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072;
            if (ServicePointManager.DefaultConnectionLimit < 8) ServicePointManager.DefaultConnectionLimit = 8;
            var request = (HttpWebRequest)WebRequest.Create(url);
            request.UserAgent = "ItsNotPasttelito-VI-launcher";
            bool api = url.StartsWith("https://api.github.com/", StringComparison.Ordinal);
            request.Accept = api ? "application/vnd.github+json" : "text/html";
            request.Timeout = request.ReadWriteTimeout = 10000;
            string etag = row != null && Updater.Str(row, "status") == "200" ? Updater.Str(row, "etag") : "";
            if (etag.Length > 0) request.Headers[HttpRequestHeader.IfNoneMatch] = etag;
            HttpWebResponse response;
            try { response = (HttpWebResponse)request.GetResponse(); }
            catch (WebException e)
            {
                response = e.Response as HttpWebResponse;
                if (response == null) throw;
            }
            string body = null;
            int status;
            using (response)
            {
                status = (int)response.StatusCode;
                int left;
                long reset;
                if (api && int.TryParse(response.Headers["X-RateLimit-Remaining"], out left)) remaining = left;
                if (api && long.TryParse(response.Headers["X-RateLimit-Reset"], out reset))
                    resetAt = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddSeconds(reset).ToLocalTime();
                if (status == 304 && row != null)
                {
                    lock (cacheLock) row["at"] = DateTime.UtcNow.ToString("o");
                    return Updater.Str(row, "body");
                }
                if (status == 429 || (status == 403 && api && (remaining == 0 || response.Headers["Retry-After"] != null)))
                {
                    int wait;
                    DateTime until = !api && int.TryParse(response.Headers["Retry-After"], out wait) ? DateTime.Now.AddSeconds(wait)
                                   : resetAt > DateTime.Now ? resetAt : DateTime.Now.AddMinutes(1);
                    throw Limited(until);
                }
                if (status == 200)
                    using (var reader = new StreamReader(response.GetResponseStream(), System.Text.Encoding.UTF8))
                        body = reader.ReadToEnd();
                else if (status == 451) throw new Blocked();
                else if (status != 404)
                    throw new WebException(string.Format(L.T("GitHub respondió HTTP {0} ({1}).", "GitHub answered HTTP {0} ({1})."), status, response.StatusDescription));
                etag = response.Headers["ETag"] ?? "";
            }
            var fresh = new Dictionary<string, object> { { "at", DateTime.UtcNow.ToString("o") }, { "status", status.ToString() }, { "etag", etag }, { "body", body ?? "" } };
            lock (cacheLock) Cache()[url] = fresh;
            return body;
        }

        internal static object Read(string body) { return new JavaScriptSerializer { MaxJsonLength = 16000000 }.DeserializeObject(body); }

        /// The newest stable release (GitHub's "latest"), or null when larp has none.
        /// (`now` false: GitHub's answer of the last 20 minutes will do.)
        internal static Entry Latest(bool now = true)
        {
            string body = Get(Releases + "/latest", now ? TimeSpan.Zero : TimeSpan.FromMinutes(20), TimeSpan.FromMinutes(30));
            SaveCache();
            return body == null ? null : Parse((Dictionary<string, object>)Read(body));
        }

        /// What the last Catalogue() found (for the message under "Find releases").
        internal sealed class Summary
        {
            internal int Listed, FromTags, TagOnly, Pending;
            internal bool ListEmpty;              // GitHub's list of releases came back empty: built from the tags
            internal DateTime At, LimitedUntil;   // LimitedUntil: GitHub's limit met (what was kept is shown), else MinValue
        }
        internal static Summary Last = new Summary();

        /// A larp version's tag: v1.2.4, v1.2.4-amd, v1.1.12-amd.2, v1.3.1-rc.3, v1.3.1-amd-rc.3... Never the other
        /// tags of the repository (v2026.12.05-enhanced-v5, -ps-dualsense, -linux, -arc, -stock-original...).
        internal static bool VersionTag(string tag)
        {
            return Regex.IsMatch(tag ?? "", @"^v\d{1,2}\.\d+\.\d+(-(amd|nvidia)(\.\d+)?|-(rc|beta|alpha)\.\d+|-experimental(\.\d+)?)*$");
        }

        /// A test build by its name (rc/beta/alpha, and larp's own AMD/NVIDIA builds, published as [Test]).
        static bool PreviewTag(string tag) { return tag.Contains("-"); }

        /// A tag that may hold a package for the card: for NVIDIA not the "-amd" ones (larp publishes AMD
        /// builds under their own tags, or both in one release since 1.3.0).
        internal static bool Relevant(string tag, string variant)
        {
            return variant != "nvidia" || !Regex.IsMatch(tag ?? "", @"(^|[-.])amd([-.0-9]|$)", RegexOptions.IgnoreCase);
        }

        /// The release of one tag (asked by its name, which works even when GitHub's list of releases comes
        /// back empty). A tag without a release: TagOnly. Not asked (GitHub's limit) or failed: Unchecked.
        internal static Entry LookupTag(string tag, bool budget)
        {
            string url = Releases + "/tags/" + Uri.EscapeDataString(tag);
            TimeSpan found = TimeSpan.FromHours(24), missing = TimeSpan.FromHours(6);
            string limit = string.Format(L.T("Límite de consultas de GitHub alcanzado: se puede comprobar después de las {0:HH:mm}.", "GitHub's query limit reached: it can be checked after {0:HH:mm}."),
                                         resetAt > DateTime.Now ? resetAt : DateTime.Now.AddMinutes(5));
            if (budget && !Fresh(Cached(url), found, missing) && remaining >= 0 && remaining <= Reserve)
                return new Entry { Tag = tag, Unchecked = true, Error = limit };
            try
            {
                string body = Get(url, found, missing);
                Entry e = body == null ? null : Parse((Dictionary<string, object>)Read(body));
                return e != null && e.Tag == tag ? e : new Entry { Tag = tag, TagOnly = true };
            }
            catch (RateLimited r)
            {
                return new Entry { Tag = tag, Unchecked = true,
                    Error = string.Format(L.T("Límite de consultas de GitHub alcanzado: se puede comprobar después de las {0:HH:mm}.", "GitHub's query limit reached: it can be checked after {0:HH:mm}."), r.Reset) };
            }
            catch (Exception err) { return new Entry { Tag = tag, Unchecked = true, Error = L.T("No se pudo comprobar: ", "It could not be checked: ") + err.Message }; }
        }

        static Version Order(string tag) { return Numeric(tag) ?? new Version(0, 0); }

        const string Site = "https://github.com/larp-more-better/larp-more-better/releases";
        const int PagesPerSearch = 40;   // release pages asked per search (github.com, not the API's 60 an hour)

        /// A tag's release as github.com shows it (its "assets" part): the packages' names, links and sizes,
        /// without the API (whose 60 an hour stay for the rest). No SHA-256 here: Resolve asks the API for it
        /// when that version is downloaded. A page with no larp package (only GitHub's source archives): TagOnly.
        static Entry FromPage(string tag)
        {
            string body = Get(Site + "/expanded_assets/" + Uri.EscapeDataString(tag), TimeSpan.FromHours(24), TimeSpan.FromHours(6));
            var e = new Entry { Tag = tag, Preview = PreviewTag(tag), Url = Site + "/tag/" + Uri.EscapeDataString(tag), Notes = "" };
            if (body == null) { e.TagOnly = true; return e; }
            var links = Regex.Matches(body, "href=\"/larp-more-better/larp-more-better/releases/download/([^/\"]+)/([^\"/]+)\"");
            for (int i = 0; i < links.Count; i++)
            {
                Match m = links[i];
                if (System.Net.WebUtility.HtmlDecode(m.Groups[1].Value) != tag) continue;
                string name = Uri.UnescapeDataString(System.Net.WebUtility.HtmlDecode(m.Groups[2].Value));
                if (e.Assets.ContainsKey(name) || name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0) continue;
                // The size shown after the link (before the next one): "128 MB".
                int end = i + 1 < links.Count ? links[i + 1].Index : body.Length;
                Match size = Regex.Match(body.Substring(m.Index, end - m.Index), @">\s*([0-9]+(?:\.[0-9]+)?)\s*(KB|MB|GB)\s*<");
                long bytes = 0;
                if (size.Success)
                {
                    double n = double.Parse(size.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture);
                    bytes = (long)(n * (size.Groups[2].Value == "GB" ? 1073741824.0 : size.Groups[2].Value == "MB" ? 1048576.0 : 1024.0));
                }
                e.Assets[name] = new Release { ZipName = name, ZipSize = bytes, Sha256 = "",
                                               ZipUrl = Site + "/download/" + Uri.EscapeDataString(tag) + "/" + Uri.EscapeDataString(name) };
            }
            if (!e.Assets.Keys.Any(n => n.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))) e.TagOnly = true;
            return e;
        }

        /// The full release (exact size and SHA-256) of an entry built from the tags, from the API, before downloading
        /// it. Never installed without its SHA-256: when GitHub cannot be asked, it says why.
        internal static Entry Resolve(Entry e, string variant)
        {
            Release asset = e.Asset(variant);
            if (asset == null || Regex.IsMatch(asset.Sha256 ?? "", "^[a-f0-9]{64}$")) return e;
            Entry full = LookupTag(e.Tag, false);
            SaveCache();
            if (full.Unchecked)
                throw new InvalidOperationException(L.T("No se pudo obtener de GitHub el SHA-256 de esta versión, y sin él no se instala. No se ha descargado nada.\n\n",
                                                        "GitHub could not give this release's SHA-256, and it is not installed without it. Nothing was downloaded.\n\n") + full.Error);
            if (full.TagOnly) throw new InvalidOperationException(L.T("Esa versión ya no está publicada en GitHub.", "That release is no longer published on GitHub."));
            return full;
        }

        /// larp's releases. As always, GitHub's list of releases; only when it comes back empty (as larp-more-better/larp-more-better's
        /// did in December 2026, while its releases were there), plan B: the tags that are larp versions, newest
        /// first, each read from its github.com page (not the API). The ones beyond PagesPerSearch wait for the
        /// next search (they are not listed). `variant`: whose tags are read first.
        internal static List<Entry> Catalogue(string variant = null)
        {
            var sum = new Summary { At = DateTime.Now, LimitedUntil = DateTime.MinValue };
            limitedUntil = DateTime.MinValue;
            try
            {
                var entries = new List<Entry>();
                for (int page = 1; page <= 3; page++)
                {
                    object[] rows = (object[])Read(Get(Releases + "?per_page=100&page=" + page, TimeSpan.FromMinutes(2), TimeSpan.FromMinutes(2)) ?? "[]");
                    foreach (Dictionary<string, object> row in rows)
                    {
                        Entry e = Parse(row);
                        if (e != null && !entries.Any(other => other.Tag == e.Tag)) entries.Add(e);
                    }
                    if (rows.Length < 100) break;
                }
                sum.Listed = entries.Count;
                if (entries.Count > 0) return entries;

                // Plan B.
                sum.ListEmpty = true;
                var tags = new List<string>();
                for (int page = 1; page <= 3; page++)
                {
                    object[] rows = (object[])Read(Get(Tags + "?per_page=100&page=" + page, TimeSpan.FromMinutes(2), TimeSpan.FromMinutes(2)) ?? "[]");
                    foreach (Dictionary<string, object> row in rows) tags.Add(Updater.Str(row, "name"));
                    if (rows.Length < 100) break;
                }
                List<string> todo = tags.Where(VersionTag).Distinct()
                    .OrderBy(t => Relevant(t, variant) ? 0 : 1).ThenByDescending(Order).ThenBy(t => PreviewTag(t) ? 1 : 0)
                    .ThenByDescending(t => t, StringComparer.Ordinal).ToList();
                Entry latest = null;
                try { latest = Latest(); } catch (Exception) { }   // the full newest stable one (notes, date, SHA-256): 1 question
                var found = new Entry[todo.Count];
                int asked = 0, next = -1;
                var workers = Enumerable.Range(0, Math.Min(6, todo.Count)).Select(_ => System.Threading.Tasks.Task.Factory.StartNew(() =>
                {
                    for (int i; (i = Interlocked.Increment(ref next)) < todo.Count; )
                    {
                        string tag = todo[i];
                        if (latest != null && latest.Tag == tag) { found[i] = latest; continue; }
                        string url = Site + "/expanded_assets/" + Uri.EscapeDataString(tag);
                        if (!Fresh(Cached(url), TimeSpan.FromHours(24), TimeSpan.FromHours(6)) && Interlocked.Increment(ref asked) > PagesPerSearch) continue;
                        try { found[i] = FromPage(tag); } catch (Exception) { }   // left for the next search
                    }
                }, System.Threading.Tasks.TaskCreationOptions.LongRunning)).ToArray();
                System.Threading.Tasks.Task.WaitAll(workers);
                var result = new List<Entry>();
                foreach (Entry e in found)
                {
                    if (e == null) { sum.Pending++; continue; }
                    if (e.TagOnly) sum.TagOnly++; else sum.FromTags++;
                    result.Add(e);
                }
                if (result.Count == 0 && sum.Pending > 0 && limitedUntil != DateTime.MinValue) throw new RateLimited(limitedUntil);
                return result.OrderBy(e => e.TagOnly ? 1 : 0).ThenByDescending(e => Order(e.Tag)).ThenBy(e => e.Preview ? 1 : 0)
                             .ThenByDescending(e => e.Tag, StringComparer.Ordinal).ToList();
            }
            finally
            {
                sum.LimitedUntil = limitedUntil;
                Last = sum;
                SaveCache();
            }
        }

        /// One release by its tag (for the console's --lv install/notes), or null.
        internal static Entry ByTag(string tag)
        {
            Entry e = LookupTag(tag, false);
            SaveCache();
            if (e.Unchecked) throw new WebException(e.Error);
            return e.TagOnly ? null : e;
        }
        internal static void PlainPath(string dir)
        {
            for (DirectoryInfo d = new DirectoryInfo(dir); d != null; d = d.Parent)
                if (d.Exists && (d.Attributes & FileAttributes.ReparsePoint) != 0) throw new IOException(L.T("Carpeta enlazada: ", "Linked folder: ") + d.FullName);
        }
        internal static void PlainTree(string path)
        {
            PlainPath(path);
            foreach (string f in Directory.GetFileSystemEntries(path))
            {
                FileAttributes attr = File.GetAttributes(f);
                if ((attr & FileAttributes.ReparsePoint) != 0) throw new IOException(f);
                if ((attr & FileAttributes.Directory) != 0) PlainTree(f);
            }
        }
        internal static void Clean(string dir)
        {
            if (!Directory.Exists(dir)) return;
            PlainTree(dir);
            Directory.Delete(dir, true);
        }
        internal static void CleanStaging()
        {
            if (!Directory.Exists(Staging)) return;
            PlainPath(Staging);
            foreach (string dir in Directory.GetDirectories(Staging))
                if (Regex.IsMatch(Path.GetFileName(dir), "^[a-f0-9]{32}$")) Clean(dir);
        }
        internal static string Stage()
        {
            PlainPath(Staging);
            string dir = Path.Combine(Staging, Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            return dir;
        }
        // Keep Abort registered while the caller reads the body, too.
        sealed class HttpsResponse : WebResponse
        {
            readonly HttpWebResponse response;
            readonly CancellationTokenRegistration abort;
            internal HttpsResponse(HttpWebResponse response, CancellationTokenRegistration abort)
            {
                this.response = response;
                this.abort = abort;
            }
            public override long ContentLength { get { return response.ContentLength; } }
            public override Stream GetResponseStream() { return response.GetResponseStream(); }
            public override void Close()
            {
                try { response.Close(); }
                finally { abort.Dispose(); }
            }
        }

        /// GET over HTTPS, every redirect checked before it is followed (an http:// hop is refused).
        internal static WebResponse OpenHttps(string url, int timeout, CancellationToken stop)
        {
            ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072;
            var at = new Uri(url);
            for (int hop = 0; hop < 6; hop++)
            {
                stop.ThrowIfCancellationRequested();
                if (at.Scheme != Uri.UriSchemeHttps) throw new InvalidDataException("HTTPS: " + url);
                var request = (HttpWebRequest)WebRequest.Create(at);
                request.UserAgent = "Pasttelito/" + BuildInfo.Version;
                request.AllowAutoRedirect = false;
                request.Timeout = request.ReadWriteTimeout = timeout;
                var abort = stop.Register(request.Abort);
                try
                {
                    var response = (HttpWebResponse)request.GetResponse();
                    int code = (int)response.StatusCode;
                    if (code == 200)
                    {
                        var result = new HttpsResponse(response, abort);
                        abort = default(CancellationTokenRegistration);
                        return result;
                    }
                    string to = response.Headers[HttpResponseHeader.Location];
                    response.Close();
                    if (code < 300 || code > 399 || string.IsNullOrEmpty(to)) throw new InvalidDataException("HTTP " + code + ": " + url);
                    at = new Uri(at, to);
                }
                finally { abort.Dispose(); }
            }
            throw new InvalidDataException(url);
        }

        internal static void Fetch(Release asset, string zip, CancellationToken stop, Action<int> progress, bool httpsOnly = false)
        {
            if (!Regex.IsMatch(asset.Sha256, "^[a-f0-9]{64}$") || asset.ZipSize <= 0)
                throw new InvalidDataException(L.T("Falta el tamaño o el SHA-256 del paquete.", "Package size or SHA-256 is missing."));
            // TLS 1.2 here too: with GitHub's answers kept on disk, no other request may have set it in this run.
            ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072;
            var request = httpsOnly ? null : WebRequest.Create(asset.ZipUrl);
            if (request != null) request.Timeout = 15000;
            using (stop.Register(() => { if (request != null) request.Abort(); }))
            using (var response = httpsOnly ? OpenHttps(asset.ZipUrl, 15000, stop) : request.GetResponse())
            using (var input = response.GetResponseStream())
            using (var output = new FileStream(zip, FileMode.CreateNew, FileAccess.Write))
            {
                byte[] buffer = new byte[81920];
                int n, last = -1;
                while ((n = input.Read(buffer, 0, buffer.Length)) > 0)
                {
                    stop.ThrowIfCancellationRequested();
                    output.Write(buffer, 0, n);
                    if (output.Length > asset.ZipSize) throw new InvalidDataException("ZIP: " + asset.ZipName);
                    int percent = (int)(100.0 * output.Length / asset.ZipSize);
                    if (last != percent) { progress(percent); last = percent; }
                }
                if (output.Length != asset.ZipSize) throw new InvalidDataException("ZIP: " + asset.ZipName);
            }
            if (Updater.Sha256Of(zip) != asset.Sha256) throw new InvalidDataException("SHA-256: " + asset.ZipName);
        }
        internal static void Extract(string zip, string root, CancellationToken stop)
        {
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            using (var archive = ZipFile.OpenRead(zip))
            foreach (var item in archive.Entries)
            {
                stop.ThrowIfCancellationRequested();
                string normalized = item.FullName.Replace('\\', '/');
                bool folder = normalized.EndsWith("/");
                string relative = folder ? normalized.Substring(0, normalized.Length - 1) : normalized;
                foreach (string part in relative.Split('/'))
                    if (part.Length == 0 || part.EndsWith(".") || part.EndsWith(" ") || part.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 ||
                        Regex.IsMatch(part, @"^(CON|PRN|AUX|NUL|COM[1-9]|LPT[1-9])(\.|$)", RegexOptions.IgnoreCase))
                        throw new InvalidDataException("ZIP: " + item.FullName);
                string dest = Path.GetFullPath(Path.Combine(root, relative));
                if (!Game.IsInside(dest, root) || !seen.Add(dest)) throw new InvalidDataException("ZIP: " + relative);
                Directory.CreateDirectory(folder ? dest : Path.GetDirectoryName(dest));
                if (folder) continue;
                using (var input = item.Open())
                using (var output = new FileStream(dest, FileMode.CreateNew, FileAccess.Write))
                {
                    byte[] buffer = new byte[81920];
                    int count;
                    while ((count = input.Read(buffer, 0, buffer.Length)) > 0)
                    {
                        stop.ThrowIfCancellationRequested();
                        output.Write(buffer, 0, count);
                    }
                }
            }
        }
        internal static void CopyTree(string from, string to)
        {
            PlainTree(from);
            Directory.CreateDirectory(to);
            foreach (string dir in Directory.GetDirectories(from, "*", SearchOption.AllDirectories))
                Directory.CreateDirectory(Path.Combine(to, dir.Substring(from.Length + 1)));
            foreach (string file in Directory.GetFiles(from, "*", SearchOption.AllDirectories))
                File.Copy(file, Path.Combine(to, file.Substring(from.Length + 1)), true);
        }
        internal static void Install(Entry e, string variant, CancellationToken stop, Action<int> progress)
        {
            string dest = PathFor("dl:" + e.Tag + "-" + variant);
            // Listed from the tags (no SHA-256 yet): the API's copy first, or nothing is downloaded.
            e = Resolve(e, variant);
            if (e.Asset(variant) == null) throw new InvalidDataException(L.T("Esta versión no tiene paquete para tu gráfica.", "This release has no package for your card."));
            string stage = Stage();
            try
            {
                string zip = Path.Combine(stage, "download.part"), root = Path.Combine(stage, "new");
                Fetch(e.Asset(variant), zip, stop, progress);
                Extract(zip, root, stop);
                var roots = Directory.GetFiles(root, "larp.exe", SearchOption.AllDirectories)
                    .Select(f => Path.GetDirectoryName(Path.GetDirectoryName(f))).Distinct().Where(HasExe).ToList();
                if (roots.Count != 1 || !SameRelease(Game.LarpVersionIn(roots[0]), e.Tag))
                    throw new InvalidDataException(L.T("BUILD.txt no coincide con ", "BUILD.txt does not match ") + e.Tag);
                string mods = Engines.ModsForLarp();
                if (Directory.Exists(mods))
                {
                    CopyTree(mods, Path.Combine(roots[0], "mods"));
                    if (!Engines.Active.IsLarp) UserMods.Strip(Path.Combine(roots[0], "mods"));
                }
                stop.ThrowIfCancellationRequested();
                File.WriteAllText(Path.Combine(roots[0], Receipt), "dl:" + e.Tag + "-" + variant);
                string archived = Archive(dest);
                try { Directory.Move(roots[0], dest); }
                catch { if (Directory.Exists(archived) && !Directory.Exists(dest)) Directory.Move(archived, dest); throw; }
            }
            finally { Clean(stage); }
        }
        // ---- What the buttons (VersionSettings.cs) and the console's --lv commands do -----------------

        internal static string IdFor(string tag, string variant) { return "dl:" + tag + "-" + variant; }
        /// The same, or the other card's when that one is installed and the package is one for both.
        internal static string IdFor(Entry e, string variant)
        {
            string id = IdFor(e.Tag, variant), other = IdFor(e.Tag, variant == "amd" ? "nvidia" : "amd");
            return !Installed(id) && Installed(other) && e.Asset("amd") != null && e.Asset("amd") == e.Asset("nvidia") ? other : id;
        }

        /// "auto", "nvidia" or "amd" as set (anything else read as "auto").
        internal static string VariantChoice(Settings s)
        {
            string v = s.Get("LarpVariant", "auto");
            return v == "nvidia" || v == "amd" ? v : "auto";
        }

        /// The package for this PC: the one chosen, else by the card (NVIDIA when it cannot be told).
        internal static string VariantFor(Settings s, Hardware hw)
        {
            string v = VariantChoice(s);
            if (v != "auto") return v;
            return hw != null && hw.IsAmd ? "amd" : "nvidia";
        }

        static Version Numeric(string v)
        {
            Version n;
            v = (v ?? "").TrimStart('v', 'V');
            int cut = v.IndexOfAny(new[] { '-', '+' });
            if (cut > 0) v = v.Substring(0, cut);
            return Version.TryParse(v, out n) ? n : null;
        }

        /// What the automatic check offers: the newest stable release, newer than the one in use, not
        /// skipped, not installed, with a package for this card; else null.
        internal static Entry ToOffer(Settings s, Entry latest, string variant)
        {
            if (latest == null || latest.Preview || !Game.HasLarp || s.Get("LarpAutoUpdates", "1") == "0" || !Engines.Active.IsLarp) return null;
            if (latest.Tag == s.Get("LarpSkip", "") || latest.Asset(variant) == null) return null;
            if (Installed(IdFor(latest, variant))) return null;
            Version next = Numeric(latest.Tag), now = Numeric(Game.LarpVersion);
            if (next == null) return null;
            // The earlier larp (larpcity/larp, 1.x) gets no more versions, and the numbers of the new one start again at 0.x.
            if (Earlier(Game.LarpDir)) return latest;
            // The same version is offered only when the package in use is the other card's (an AMD card on the included NVIDIA one).
            bool otherCard = ActiveVariant.Length > 0 && ActiveVariant != variant && latest.Asset("amd") != latest.Asset("nvidia");   // (not when one package is for both)
            if (now != null && (now > next || (now == next && !otherCard))) return null;
            if (IsBundledRelease(latest, variant) && Active == "bundled") return null;
            return latest;
        }

        /// A larp of the earlier project (larpcity/larp, taken down by GitHub in December 2026), by its BUILD.txt.
        internal static bool Earlier(string dir)
        {
            string v = Game.LarpVersionIn(dir);
            Version n = Numeric(v);
            return n != null && n.Major >= 1 && BuildLine(dir, "version").Length == 0;
        }

        /// "name=value" of a larp package's BUILD.txt, or "".
        internal static string BuildLine(string dir, string name)
        {
            try
            {
                string f = Game.BuildFile(dir);
                if (!File.Exists(f) || new FileInfo(f).Length > 65536) return "";
                Match m = Regex.Match(File.ReadAllText(f), "(?m)^" + Regex.Escape(name) + @"=([^\r\n]*)");
                return m.Success ? m.Groups[1].Value.Trim() : "";
            }
            catch (Exception) { return ""; }
        }

        /// larp's shader cache: the folder its package asks for (BUILD.txt's cache_dir, e.g. cache-v06; cache-lmb when a larp-more-better one names none), so that it is never mixed
        /// with the earlier larp's; without one, "cache", as always. With another engine in use: the one of the larp used last.
        internal static string CacheName(string id)
        {
            string dir = PathFor(id), name = BuildLine(dir, "cache_dir");
            return Regex.IsMatch(name, "^cache-[A-Za-z0-9-]{1,20}$") ? name : BuildLine(dir, "version").Length > 0 ? "cache-lmb" : "cache";
        }

        /// The release the launcher came with (up to 1.0.15), when it is still there: the same stable version, NVIDIA package (larp-<tag>-windows-FULL.zip).
        internal static bool IsBundledRelease(Entry e, string variant)
        {
            return Installed("bundled") && e != null && !e.Preview && variant == "nvidia" && Game.LarpVersionIn(Bundled) == e.Tag.TrimStart('v', 'V');
        }

        /// The package of the version in use: "nvidia" (the included one too), "amd", or "" (a custom folder).
        internal static string ActiveVariant
        {
            get
            {
                string a = Active;
                if (a == "bundled") return "nvidia";
                if (a.StartsWith("dl:")) return a.EndsWith("-amd") ? "amd" : "nvidia";
                return "";
            }
        }

        internal static void Skip(Settings s, string tag) { s.Set("LarpSkip", tag); }

        /// Use an installed version (the one in use becomes the previous one). An error to show, or null.
        internal static string Use(Settings s, string id)
        {
            if (!Installed(id))
                return L.T("Esa versión ya no está instalada.", "That version is no longer installed.");
            string old = Active, requested = Requested, previous = s.Get("LarpPrevious", "");
            if (!id.StartsWith("custom:"))
                try { MenuUpdate.Recover(PathFor(id)); }
                catch (Exception e) { return L.T("No se pudo preparar su mod menu: ", "Its mod menu could not be made ready: ") + e.Message; }
            if (id != old) s.Set("LarpPrevious", old);
            s.Set("LarpActive", id);
            // Each engine goes back to the version used last (one click: larp, Vodka...).
            string lastOld = "EngineLast." + Engines.KeyOf(old), lastNew = "EngineLast." + Engines.KeyOf(id);
            string wasOld = s.Get(lastOld, ""), wasNew = s.Get(lastNew, "");
            // EngineLast.larp can point to a private cache. Remember which version named the shared one.
            string shared = s.Get("LarpLastShared", null);
            if (ShaderFolder.KeyOf(old) == "larp") s.Set("LarpLastShared", old);
            s.Set(lastOld, old);
            s.Set(lastNew, id);
            try { ViceX.Sync(s, s.Save); }
            catch (Exception e)
            {
                s.Set("LarpActive", requested);
                s.Set("LarpPrevious", previous);
                s.Set(lastNew, wasNew);
                s.Set(lastOld, wasOld);
                if (shared == null) s.Remove("LarpLastShared"); else s.Set("LarpLastShared", shared);
                return e.Message;
            }
            return null;
        }

        /// A larp folder of the player's (bin\larp.exe in it, or in its Larp\): run in place, never written.
        internal static string AddCustom(Settings s, string dir)
        {
            if (string.IsNullOrEmpty(dir)) return L.T("No se eligió carpeta.", "No folder was chosen.");
            try { dir = Path.GetFullPath(dir); }
            catch (Exception) { return L.T("Esa ruta no es válida.", "That path is not valid."); }
            if (dir.Length > 3) dir = dir.TrimEnd('\\');   // (a drive root keeps its slash: "D:" alone is relative)
            // larp.exe itself: its folder is bin, and larp's folder the one above.
            if (File.Exists(dir))
            {
                if (dir.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
                    return L.T("Eso es el .zip sin descomprimir. Descomprímelo primero (clic derecho > Extraer todo) y elige la carpeta que sale.",
                               "That is the .zip, not unzipped. Unzip it first (right click > Extract All) and choose the folder that comes out.");
                if (!Path.GetFileName(dir).Equals("larp.exe", StringComparison.OrdinalIgnoreCase))
                    return L.T("Ese archivo no es larp.exe. Elige el larp.exe de la carpeta bin de larp, o su carpeta.",
                               "That file is not larp.exe. Choose the larp.exe in larp's bin folder, or its folder.");
                string bin = Path.GetDirectoryName(dir);
                if (!Path.GetFileName(bin).Equals("bin", StringComparison.OrdinalIgnoreCase) || !HasExe(Path.GetDirectoryName(bin)))
                    return L.T("Ese larp.exe no está dentro de una carpeta bin de larp completa. Elige el larp.exe de la carpeta bin que sale al descomprimir el .zip de larp.",
                               "That larp.exe is not inside a whole larp's bin folder. Choose the larp.exe in the bin folder that comes out when you unzip larp's .zip.");
                dir = Path.GetDirectoryName(bin);
            }
            else if (!Directory.Exists(dir)) return L.T("Esa carpeta o archivo no existe.", "That folder or file does not exist.");
            // The folder the zip gave, wherever the player clicked: Larp itself, the folder holding it, its bin,
            // or the one folder a zip tool made around it.
            if (!HasExe(dir) && Path.GetFileName(dir).Equals("bin", StringComparison.OrdinalIgnoreCase) && HasExe(Path.GetDirectoryName(dir))) dir = Path.GetDirectoryName(dir);
            if (!HasExe(dir) && HasExe(Path.Combine(dir, "Larp"))) dir = Path.Combine(dir, "Larp");
            if (!HasExe(dir))
            {
                string[] inner;
                try { inner = Directory.GetDirectories(dir); } catch (Exception) { inner = new string[0]; }
                var found = inner.Select(d => HasExe(d) ? d : HasExe(Path.Combine(d, "Larp")) ? Path.Combine(d, "Larp") : null).Where(d => d != null).ToList();
                if (found.Count == 1) dir = found[0];
                else if (found.Count > 1) return L.T("En esa carpeta hay varias versiones de larp. Elige la de una sola.", "That folder holds several larp versions. Choose the one of a single version.");
            }
            // A folder inside larp's (mods, data, bin\something...): larp's, up to two levels above.
            for (int i = 0, up = 0; i < 2 && !HasExe(dir); i++)
            {
                string parent = Path.GetDirectoryName(dir);
                for (int k = 0; k < up; k++) parent = parent == null ? null : Path.GetDirectoryName(parent);
                if (parent == null) break;
                if (HasExe(parent)) dir = parent;
                up++;
            }
            if (!HasExe(dir))
            {
                bool zip;
                try { zip = Directory.EnumerateFiles(dir, "*.zip").Any(f => Path.GetFileName(f).StartsWith("larp", StringComparison.OrdinalIgnoreCase)); }
                catch (Exception) { zip = false; }
                if (zip) return L.T("En esa carpeta está el .zip de larp sin descomprimir. Descomprímelo primero (clic derecho > Extraer todo) y elige la carpeta que sale.",
                                    "That folder holds larp's .zip, not unzipped. Unzip it first (right click > Extract All) and choose the folder that comes out.");
            }
            if (!HasExe(dir)) return L.T("Esa carpeta no es de larp: no tiene bin\\larp.exe. Elige la carpeta que sale al descomprimir el .zip de larp (la que tiene bin, mods, README…) o su archivo larp.exe.",
                                         "That folder is not larp's: it has no bin\\larp.exe. Choose the folder that comes out when you unzip larp's .zip (the one with bin, mods, README…) or its larp.exe file.");
            if (Local().Any(id => Game.SamePath(PathFor(id), dir))) return L.T("Esa carpeta ya está en la lista.", "That folder is already in the list.");
            // A downloaded version (reached through a link too): it carries the launcher's receipt.
            if (File.Exists(Path.Combine(dir, Receipt)))
                return L.T("Esa carpeta es una versión descargada por el launcher: ya está en la lista.", "That folder is a version the launcher downloaded: it is already in the list.");
            if (Game.IsInside(dir, Library) || Game.IsInside(dir, Settings.Home) || Game.IsInside(Settings.Home, dir) ||
                Game.IsInside(dir, Bundled) || Game.IsInside(Bundled, dir) || Game.IsInside(dir, Support) || Game.IsInside(Support, dir))
                return L.T("Esa carpeta es del launcher. Elige una carpeta de larp tuya, fuera de la del launcher.",
                           "That folder is the launcher's. Choose a larp folder of yours, outside the launcher's.");
            int n = 1;
            while (s.Has("LarpCustom." + n) || s.Get("LarpPrevious", "") == "custom:" + n || Requested == "custom:" + n) n++;
            s.Remove("ShaderImportLooked.custom:" + n);
            s.Remove("ShaderImportAsked.custom:" + n);
            string key = "custom-" + n;
            s.RawRemove(ShaderFolder.Prefix + key);
            s.Remove(ShaderFolder.MadeKey(key));
            s.Set("LarpCustomShaders." + n, "own");
            s.Set("LarpCustom." + n, dir);
            try { s.Save(); }
            catch (Exception e)
            {
                s.Remove("LarpCustom." + n);
                s.Remove("LarpCustomShaders." + n);
                return e.Message;
            }
            return null;
        }

        /// Keep the whole version outside the installation tree, including unknown backups.
        internal static string ArchiveRoot { get { return Path.Combine(Settings.Home, "retired-versions"); } }
        internal static string ArchiveNotice
        {
            get { return L.T("\n\nSe retira de la lista. Se conserva la carpeta completa, incluidos mods, ajustes y respaldos. No se libera espacio. Destino:\n",
                             "\n\nRemoved from the list. The entire folder, including mods, settings and backups, is kept. No space is freed. Destination:\n") + ArchiveRoot; }
        }

        internal static string Archive(string dir)
        {
            if (!Directory.Exists(dir)) return null;
            if (Game.AnyGameRunning()) throw new IOException(L.T("Cierra el juego primero.", "Close the game first."));
            PlainTree(dir);
            PlainPath(ArchiveRoot);
            Directory.CreateDirectory(ArchiveRoot);
            string target = Path.Combine(ArchiveRoot, Path.GetFileName(dir) + "-" + Guid.NewGuid().ToString("N"));
            Directory.Move(dir, target);
            return target;
        }

        internal static string Remove(Settings s, string id)
        {
            return RemoveAsync(s, id, false).GetAwaiter().GetResult();
        }

        internal static async Task<string> RemoveAsync(Settings s, string id, bool background)
        {
            if (id == "bundled") return L.T("La versión incluida no se puede eliminar.", "The included version cannot be deleted.");
            if (id == Active || Game.SamePath(PathFor(id), Game.LarpDir)) return L.T("Es la que usas: cambia a otra antes.", "It is the one in use: change to another first.");
            string cache = null, archived = null;
            Dictionary<string, string> before = null;
            if (Regex.IsMatch(id, @"^custom:\d+$"))
            {
                string n = id.Substring(7), key = "custom-" + n;
                if (ShaderFolder.KeyOf(id) == key)
                {
                    cache = Path.Combine(Engines.Root, key);
                    try { archived = background ? await Task.Run(() => Archive(cache)) : Archive(cache); }
                    catch (Exception e) { return L.T("No se pudo guardar la caché anterior. ", "Could not archive the old cache. ") + e.Message; }
                }
                before = new[] { ShaderFolder.MadeKey(key), "LarpCustomShaders." + n, "LarpCustom." + n,
                                 "EngineLast.larp", "LarpLastShared", "LarpPrevious", "LarpActive" }
                    .Select(Profiles.Key).Concat(new[] { ShaderFolder.Prefix + key }).ToDictionary(k => k, k => s.RawGet(k, null));
                s.RawRemove(ShaderFolder.Prefix + key);
                s.Remove(ShaderFolder.MadeKey(key));
                s.Remove("LarpCustomShaders." + n);
                s.Remove("LarpCustom." + n);
                if (s.Get("EngineLast.larp", "") == id) s.Remove("EngineLast.larp");
            }
            else if (Engines.IsId(id))
            {
                try { Engines.Delete(id); }
                catch (Exception e) { return L.T("No se pudo borrar: ", "It could not be deleted: ") + e.Message; }
                if (s.Get("EngineLast." + Engines.KeyOf(id), "") == id) s.Remove("EngineLast." + Engines.KeyOf(id));
            }
            else if (Regex.IsMatch(id, "^dl:" + TagPattern + "-(amd|nvidia)$"))
            {
                string dir = PathFor(id);
                try { Archive(dir); }
                catch (Exception e) { return L.T("No se pudo borrar: ", "It could not be deleted: ") + e.Message; }
            }
            else return L.T("Versión desconocida.", "Unknown version.");
            if (id == s.Get("LarpLastShared", "")) s.Remove("LarpLastShared");
            if (id == s.Get("LarpPrevious", "")) s.Remove("LarpPrevious");
            if (id == Requested) s.Set("LarpActive", "bundled");
            try { s.Save(before != null); }
            catch (Exception e)
            {
                if (before != null)
                    foreach (var pair in before)
                        if (pair.Value == null) s.RawRemove(pair.Key); else s.RawSet(pair.Key, pair.Value);
                if (archived != null)
                    try { Directory.Move(archived, cache); }
                    catch (Exception restore) { return e.Message + "\n" + restore.Message + "\n" + archived; }
                return e.Message;
            }
            return null;
        }

        // ---- The shader cache (shared unless the version has its own) --------------------------------------------------

        /// What a cache clear deletes: the translated shaders (cache\shaders) and the made pipelines
        /// (cache\pipelines\blobs*); the lists of what the game uses (created-pipelines.bin...) stay.
        internal static IEnumerable<string> ShaderCacheParts(string cache)
        {
            string shaders = Path.Combine(cache, "shaders"), pipelines = Path.Combine(cache, "pipelines");
            PlainPath(cache);
            PlainPath(pipelines);
            if (Directory.Exists(shaders)) yield return shaders;
            if (Directory.Exists(pipelines))
                foreach (string d in Directory.GetDirectories(pipelines, "blobs*")) yield return d;
        }

        static IEnumerable<FileInfo> PlainFiles(string dir)
        {
            var stack = new Stack<DirectoryInfo>();
            stack.Push(new DirectoryInfo(dir));
            while (stack.Count > 0)
            {
                DirectoryInfo d = stack.Pop();
                if ((d.Attributes & FileAttributes.ReparsePoint) != 0) continue; // never followed
                FileSystemInfo[] items;
                try { items = d.GetFileSystemInfos(); } catch (Exception) { continue; }
                foreach (FileSystemInfo i in items)
                {
                    if ((i.Attributes & FileAttributes.ReparsePoint) != 0) continue;
                    if (i is DirectoryInfo) stack.Push((DirectoryInfo)i); else yield return (FileInfo)i;
                }
            }
        }

        /// The folders under dir (not dir), none reached through a link and none that is one.
        static List<string> PlainDirs(string dir)
        {
            var found = new List<string>();
            var stack = new Stack<DirectoryInfo>();
            stack.Push(new DirectoryInfo(dir));
            while (stack.Count > 0)
            {
                DirectoryInfo d = stack.Pop();
                DirectoryInfo[] subs;
                try { subs = d.GetDirectories(); } catch (Exception) { continue; }
                foreach (DirectoryInfo sub in subs)
                {
                    if ((sub.Attributes & FileAttributes.ReparsePoint) != 0) continue;
                    found.Add(sub.FullName);
                    stack.Push(sub);
                }
            }
            return found;
        }

        internal static long ShaderCacheSize(string cache)
        {
            long n = 0;
            foreach (string part in ShaderCacheParts(cache))
                foreach (FileInfo f in PlainFiles(part)) { try { n += f.Length; } catch (Exception) { } }
            return n;
        }

        internal sealed class ClearResult { internal long Freed; internal int Failed; }

        internal static ClearResult ClearShaderCache(string cache)
        {
            if (Game.AnyGameRunning()) throw new IOException(L.T("El juego está abierto.", "The game is open."));
            PlainPath(cache);
            var r = new ClearResult();
            foreach (string part in ShaderCacheParts(cache).ToList())
            {
                if ((File.GetAttributes(part) & FileAttributes.ReparsePoint) != 0) continue;
                foreach (FileInfo f in PlainFiles(part).ToList())
                {
                    try { long len = f.Length; f.IsReadOnly = false; f.Delete(); r.Freed += len; }
                    catch (Exception) { r.Failed++; }
                }
                // Empty folders go (deepest first, never inside a link); the shaders folder itself stays.
                foreach (string d in PlainDirs(part).OrderByDescending(x => x.Length))
                    try { if (!Directory.EnumerateFileSystemEntries(d).Any()) Directory.Delete(d); } catch (Exception) { }
                try { if (Path.GetFileName(part) != "shaders" && !Directory.EnumerateFileSystemEntries(part).Any()) Directory.Delete(part); }
                catch (Exception) { }
            }
            return r;
        }

        internal static string Size(long bytes)
        {
            if (bytes < 0) return "?";
            if (bytes >= 1L << 30) return string.Format("{0:0.0} GB", bytes / 1073741824.0);
            if (bytes > 0 && bytes < 1048576) return "< 1 MB";
            return string.Format("{0:0} MB", bytes / 1048576.0);
        }

        /// BUILD.txt's version is the tag's (its first three numbers: "v1.2.4-amd" builds say 1.2.4..., "v1.1.12-amd.2" 1.1.12.2).
        internal static bool SameRelease(string built, string tag)
        {
            Version a = Numeric(built), b = Numeric(tag);
            return a != null && b != null && a.Major == b.Major && a.Minor == b.Minor && Math.Max(a.Build, 0) == Math.Max(b.Build, 0);
        }

        internal static void Test()
        {
            var js = new JavaScriptSerializer();
            var data = (Dictionary<string, object>)js.DeserializeObject("{\"draft\":false,\"prerelease\":true,\"tag_name\":\"v2.0-rc1\",\"assets\":[{\"name\":\"larp-v2.0-rc1-amd-windows-amd-FULL.zip\"}]}");
            Entry e = Parse(data);
            if (!e.Preview || e.Asset("amd") == null || e.Asset("nvidia") != null) throw new InvalidDataException("catalogue");
            data["draft"] = true;
            if (Parse(data) != null || PathFor("dl:../x") != "") throw new InvalidDataException("catalogue");
            Console.WriteLine("catalogue OK | " + Active + " | " + Game.LarpDir);
            try { foreach (Entry row in Catalogue()) Console.WriteLine(row.Tag); }
            catch (WebException err) { Console.WriteLine(err.Message); }
        }
    }
}
