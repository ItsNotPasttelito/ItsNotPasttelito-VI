// ItsNotPasttelito VI - shaders another larp already made, copied into our cache once (asked first),
// so that they are not made again. The other larp is a package folder of its own (bin\larp.exe,
// BUILD.txt, and the cache its launch.ps1 keeps beside them: <Larp>\cache).
//
// Copied, never linked or shared: larp writes some cache files in place (the lists of
// pipelines\created.rs, dstorage's store), and a hard link shares the very file (its bytes,
// attributes and locks). A copy leaves both larps fully apart. Only what we lack is copied, never
// over a file of ours, through a temporary name in our folder; the other folder is only read.
//
// What: the made pipelines of its newest blobs-windows-v1-<card>-<driver>-<mode> folder (larp >= 1.1.7
// keeps them per card and driver; a blob of another card or driver is refused by the driver and made
// again), its translated shaders (shaders\), and its lists of pipelines when we have none.
// Not dstorage\ or images\: neither spares making a shader.
//
// Vodka the same (its own launcher's, or a folder with vodka.exe), into Vodka's cache and never larp's: its made
// pipelines are in pipelines\blobs, with no card or driver in the name. Both engines name each shader by its content
// and the translator that made it, and the driver refuses another card's pipelines: what does not fit is just made again.
using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

namespace Pasttelito
{
    public static class ShaderImport
    {
        /// Answered (copied, or "not now"): not asked again by itself (Settings still offers it).
        public static string AskedFlag { get { return Flag("ShaderImportAsked"); } }
        /// The launcher version that last looked and found nothing: looked again with the next one.
        public static string LookedFlag { get { return Flag("ShaderImportLooked"); } }
        // (Vodka is asked about once, not once per version: it has several a day and they share their cache.)
        static string Flag(string key)
        {
            return !Engines.Active.IsLarp ? key + "." + Engines.Active.Key : LarpVersions.Active == "bundled" ? key : key + "." + LarpVersions.Active;
        }

        /// The engine in use is one whose shaders are looked for (larp since 1.3.0, or Vodka).
        public static bool Available { get { return IsVodka || Engines.Active.IsLarp && AtLeastSince(Game.LarpVersion); } }
        static bool IsVodka { get { return Engines.Active.Key == "vodka"; } }
        /// larp's cache scoped by card and driver since 1.1.7; 1.3.0 and 1.3.1 changed its shader keys (every
        /// shader is translated again): only a cache of the same side is offered (SameKeys).
        public static readonly Version Since = new Version(1, 3, 0);
        static readonly Version NewKeys = new Version(1, 3, 1);

        /// Made by a larp whose shaders the one in use can take: both before 1.3.1, or both from it on.
        static bool SameKeys(string version) { return AtLeast(version, NewKeys) == AtLeast(Game.LarpVersion, NewKeys); }
        internal static readonly string[] Lists = { "created-pipelines.bin", "created-shaders.bin", "drawn-pipelines.txt", "quad-pipelines.txt" };
        public const string TmpSuffix = ".pasttelito-copy";

        public sealed class Found
        {
            public string Larp;       // the other larp's package folder (Vodka: its cache folder)
            public string Cache;      // its cache folder (<Larp>\cache)
            public string Version;
            public readonly List<string> Files = new List<string>(); // relative to Cache, ours lacks them
            public long Bytes;
            public int TheirFiles;    // its made pipelines and shaders, all of them

            /// Only when we lack most of what it made (we have not made shaders here yet): having 9k
            /// of its 10k already, copying the rest is not worth asking. Its lists alone do not count.
            public bool WorthIt { get { return TheirFiles > 0 && Lacking * 2 > TheirFiles && Bytes >= 64L * 1024 * 1024; } }
            public int Lacking;       // of TheirFiles, those we lack
        }

        public sealed class Result
        {
            public int Copied, Skipped, Failed;
            public long Bytes;
            public bool Stopped;
            public string Error;
        }

        public static bool AtLeastSince(string version) { return AtLeast(version, Since); }

        static bool AtLeast(string version, Version least)
        {
            if (string.IsNullOrEmpty(version)) return false;
            int dash = version.IndexOf('-');
            if (dash > 0) version = version.Substring(0, dash);
            Version v;
            return Version.TryParse(version, out v) && v >= least;
        }

        static bool IsLink(string path)
        {
            return (File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0;
        }

        /// The newest blobs-windows-v1-* folder with something in it, or null.
        static string NewestBlobs(string pipelines)
        {
            string best = null;
            DateTime when = DateTime.MinValue;
            foreach (string d in Directory.EnumerateDirectories(pipelines, "blobs-windows-v1-*"))
            {
                if (IsLink(d)) continue;
                using (var e = Directory.EnumerateFileSystemEntries(d).GetEnumerator()) if (!e.MoveNext()) continue;
                DateTime t = Directory.GetLastWriteTimeUtc(d);
                if (best == null || t > when) { best = d; when = t; }
            }
            return best;
        }

        /// Whether `a` and `b` are the same folder or one is inside the other.
        static bool Overlap(string a, string b)
        {
            string x = Path.GetFullPath(a).TrimEnd('\\') + "\\", y = Path.GetFullPath(b).TrimEnd('\\') + "\\";
            return x.StartsWith(y, StringComparison.OrdinalIgnoreCase) || y.StartsWith(x, StringComparison.OrdinalIgnoreCase);
        }

        /// A larp package folder (not ours) of 1.3.0 or newer with made pipelines in its cache.
        public static bool IsCandidate(string dir, string ours)
        {
            if (IsVodka) return VodkaCache(dir, ours) != null;
            try
            {
                if (string.IsNullOrEmpty(dir) || !File.Exists(Path.Combine(dir, @"bin\larp.exe"))) return false;
                if (Game.SamePath(dir, Game.LarpDir) || IsLink(dir)) return false;
                if (!AtLeastSince(Game.LarpVersionIn(dir)) || !SameKeys(Game.LarpVersionIn(dir))) return false;
                string cache = Path.Combine(dir, "cache"), pipelines = Path.Combine(cache, "pipelines");
                if (!Directory.Exists(pipelines) || IsLink(cache) || IsLink(pipelines)) return false;
                if (Overlap(cache, ours)) return false;
                return NewestBlobs(pipelines) != null;
            }
            catch (Exception) { return false; }
        }

        /// Vodka's cache in that folder (the cache itself, or the folder of a vodka.exe with its cache beside it), with made
        /// pipelines in it; or null.
        static string VodkaCache(string dir, string ours)
        {
            if (string.IsNullOrEmpty(dir)) return null;
            var caches = new List<string> { dir };
            foreach (string exe in new[] { "vodka.exe", @"bin\vodka.exe" })
                try { if (File.Exists(Path.Combine(dir, exe))) { caches.Add(Path.Combine(dir, "cache")); caches.Add(Path.Combine(dir, @"bin\cache")); } }
                catch (Exception) { }
            foreach (string cache in caches)
                try
                {
                    string pipelines = Path.Combine(cache, "pipelines"), blobs = Path.Combine(pipelines, "blobs");
                    if (!Directory.Exists(blobs) || IsLink(cache) || IsLink(pipelines) || IsLink(blobs) || Overlap(cache, ours) || Overlap(cache, ShaderFolder.Root("larp"))) continue;
                    LarpVersions.PlainPath(Path.GetFullPath(cache));   // (a link above it could lead to ours)
                    // A larp (1.1.7 or newer) that used it last: its pipelines, not Vodka's.
                    string larp = NewestBlobs(pipelines);
                    if (larp != null && Directory.GetLastWriteTimeUtc(larp) > Directory.GetLastWriteTimeUtc(blobs)) continue;
                    using (var e = Directory.EnumerateFileSystemEntries(blobs).GetEnumerator()) if (e.MoveNext()) return Path.GetFullPath(cache).TrimEnd('\\');
                }
                catch (Exception) { }
            return null;
        }

        /// Where Vodka keeps its cache when its own launcher runs it (the folder chosen there, or its own), and when vodka.exe is run alone.
        static IEnumerable<string> VodkaPlaces()
        {
            string own = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "app.skuza.vodka"), chosen = null;
            try
            {
                string f = Path.Combine(own, "launcher-config.json");
                if (File.Exists(f) && new FileInfo(f).Length < 1 << 20)
                {
                    var config = LarpVersions.Read(File.ReadAllText(f)) as Dictionary<string, object>;
                    object paths;
                    if (config != null && config.TryGetValue("paths", out paths) && paths is Dictionary<string, object>) chosen = Updater.Str((Dictionary<string, object>)paths, "cacheDir");
                }
            }
            catch (Exception) { }
            if (!string.IsNullOrEmpty(chosen)) yield return chosen;
            yield return Path.Combine(own, "cache");
            // (larp.exe run alone uses this one too: only with the list Vodka's newer builds keep.)
            string shared = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"larp\cache");
            if (File.Exists(Path.Combine(shared, @"pipelines\warm-manifest-v1.bin"))) yield return shared;
        }

        /// The other larp whose cache was used last, in Downloads, Desktop, Documents and the launcher's
        /// parent folder (three levels down at most), for `seconds` at most; null if none.
        public static string Find(double seconds, string ours)
        {
            var until = DateTime.UtcNow.AddSeconds(seconds);
            var roots = new List<string>();
            string real = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            string profile = Environment.GetEnvironmentVariable("USERPROFILE");
            if (string.IsNullOrEmpty(profile)) profile = real;
            if (!string.IsNullOrEmpty(profile))
                foreach (string n in new[] { "Downloads", "Desktop", "Documents" }) roots.Add(Path.Combine(profile, n));
            if (Game.SamePath(profile, real))
            {
                roots.Add(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory));
                roots.Add(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments));
            }
            try { roots.Add(Path.GetDirectoryName(Game.LauncherDir)); } catch (Exception) { }
            var found = new List<string>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (IsVodka) foreach (string place in VodkaPlaces()) if (IsCandidate(place, ours)) found.Add(VodkaCache(place, ours));
            foreach (string r in roots) Walk(r, 0, until, found, seen, ours);
            string best = null;
            DateTime when = DateTime.MinValue;
            foreach (string d in found)
            {
                DateTime t = LastUsed(d);
                if (best == null || t > when) { best = d; when = t; }
            }
            return best;
        }

        static DateTime LastUsed(string larp)
        {
            try
            {
                if (IsVodka) return Directory.GetLastWriteTimeUtc(Path.Combine(larp, @"pipelines\blobs"));
                string p = Path.Combine(larp, @"cache\pipelines");
                var list = new FileInfo(Path.Combine(p, "created-pipelines.bin"));
                if (list.Exists) return list.LastWriteTimeUtc;
                string b = NewestBlobs(p);
                return b == null ? DateTime.MinValue : Directory.GetLastWriteTimeUtc(b);
            }
            catch (Exception) { return DateTime.MinValue; }
        }

        static void Walk(string dir, int depth, DateTime until, List<string> found, HashSet<string> seen, string ours)
        {
            if (string.IsNullOrEmpty(dir) || DateTime.UtcNow > until || !seen.Add(dir)) return;
            try
            {
                if (!Directory.Exists(dir) || IsLink(dir)) return;
                if (IsVodka)
                {
                    if (File.Exists(Path.Combine(dir, "vodka.exe")) || File.Exists(Path.Combine(dir, @"bin\vodka.exe")))
                    {
                        string cache = VodkaCache(dir, ours);
                        if (cache != null) found.Add(cache);
                        return;
                    }
                }
                else if (File.Exists(Path.Combine(dir, @"bin\larp.exe")))
                {
                    if (IsCandidate(dir, ours)) found.Add(dir);
                    return;
                }
                if (depth >= 3) return;
                foreach (string d in Directory.EnumerateDirectories(dir))
                {
                    if (DateTime.UtcNow > until) return;
                    string name = Path.GetFileName(d);
                    if (name.StartsWith(".") || name.StartsWith("$")) continue;
                    Walk(d, depth + 1, until, found, seen, ours);
                }
            }
            catch (Exception) { }
        }

        /// What of `larp`'s cache our cache `ours` lacks (only listed: nothing is written).
        public static Found Plan(string larp, string ours)
        {
            ShaderFolder.CheckImport(ours);
            string vodka = IsVodka ? VodkaCache(larp, ours) : null;
            if (IsVodka && vodka == null) throw new IOException(larp);
            var f = vodka != null ? new Found { Larp = vodka, Cache = vodka, Version = "" }
                                  : new Found { Larp = larp, Cache = Path.Combine(larp, "cache"), Version = Game.LarpVersionIn(larp) };
            if (Overlap(f.Cache, ours)) throw new IOException(f.Cache);
            string pipelines = Path.Combine(f.Cache, "pipelines");
            string blobs = vodka != null ? Path.Combine(pipelines, "blobs") : NewestBlobs(pipelines);
            if (blobs != null) AddTree(f, ours, blobs);
            // (A cache larp used too: whose its lists are cannot be told, so only the made ones.)
            bool mixed = vodka != null && NewestBlobs(pipelines) != null;
            foreach (string n in Lists)
            {
                if (mixed) break;
                string from = Path.Combine(pipelines, n);
                // A list of ours is kept whole (larp adds to it in place).
                if (File.Exists(from) && !IsLink(from) && !File.Exists(Path.Combine(ours, "pipelines", n)))
                    AddFile(f, from);
            }
            string shaders = Path.Combine(f.Cache, "shaders");
            if (Directory.Exists(shaders) && !IsLink(shaders)) AddTree(f, ours, shaders);
            return f;
        }

        static void AddFile(Found f, string from)
        {
            f.Files.Add(from.Substring(f.Cache.Length + 1));
            f.Bytes += new FileInfo(from).Length;
        }

        static void AddTree(Found f, string ours, string top)
        {
            var dirs = new Stack<string>();
            dirs.Push(top);
            while (dirs.Count > 0)
            {
                string dir = dirs.Pop();
                foreach (string e in Directory.EnumerateFileSystemEntries(dir))
                {
                    FileAttributes a = File.GetAttributes(e);
                    if ((a & FileAttributes.ReparsePoint) != 0) continue;
                    if ((a & FileAttributes.Directory) != 0) { dirs.Push(e); continue; }
                    string name = Path.GetFileName(e);
                    // larp's own half-written ones (blobs: <name>.tmp; shaders: .tmp-<pid>-<n>) and ours.
                    if (name.EndsWith(".tmp", StringComparison.OrdinalIgnoreCase) || name.StartsWith(".tmp-", StringComparison.Ordinal)
                        || name.EndsWith(TmpSuffix, StringComparison.OrdinalIgnoreCase)) continue;
                    string rel = e.Substring(f.Cache.Length + 1);
                    f.TheirFiles++;
                    if (File.Exists(Path.Combine(ours, rel))) continue;
                    f.Lacking++;
                    f.Files.Add(rel);
                    f.Bytes += new FileInfo(e).Length;
                }
            }
        }

        /// Free space wanted beyond the copy itself.
        public const long Margin = 2L * 1024 * 1024 * 1024;

        public static long FreeSpace(string ours)
        {
            try { return new DriveInfo(Path.GetPathRoot(Path.GetFullPath(ours))).AvailableFreeSpace; }
            catch (Exception) { return -1; }
        }

        /// Copies what `f` lists into `ours`: each file to a temporary name beside its place, checked by
        /// length, then moved into its place (never over a file already there). `stop` is asked every
        /// file (cancel) and the games every 200 files (a larp started: stop, its files may be written).
        public static Result Copy(Found f, string ours, Func<bool> stop, Action<int, long> progress)
        {
            ShaderFolder.CheckImport(ours);
            if (Overlap(f.Cache, ours)) throw new IOException(f.Cache);
            var r = new Result();
            int n = 0;
            string root = Path.GetFullPath(ours).TrimEnd('\\');
            var safeDirs = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (string rel in f.Files)
            {
                bool list = Array.IndexOf(Lists, Path.GetFileName(rel)) >= 0;
                // (The lists are written in place by a running larp: asked before each of them.)
                if (stop() || ((n % 200 == 0 || list) && Game.AnyGameRunning())) { r.Stopped = true; break; }
                n++;
                string from = Path.Combine(f.Cache, rel), to = Path.Combine(ours, rel), tmp = to + TmpSuffix;
                try
                {
                    if (File.Exists(to)) { r.Skipped++; continue; }
                    // (Looked at before the folders are made too: none is made through a link.)
                    string there = Path.GetDirectoryName(Path.GetFullPath(to));
                    while (there.Length > root.Length && !Directory.Exists(there)) there = Path.GetDirectoryName(there);
                    if (Directory.Exists(root) && !SafeDir(there, root, safeDirs)) { tmp = null; throw new IOException("a link on the way to " + rel); }
                    Directory.CreateDirectory(Path.GetDirectoryName(to));
                    // Never through a link (a junction or symlink in our cache would send it elsewhere).
                    if (!SafeDir(Path.GetDirectoryName(Path.GetFullPath(to)), root, safeDirs))
                        throw new IOException("a link on the way to " + rel);
                    // A leftover temporary (maybe a hard link): removed, never written through.
                    if (File.Exists(tmp)) File.Delete(tmp);
                    File.Copy(from, tmp, false);
                    // Ours alone: no read-only or other attribute carried over from theirs.
                    File.SetAttributes(tmp, FileAttributes.Normal);
                    long length = new FileInfo(tmp).Length;
                    if (length != new FileInfo(from).Length) throw new IOException("the copy of " + rel + " is not whole");
                    if (File.Exists(to)) { File.Delete(tmp); r.Skipped++; continue; }
                    File.Move(tmp, to);
                    r.Copied++;
                    r.Bytes += length;
                }
                catch (Exception e)
                {
                    r.Failed++;
                    r.Error = e.Message;
                    try { if (tmp != null && File.Exists(tmp)) File.Delete(tmp); } catch (Exception) { }
                    // A full disk or a lost drive: no point in going on.
                    if (r.Failed >= 50 && r.Copied == 0 || r.Failed >= 500) break;
                }
                if (progress != null && (n % 250 == 0)) progress(n, r.Bytes);
            }
            if (progress != null) progress(n, r.Bytes);
            return r;
        }

        /// True when `dir` is `root` or inside it and neither it nor a folder between them is a link.
        static bool SafeDir(string dir, string root, HashSet<string> safe)
        {
            var walked = new List<string>();
            string d = dir.TrimEnd('\\');
            while (true)
            {
                if (safe.Contains(d)) break;
                if (!Directory.Exists(d) || IsLink(d)) return false;
                walked.Add(d);
                if (string.Equals(d, root, StringComparison.OrdinalIgnoreCase)) break;
                string up = Path.GetDirectoryName(d);
                if (up == null || up.Length >= d.Length) return false;
                d = up.TrimEnd('\\');
            }
            foreach (string w in walked) safe.Add(w);
            return true;
        }

        public static string Gb(long bytes)
        {
            return (bytes / (1024.0 * 1024 * 1024)).ToString("0.0");
        }
    }

    public sealed partial class Ui
    {
        static readonly HashSet<string> shaderImportTried = new HashSet<string>();   // the engines looked for in this run

        /// At start, once per launcher version until answered: looks (in the background) for another
        /// larp with made shaders and offers them. True when it took over (it calls `then` after).
        bool OfferShaderImport(Action then)
        {
            string selected = LarpVersions.Active;
            if (!ShaderImport.Available) return false;
            if (s.Has(ShaderImport.AskedFlag) || s.Get(ShaderImport.LookedFlag, "") == BuildInfo.Version) return false;
            if (!shaderImportTried.Add(ShaderFolder.ActiveKey)) return false;
            string ours = s.CacheDir;
            Dispatcher ui = w.Dispatcher;
            Task.Factory.StartNew(() =>
            {
                string larp = ShaderImport.Find(8, ours);
                return larp == null ? null : ShaderImport.Plan(larp, ours);
            }).ContinueWith(t => ui.BeginInvoke(new Action(() =>
            {
                ShaderImport.Found f = t.Exception == null ? t.Result : null;
                if (selected != LarpVersions.Active) { then(); return; }
                if (t.Exception != null)
                {
                    // A passing failure (a file gone mid-look): looked again at the next start.
                    Migration.Log("shader import: looking failed: " + t.Exception.GetBaseException().Message);
                    then();
                    return;
                }
                if (f == null || !f.WorthIt)
                {
                    s.Set(ShaderImport.LookedFlag, BuildInfo.Version);
                    SaveQuietly();
                    then();
                    return;
                }
                // Something else came first (the game, a card): asked at the next start.
                if (!VersionIdle() || WelcomeShown || overlayDialog.IsVisible || !Game.SamePath(ours, s.CacheDir)) { then(); return; }
                AskShaderImport(f, then);
            })));
            return true;
        }

        /// The same asked for by hand (the engine's page): the card comes up whatever is found, with "find a folder".
        void LookForShaders()
        {
            if (!CanChangeVersion() || !ShaderImport.Available || WelcomeShown || !ShaderReady(ShaderFolder.ActiveKey, LookForShaders)) return;
            string selected = LarpVersions.Active, ours = s.CacheDir;
            cacheBusy = true;
            BuildSettingsLater();
            Task.Factory.StartNew(() =>
            {
                string found = ShaderImport.Find(8, ours);
                return found == null ? null : ShaderImport.Plan(found, ours);
            }).ContinueWith(t => w.Dispatcher.BeginInvoke(new Action(() =>
            {
                cacheBusy = false;
                BuildSettingsLater();
                if (selected != LarpVersions.Active || !VersionIdle() || WelcomeShown || !Game.SamePath(ours, s.CacheDir)) return;
                AskShaderImport(t.IsFaulted ? null : t.Result, () => { StateOf(Engines.Active).CacheBytes = -1; BuildSettingsLater(); });
            })));
        }

        /// The card: what was found and its size, Copy or Not now (or look for a larp folder), then the
        /// copy with its progress and a Stop button.
        void AskShaderImport(ShaderImport.Found found, Action then)
        {
            Migration.Busy = true;
            string ours = s.CacheDir;
            var card = WelcomeCard(640);
            var panel = new StackPanel();
            panel.Children.Add(new TextBlock { Text = L.T("¿Usar shaders ya compilados?", "Use shaders already made?"), FontSize = 20, FontWeight = FontWeights.Bold, TextWrapping = TextWrapping.Wrap });
            var info = new TextBlock { Style = (Style)w.FindResource("Note"), FontSize = 13.5, Margin = new Thickness(0, 12, 0, 0) };
            var state = new TextBlock { FontSize = 13.5, Margin = new Thickness(0, 12, 0, 0), TextWrapping = TextWrapping.Wrap };
            var searchRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(-8, 8, 0, 0) };
            var row = new WrapPanel { HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 14, 0, 0) };
            panel.Children.Add(info);
            panel.Children.Add(searchRow);
            panel.Children.Add(state);
            panel.Children.Add(row);
            card.Child = panel;
            ShaderImport.Found f = found;
            bool stopAsked = false, vodka = !Engines.Active.IsLarp;
            Dispatcher ui = w.Dispatcher;
            Action finish = () => { Migration.Busy = false; CloseWelcome(); Refresh(); then(); };
            Action answered = () => { s.Set(ShaderImport.AskedFlag, "1"); SaveQuietly(); };
            Action buttons = null;
            Action copy = null;

            Action describe = () =>
            {
                if (vodka)
                    info.Text = f != null && f.Files.Count > 0 ? string.Format(L.T(
                        "Encontramos shaders que Vodka ya preparó en este PC:\n{0}\n\nSe copian a la carpeta de Vodka de este launcher ({1} GB, {2:N0} archivos). Los que sirvan para tu versión no se preparan otra vez; los demás se hacen de nuevo, sin problema. Esa carpeta solo se lee: no se cambia ni se borra nada.\n\nTarda de unos segundos a unos minutos, según el disco. El juego tiene que estar cerrado.",
                        "We found shaders Vodka already made on this PC:\n{0}\n\nThey are copied into this launcher's Vodka folder ({1} GB, {2:N0} files). The ones that fit your version are not made again; the others are made anew, with no harm. That folder is only read: nothing in it is changed or deleted.\n\nIt takes a few seconds to a few minutes, depending on the disk. The game must be closed."),
                        f.Larp, ShaderImport.Gb(f.Bytes), f.Files.Count)
                      : f != null ? string.Format(L.T("{0}: ya tienes todos esos shaders. No hace falta copiar nada.", "{0}: you already have all those shaders. Nothing to copy."), f.Larp)
                      : L.T("No se encontraron shaders de otro Vodka en este PC. Si lo tienes en otra carpeta, búscala.", "No shaders of another Vodka were found on this PC. If you have it in another folder, look for it.");
                else if (f != null && f.Files.Count > 0)
                    info.Text = string.Format(L.T(
                        "Encontramos shaders compilados por larp v{0} en:\n{1}\n\nSe copian a la carpeta de este launcher ({2} GB, {3:N0} archivos) para no tener que compilarlos otra vez. Esa carpeta solo se lee: no se cambia ni se borra nada, y cada larp sigue con lo suyo.\n\nTarda de unos segundos a unos minutos, según el disco. El juego tiene que estar cerrado.",
                        "We found shaders made by larp v{0} in:\n{1}\n\nThey are copied into this launcher's folder ({2} GB, {3:N0} files) so that they are not made again. That folder is only read: nothing in it is changed or deleted, and each larp keeps its own.\n\nIt takes a few seconds to a few minutes, depending on the disk. The game must be closed."),
                        f.Version, f.Larp, ShaderImport.Gb(f.Bytes), f.Files.Count);
                else if (f != null)
                    info.Text = string.Format(L.T("larp v{0} en {1}: ya tienes todos sus shaders. No hace falta copiar nada.",
                                                  "larp v{0} in {1}: you already have all its shaders. Nothing to copy."), f.Version, f.Larp);
                else
                    info.Text = L.T("No se encontró otro larp con shaders compilados que le sirvan al tuyo. Si lo tienes en otra carpeta, búscala.",
                                    "No other larp with made shaders that yours can use was found. If you have it in another folder, look for it.");
            };

            buttons = () =>
            {
                row.Children.Clear();
                searchRow.Children.Clear();
                row.Children.Add(CardButton(L.T("Ahora no", "Not now"), "Ghost", () => { answered(); finish(); }));
                searchRow.Children.Add(CardButton(vodka ? L.T("Buscar carpeta de Vodka…", "Find a Vodka folder…") : L.T("Buscar carpeta de larp…", "Find a larp folder…"), "Ghost", () =>
                {
                    using (var d = new System.Windows.Forms.FolderBrowserDialog())
                    {
                        d.Description = vodka ? L.T("Elige la carpeta de Vodka (la que tiene vodka.exe) o su carpeta cache.", "Pick the Vodka folder (the one with vodka.exe) or its cache folder.") : L.T("Elige la carpeta de larp (la que tiene bin\\larp.exe y cache).", "Pick the larp folder (the one with bin\\larp.exe and cache).");
                        d.ShowNewFolderButton = false;
                        if (d.ShowDialog() != System.Windows.Forms.DialogResult.OK) return;
                        string dir = d.SelectedPath;
                        // (The Larp folder, or its bin or cache folder.)
                        if (!ShaderImport.IsCandidate(dir, ours))
                        {
                            string up = Path.GetDirectoryName(dir.TrimEnd('\\'));
                            if (up != null && ShaderImport.IsCandidate(up, ours)) dir = up;
                        }
                        if (!ShaderImport.IsCandidate(dir, ours))
                        {
                            state.Text = vodka ? L.T("En esa carpeta no hay shaders de otro Vodka (cache\\pipelines\\blobs).", "There are no shaders of another Vodka in that folder (cache\\pipelines\\blobs).")
                                : Game.SamePath(dir, Game.LarpDir)
                                ? L.T("Esa es la carpeta de larp de este launcher.", "That is this launcher's own larp folder.")
                                : L.T("Esa carpeta no es un larp con shaders compilados que le sirvan al tuyo (cache\\pipelines).",
                                      "That folder is not a larp with made shaders that yours can use (cache\\pipelines).");
                            return;
                        }
                        state.Text = L.T("Mirando qué falta…", "Looking at what is missing…");
                        // No buttons while it looks (no copy of the old plan, no "Not now" mid-way).
                        row.Children.Clear();
                        searchRow.Children.Clear();
                        string chosen = dir;
                        Task.Factory.StartNew(() => ShaderImport.Plan(chosen, ours)).ContinueWith(t => ui.BeginInvoke(new Action(() =>
                        {
                            if (t.Exception != null) { state.Text = t.Exception.GetBaseException().Message; buttons(); return; }
                            f = t.Result;
                            state.Text = "";
                            describe();
                            buttons();
                        })));
                    }
                }));
                if (f != null && f.Files.Count > 0) row.Children.Add(CardButton(L.T("Copiar", "Copy"), "Primary", () => copy()));
            };

            copy = () =>
            {
                row.Children.Clear();
                searchRow.Children.Clear();
                if (Game.AnyGameRunning())
                {
                    // Either larp may be writing its cache: wait for the games to close.
                    state.Text = L.T("Cierra el juego para copiar…", "Close the game to copy…");
                    var wait = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2) };
                    row.Children.Add(CardButton(L.T("Ahora no", "Not now"), "Ghost", () => { wait.Stop(); answered(); finish(); }));
                    wait.Tick += (o, e) => { if (!WelcomeShown) { wait.Stop(); return; } if (!Game.AnyGameRunning()) { wait.Stop(); copy(); } };
                    wait.Start();
                    return;
                }
                long free = ShaderImport.FreeSpace(ours);
                if (free >= 0 && free < f.Bytes + ShaderImport.Margin)
                {
                    state.Text = string.Format(L.T("No hay espacio: hacen falta {0} GB libres y hay {1} GB. No se copió nada.",
                                                   "Not enough space: {0} GB free are needed and there are {1} GB. Nothing was copied."),
                                               ShaderImport.Gb(f.Bytes + ShaderImport.Margin), ShaderImport.Gb(free));
                    buttons();
                    return;
                }
                stopAsked = false;
                int total = f.Files.Count;
                state.Text = L.T("Copiando…", "Copying…");
                row.Children.Add(CardButton(L.T("Detener", "Stop"), "Ghost", () => { stopAsked = true; state.Text = L.T("Deteniendo…", "Stopping…"); }));
                Migration.Log("shader import: " + total + " files, " + f.Bytes + " bytes, from " + f.Cache + " to " + ours);
                ShaderImport.Found plan = f;
                Task.Factory.StartNew(() => ShaderImport.Copy(plan, ours, () => stopAsked, (n, bytes) => ui.BeginInvoke(new Action(() =>
                {
                    if (stopAsked) return;
                    state.Text = string.Format(L.T("Copiando… {0:N0} de {1:N0} archivos ({2} de {3} GB)", "Copying… {0:N0} of {1:N0} files ({2} of {3} GB)"),
                                               n, total, ShaderImport.Gb(bytes), ShaderImport.Gb(plan.Bytes));
                })))).ContinueWith(t => ui.BeginInvoke(new Action(() =>
                {
                    row.Children.Clear();
                    if (t.Exception != null)
                    {
                        string why = t.Exception.GetBaseException().Message;
                        Migration.Log("shader import failed: " + why);
                        state.Text = L.T("No se pudo copiar (la otra carpeta no se cambió): ", "Could not copy (the other folder was not changed): ") + why;
                        answered();
                        row.Children.Add(CardButton(L.T("Continuar", "Continue"), "Primary", finish));
                        return;
                    }
                    ShaderImport.Result r = t.Result;
                    Migration.Log("shader import: copied " + r.Copied + " (" + r.Bytes + " bytes), already there " + r.Skipped + ", failed " + r.Failed
                                  + (r.Stopped ? ", stopped" : "") + (r.Error != null ? " (last error: " + r.Error + ")" : ""));
                    answered();
                    if (r.Stopped)
                        state.Text = string.Format(L.T("Detenido: se copiaron {0:N0} archivos. Lo copiado ya sirve; lo que falte se compila al jugar.",
                                                       "Stopped: {0:N0} files were copied. What was copied already counts; what is missing is made while you play."), r.Copied);
                    else if (r.Failed > 0)
                        state.Text = string.Format(L.T("Se copiaron {0:N0} archivos; {1:N0} no se pudieron copiar ({2}). Lo que falte se compila al jugar.",
                                                       "{0:N0} files were copied; {1:N0} could not be ({2}). What is missing is made while you play."), r.Copied, r.Failed, r.Error);
                    else if (vodka)
                        state.Text = string.Format(L.T("Listo: {0:N0} archivos copiados ({1} GB).", "Done: {0:N0} files copied ({1} GB)."), r.Copied, ShaderImport.Gb(r.Bytes));
                    else
                        state.Text = string.Format(L.T("Listo: {0:N0} archivos copiados ({1} GB). Lo que larp ya tenía compilado no se vuelve a compilar.",
                                                       "Done: {0:N0} files copied ({1} GB). What larp had already made is not made again."), r.Copied, ShaderImport.Gb(r.Bytes));
                    row.Children.Add(CardButton(L.T("Continuar", "Continue"), "Primary", finish));
                })));
            };

            describe();
            buttons();
        }
    }
}
