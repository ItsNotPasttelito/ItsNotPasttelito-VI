// ItsNotPasttelito VI - where each engine's shaders are: the launcher's folder, or another one (another disk) the player chose.
// The engine gets it in LARP_CACHE_DIR; no links are made. Moving copies, checks, changes the setting and only then deletes.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

namespace Pasttelito
{
    internal static class ShaderFolder
    {
        internal const string Prefix = "ShaderFolder.";
        const string Container = "ItsNotPasttelito-shaders";

        // A custom folder added before separate caches still uses larp's shaders.
        internal static string KeyOf(string id)
        {
            if (Regex.IsMatch(id, @"^custom:\d+$") && LarpVersions.Config.Get("LarpCustomShaders." + id.Substring(7), "") == "own")
                return "custom-" + id.Substring(7);
            return Engines.KeyOf(id);
        }

        internal static string ActiveKey { get { return KeyOf(LarpVersions.Active); } }
        internal static string LarpKey { get { return Engines.Active.IsLarp ? ActiveKey : "larp"; } }
        internal static string MadeKey(string key) { return key == "larp" ? "ShadersMade" : "ShadersMade." + key; }

        static string Choice(string key)
        {
            Settings s = LarpVersions.Config;
            return s == null ? "" : s.RawGet(Prefix + key, "");
        }

        internal static bool Changed(string key) { return Choice(key).Length != 0; }

        // Store only the selected parent. Never treat that directory itself as ours.
        static string Location(string key, string parent)
        {
            if (!string.IsNullOrEmpty(parent)) return Path.Combine(parent, Container, key);
            if (key == "larp") return Game.LarpHome;
            if (key.StartsWith("custom-")) return Path.Combine(Engines.Root, key);
            return Path.Combine(Engines.Root, key, "cache");
        }

        internal static string Root(string key) { return Location(key, Choice(key)); }
        internal static string Current(string key)
        {
            string id;
            if (key.StartsWith("custom-")) id = "custom:" + key.Substring(7);
            else if (key == "larp")
            {
                id = LarpVersions.Active;
                if (KeyOf(id) != "larp") id = LarpVersions.Config.Get("EngineLast.larp", "bundled");
                if (KeyOf(id) != "larp") id = LarpVersions.Config.Get("LarpLastShared", "bundled");
                if (KeyOf(id) != "larp") id = "bundled";
            }
            else return Root(key);
            return Path.Combine(Root(key), LarpVersions.CacheName(id));
        }

        static IOException Unsafe(string path)
        {
            return new IOException(L.T("Elige otra carpeta local fuera del juego, del launcher y del sistema. No se admiten enlaces: ",
                                       "Choose another local folder outside the game, launcher and system. Links are not allowed: ") + path);
        }

        static void Validate(string parent, string root)
        {
            if (!Regex.IsMatch(parent, @"^[A-Za-z]:[\\/]") || parent.Substring(2).Contains(":")) throw Unsafe(parent);
            DriveInfo drive = new DriveInfo(Path.GetPathRoot(parent));
            if (drive.DriveType != DriveType.Fixed && drive.DriveType != DriveType.Removable) throw Unsafe(parent);
            if (!drive.IsReady || !Directory.Exists(parent)) throw new DirectoryNotFoundException(parent);
            LarpVersions.PlainPath(root);
            Settings s = LarpVersions.Config;
            var blocked = new List<string> { Game.LauncherDir, Settings.Home, s.GameDir, Game.LarpDefaultHome,
                Game.VictoryNvidiaHome, Environment.GetFolderPath(Environment.SpecialFolder.Windows),
                Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
                Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), Environment.GetEnvironmentVariable("ProgramW6432") };
            foreach (string k in s.Keys)
                if (k.StartsWith("LarpCustom.", StringComparison.OrdinalIgnoreCase)) blocked.Add(s.RawGet(k, ""));
            foreach (string path in blocked)
                if (!string.IsNullOrEmpty(path) && (Game.IsInside(parent, path) || Game.IsInside(path, root))) throw Unsafe(parent);
            for (DirectoryInfo d = new DirectoryInfo(parent); d != null; d = d.Parent)
                if (d.Name.Equals(Container, StringComparison.OrdinalIgnoreCase)) throw Unsafe(parent);
        }

        internal static void Require(string key)
        {
            if (!Changed(key)) return;
            string root = Root(key);
            Validate(Choice(key), root);
            if (!Directory.Exists(root)) throw new DirectoryNotFoundException(root);
            string cache = Current(key);
            LarpVersions.PlainPath(cache);
            LarpVersions.PlainPath(Path.Combine(cache, "shaders"));
            LarpVersions.PlainPath(Path.Combine(cache, "pipelines"));
        }

        internal static void CheckImport(string path)
        {
            string key = ActiveKey;
            if (Changed(key) && Game.SamePath(path, Engines.CacheDir(key))) Require(key);
            LarpVersions.PlainPath(path);
        }

        /// `other`: what is there is not what was in use (nothing was copied), so "Made" no longer holds.
        internal static void Save(string key, string parent, bool other = false)
        {
            Settings s = LarpVersions.Config;
            string mark = MadeKey(key), made = s.Get(mark, null);
            if (other) s.Remove(mark);
            string name = Prefix + key, previous = s.RawGet(name, null);
            if (parent == null) s.RawRemove(name); else s.RawSet(name, parent);
            try { s.Save(true); }
            catch
            {
                if (previous == null) s.RawRemove(name); else s.RawSet(name, previous);
                if (other && made != null) s.Set(mark, made);
                throw;
            }
        }

        static void Idle()
        {
            if (Game.AnyGameRunning()) throw new IOException(L.T("Cierra el juego y la preparación de shaders.",
                                                               "Close the game and shader preparation."));
        }

        internal sealed class Occupied : IOException
        {
            internal Occupied(string path) : base(L.T("Ya hay shaders en ", "Shaders already exist in ") + path) { }
        }

        // Only known engine output. In particular, the default larp root also contains saves and logs.
        static IEnumerable<string> Parts(string key, string root)
        {
            LarpVersions.PlainPath(root);
            if (!Directory.Exists(root)) yield break;
            string[] caches = key == "larp" || key.StartsWith("custom-") ? Directory.GetDirectories(root, "cache*")
                .Where(d => Regex.IsMatch(Path.GetFileName(d), "^cache(-[a-zA-Z0-9-]{1,20})?$", RegexOptions.IgnoreCase)).ToArray()
                : new[] { root };
            foreach (string cache in caches)
            {
                foreach (string dir in LarpVersions.ShaderCacheParts(cache)) yield return dir;
                // (Vodka's other caches go with them: left behind, they would go on taking their space.)
                foreach (string name in new[] { "dstorage", "images" })
                    if (Directory.Exists(Path.Combine(cache, name))) yield return Path.Combine(cache, name);
                foreach (string name in ShaderImport.Lists.Concat(new[] { "warm-manifest-v1.bin" }))
                {
                    string file = Path.Combine(cache, "pipelines", name);
                    if (File.Exists(file)) yield return file;
                }
            }
        }

        static IEnumerable<FileInfo> Files(string path, CancellationToken stop)
        {
            stop.ThrowIfCancellationRequested();
            FileAttributes a = File.GetAttributes(path);
            if ((a & FileAttributes.ReparsePoint) != 0) throw Unsafe(path);
            if ((a & FileAttributes.Directory) == 0) yield return new FileInfo(path);
            else foreach (string child in Directory.EnumerateFileSystemEntries(path))
                foreach (FileInfo f in Files(child, stop)) yield return f;
        }

        static List<FileInfo> Inventory(string key, string root, CancellationToken stop)
        {
            var files = new List<FileInfo>();
            foreach (string part in Parts(key, root))
                foreach (FileInfo f in Files(part, stop))
                {
                    if (!f.Exists) throw new IOException(f.FullName);
                    files.Add(f);
                }
            return files;
        }

        static void Copy(List<FileInfo> files, string source, string stage, CancellationToken stop, Action<int> progress)
        {
            long total = files.Sum(f => f.Length), done = 0;
            if (ShaderImport.FreeSpace(stage) < total + ShaderImport.Margin)
                throw new IOException(L.T("Falta espacio libre para la copia y 2 GB de margen.", "Not enough free space for the copy plus 2 GB."));
            int last = -1;
            object turn = new object();
            foreach (string dir in files.Select(f => f.DirectoryName).Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(d => d.Length))
            {
                stop.ThrowIfCancellationRequested();
                string to = Path.Combine(stage, dir.Length > source.Length ? dir.Substring(source.Length + 1) : "");
                LarpVersions.PlainPath(dir);
                LarpVersions.PlainPath(to);
                Directory.CreateDirectory(to);
            }
            // Hundreds of thousands of small files: one at a time, it took half an hour.
            Each(files, stop, () => new byte[256 * 1024], (f, buffer) =>
            {
                string dest = Path.Combine(stage, f.FullName.Substring(source.Length + 1));
                if ((File.GetAttributes(f.FullName) & FileAttributes.ReparsePoint) != 0) throw Unsafe(f.FullName);
                using (var input = f.OpenRead())
                using (var output = new FileStream(dest, FileMode.CreateNew, FileAccess.Write))
                {
                    int n;
                    while ((n = input.Read(buffer, 0, buffer.Length)) > 0)
                    {
                        stop.ThrowIfCancellationRequested();
                        output.Write(buffer, 0, n);
                        int percent = (int)Math.Min(99, Interlocked.Add(ref done, n) * 100.0 / Math.Max(total, 1));
                        if (progress != null && percent > last)
                            lock (turn) if (percent > last) progress(last = percent);
                    }
                }
                File.SetCreationTimeUtc(dest, f.CreationTimeUtc);
                File.SetLastWriteTimeUtc(dest, f.LastWriteTimeUtc);
            });
            if (Files(stage, stop).Count() != files.Count) throw new IOException(stage);
            Each(files, stop, () => (byte[])null, (f, none) =>
            {
                string dest = Path.Combine(stage, f.FullName.Substring(source.Length + 1));
                var current = new FileInfo(f.FullName);
                if (new FileInfo(dest).Length != f.Length || current.Length != f.Length || current.LastWriteTimeUtc != f.LastWriteTimeUtc)
                    throw new IOException(L.T("No se pudo verificar la copia de ", "Could not verify the copy of ") + f.FullName);
            });
        }

        /// Several files at a time; the first one that fails stops the rest and is what is thrown.
        static void Each(List<FileInfo> files, CancellationToken stop, Func<byte[]> buffer, Action<FileInfo, byte[]> work)
        {
            var how = new ParallelOptions { CancellationToken = stop, MaxDegreeOfParallelism = Math.Max(2, Math.Min(8, Environment.ProcessorCount)) };
            try { Parallel.ForEach(files, how, buffer, (f, state, mine) => { work(f, mine); return mine; }, mine => { }); }
            catch (AggregateException e)
            {
                Exception first = e.Flatten().InnerExceptions.FirstOrDefault(x => !(x is OperationCanceledException)) ?? e.Flatten().InnerExceptions[0];
                System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(first).Throw();
            }
        }

        // On return, some cache directories can still contain unrelated files. Rename only
        // into vacant names and journal each rename until the settings file has been replaced.
        static void Publish(string from, string to, Stack<Action> undo)
        {
            LarpVersions.PlainPath(to);
            if (Directory.Exists(to) && Directory.Exists(from))
            {
                foreach (string child in Directory.GetFileSystemEntries(from))
                    Publish(child, Path.Combine(to, Path.GetFileName(child)), undo);
            }
            else if (Directory.Exists(from))
            {
                Directory.Move(from, to);
                undo.Push(() => Directory.Move(to, from));
            }
            else
            {
                File.Move(from, to);
                undo.Push(() => File.Move(to, from));
            }
        }

        static void Writable(string dir)
        {
            string probe = Path.Combine(dir, Guid.NewGuid().ToString("N"));
            using (new FileStream(probe, FileMode.CreateNew, FileAccess.Write, FileShare.None, 1, FileOptions.DeleteOnClose)) { }
        }

        static string RemoveOriginal(List<FileInfo> files, string source)
        {
            bool failed = false;
            var known = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var dirs = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (string dir in files.Select(f => f.DirectoryName).Distinct(StringComparer.OrdinalIgnoreCase))
                try
                {
                    LarpVersions.PlainPath(dir);
                    known.Add(dir);
                    for (string d = dir; !Game.SamePath(d, source) && dirs.Add(d); d = Path.GetDirectoryName(d)) { }
                }
                catch (Exception) { failed = true; }
            Each(files, CancellationToken.None, () => (byte[])null, (f, none) =>
            {
                try
                {
                    if (!known.Contains(f.DirectoryName)) return;
                    var now = new FileInfo(f.FullName);
                    if ((now.Attributes & FileAttributes.ReparsePoint) != 0 || now.Length != f.Length ||
                        now.LastWriteTimeUtc != f.LastWriteTimeUtc) { failed = true; return; }
                    now.Delete();
                }
                catch (Exception) { failed = true; }
            });
            foreach (string d in dirs.OrderByDescending(x => x.Length))
                try
                {
                    LarpVersions.PlainPath(d);
                    if (!Directory.EnumerateFileSystemEntries(d).Any()) Directory.Delete(d);
                }
                catch (Exception) { failed = true; }
            return failed ? L.T("Se usa la nueva carpeta. Quedaron archivos en ", "Using the new folder. Some files remain in ") + source : "";
        }

        const string Moving = "ShaderMoving";   // the copies being made ("|" between them): cut short (a power cut), one would go on taking its space

        internal static void CleanCut(bool starting = false)
        {
            Settings s = LarpVersions.Config;
            string[] noted = (s == null ? "" : s.RawGet(Moving, "")).Split(new[] { '|' }, StringSplitOptions.RemoveEmptyEntries);
            if (noted.Length == 0) return;
            try
            {
                string[] left = noted.Where(d => Regex.IsMatch(d, @"^[A-Za-z]:\\.*\\\.move-[0-9a-f]{32}$") && Directory.Exists(d)).ToArray();
                foreach (string d in left) LarpVersions.PlainPath(d);
                if (starting && left.Length > 0)   // (many small files: the window does not wait; the note goes the next time)
                {
                    Task.Run(() => { try { foreach (string d in left) LarpVersions.Clean(d); } catch (Exception e) { AppLog.Write("Shaders: " + e.Message); } });
                    return;
                }
                foreach (string d in left) LarpVersions.Clean(d);
                // (On a disk that is not here: the next time.)
                string[] later = noted.Where(d => !Directory.Exists(Path.GetPathRoot(d))).ToArray();
                if (later.Length > 0) s.RawSet(Moving, string.Join("|", later)); else s.RawRemove(Moving);
                s.Save();
            }
            catch (Exception e) { AppLog.Write("Shaders: " + e.Message); }
        }

        internal static string Move(string key, string parent, bool reuse, CancellationToken stop,
                                    Action<int> progress, Action<Action> commit)
        {
            if (Engines.ByKey(key) == null && !(Regex.IsMatch(key, @"^custom-\d+$") &&
                LarpVersions.Config.Has("LarpCustom." + key.Substring(7)) && KeyOf("custom:" + key.Substring(7)) == key))
                throw new ArgumentException(L.T("Motor desconocido.", "Unknown engine."));
            Idle();
            Require(key);
            string source = Root(key);
            if (parent != null)
            {
                if (!Regex.IsMatch(parent, @"^[A-Za-z]:[\\/]")) throw Unsafe(parent);
                parent = new DirectoryInfo(parent).FullName;
                Validate(parent, Location(key, parent));
            }
            string target = Location(key, parent);
            if (Game.SamePath(source, target)) return "";
            if (Game.IsInside(target, source) || Game.IsInside(source, target)) throw Unsafe(target);
            string problem = Game.LarpHomeProblem();
            if (problem != null) throw new IOException(problem);
            bool occupied = Inventory(key, target, stop).Count > 0;
            if (occupied && !reuse) throw new Occupied(target);
            if (reuse && !occupied) throw new IOException(target);
            string baseDir = parent == null ? Directory.GetParent(target).FullName : Path.GetDirectoryName(target);
            LarpVersions.PlainPath(baseDir);
            var missing = new List<string>();
            for (DirectoryInfo d = new DirectoryInfo(baseDir); d != null && !d.Exists; d = d.Parent)
                missing.Add(d.FullName);
            CleanCut();
            string stage = Path.Combine(baseDir, ".move-" + Guid.NewGuid().ToString("N"));
            var undo = new Stack<Action>();
            List<FileInfo> files = null;
            try
            {
                Directory.CreateDirectory(baseDir);
                Writable(Directory.Exists(target) ? target : baseDir);
                if (!reuse)
                {
                    files = Inventory(key, source, stop);
                    LarpVersions.Config.RawSet(Moving, (LarpVersions.Config.RawGet(Moving, "") + "|" + stage).TrimStart('|'));
                    LarpVersions.Config.Save(true);
                    Directory.CreateDirectory(stage);
                    if (files.Count > 0) Copy(files, source, stage, stop, progress);
                    if (Inventory(key, target, stop).Count != 0) throw new Occupied(target);
                }
                Idle();
                stop.ThrowIfCancellationRequested();
                if (!reuse) Publish(stage, target, undo);
                Action save = () => { stop.ThrowIfCancellationRequested(); Save(key, parent, reuse); };
                if (commit == null) save(); else commit(save);
                undo.Clear();
            }
            finally
            {
                while (undo.Count > 0) undo.Pop()();
                try
                {
                    LarpVersions.Clean(stage);
                    CleanCut();
                }
                catch (Exception e) { AppLog.Write(e.Message); }
                foreach (string d in missing)
                    try { if (Directory.Exists(d) && !Directory.EnumerateFileSystemEntries(d).Any()) Directory.Delete(d); }
                    catch (Exception e) { AppLog.Write(e.Message); }
            }
            // Selecting an existing cache never discards the other one.
            if (reuse) return "";
            try
            {
                Idle();
                Require(key);
                if (!Directory.Exists(target)) throw new DirectoryNotFoundException(target);
                return RemoveOriginal(files, source);
            }
            catch (Exception e) { return L.T("Se conserva la copia anterior. ", "The previous copy was kept. ") + e.Message; }
        }
    }

    public sealed partial class Ui
    {
        bool movingShaders, closeAfterMove;

        bool ShaderReady(string key, Action retry)
        {
            try { ShaderFolder.Require(key); return true; }
            catch (Exception e)
            {
                Ask(L.T("No se puede acceder a los shaders", "Cannot access shaders"),
                    L.T("Conecta el disco y vuelve a intentarlo. Usar la carpeta original no borra nada.\n",
                        "Reconnect the drive and retry. Using the original folder deletes nothing.\n") + Engines.CacheDir(key) + "\n" + e.Message,
                    L.T("Reintentar", "Retry"), L.T("Usar la carpeta original", "Use original folder"), retry, () =>
                    {
                        try { ShaderFolder.Save(key, null, true); }
                        catch (Exception error) { Message(L.T("No se pudo guardar", "Could not save"), error.Message); return; }
                        ForgetCacheSizes();
                        retry();
                    });
                dialogEscNothing = true;
                return false;
            }
        }

        void OpenShaders(string key)
        {
            if (ShaderReady(key, () => OpenShaders(key))) OpenFolder(Engines.CacheDir(key), true);
        }

        static bool EmptyShaders(string cache)
        {
            try
            {
                foreach (string part in LarpVersions.ShaderCacheParts(cache))
                {
                    LarpVersions.PlainPath(part);
                    if (Directory.EnumerateFileSystemEntries(part).Any()) return false;
                }
                return true;
            }
            catch (Exception) { return false; }
        }

        void ShaderRow(Engine engine)
        {
            string key = engine.Key;
            var buttons = new WrapPanel();
            buttons.Children.Add(SmallButton(L.T("Abrir", "Open"), () => OpenShaders(key)));
            buttons.Children.Add(SmallButton(L.T("Cambiar", "Change"), () =>
            {
                if (!CanChangeVersion()) return;
                string folder = FolderPicker.Pick(new System.Windows.Interop.WindowInteropHelper(w).Handle,
                    L.T("Carpeta para los shaders", "Shader folder"), L.T("Elegir", "Choose"), null);
                if (folder != null) MoveShaders(key, folder, false);
            }));
            if (ShaderFolder.Changed(key))
                buttons.Children.Add(SmallButton(L.T("Volver a la carpeta original", "Return to original folder"),
                    () => MoveShaders(key, null, false)));
            string cache = Engines.CacheDir(key);
            PathRow(string.Format(L.T("Shaders de {0}", "{0}'s shaders"), engine.Name), cache, null, null, buttons);
            if (EmptyShaders(cache))
                Note(L.T("Aún no hay shaders. Puedes elegir ahora dónde se guardarán.",
                         "No shaders yet. You can choose where to save them now."), null);
        }

        async void MoveShaders(string key, string parent, bool reuse)
        {
            if (!CanChangeVersion()) return;
            movingShaders = versionBusy = true;
            var stop = larpStop = new CancellationTokenSource();
            string title = L.T("Copiando shaders...", "Copying shaders...");
            ShowProgress(title, Engines.CacheDir(key), parent ?? L.T("Carpeta original", "Original folder"), 0);
            Exception error = null;
            string warning = "";
            try
            {
                warning = await Task.Run(() => ShaderFolder.Move(key, parent, reuse, stop.Token,
                    n => w.Dispatcher.BeginInvoke(new Action(() =>
                    {
                        if (larpStop == stop && !stop.IsCancellationRequested) SetProgress(n);
                    })), save => w.Dispatcher.Invoke(new Action(() =>
                    {
                        btnCompileCancel.IsEnabled = false;
                        SetProgress(100);
                        save();
                    }))));
            }
            catch (OperationCanceledException) { }
            catch (Exception e) { error = e; }
            finally
            {
                movingShaders = versionBusy = false;
                larpStop = null;
                stop.Dispose();
                HideProgress();
            }
            if (closeAfterMove) { w.Close(); return; }
            overlaySettings.Visibility = Visibility.Visible;
            ForgetCacheSizes();
            Refresh();
            if (error is ShaderFolder.Occupied)
                Ask(L.T("¿Usar los shaders existentes?", "Use existing shaders?"), error.Message +
                    L.T("\nNo se mezclará ni se borrará ninguna de las dos cachés.", "\nNeither cache will be merged or deleted."),
                    L.T("Usar esa carpeta", "Use that folder"), L.T("Cancelar", "Cancel"), () => MoveShaders(key, parent, true), null);
            else if (error != null) Message(L.T("No se pudieron mover los shaders", "Could not move shaders"), error.Message);
            else if (warning.Length > 0) Message(L.T("Shaders copiados", "Shaders copied"), warning);
        }
    }
}
