// Homestead is fetched only from its author. Never stage a hook from this package.
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using Row = System.Collections.Generic.Dictionary<string, object>;

namespace Pasttelito
{
    internal static class Homestead
    {
        internal const string Page = "https://git.gtahub.st/seven/homestead";
        const string Api = "https://git.gtahub.st/api/v1/repos/seven/homestead/releases";
        const string Stamp = "homestead-version.txt";
        internal const string Manifest = ".pasttelito-homestead.sha256";
        const string TagPattern = @"\A[a-zA-Z0-9_-][a-zA-Z0-9_.-]{0,100}\z";
        static string ZipName(string tag) { return "Homestead-" + (tag.StartsWith("v", StringComparison.Ordinal) ? tag.Substring(1) : tag) + ".zip"; }
        internal static string Warning
        {
            get { return L.T("Versión de prueba (RC): guarda a mano después de comprar una casa.", "Release candidate (RC): save manually after buying a home."); }
        }

        // The guide specifies a data tree, not a fixed list of filenames. Use
        // the verified release inventory, excluding logs, settings and notices.
        static bool Resource(string path)
        {
            return Regex.IsMatch(path, @"\.(json|xml|dat|bin|pak|db|png|jpe?g|webp|dds|ttf|otf|wav|ogg|mp3|ytd|ydr|ymap|ytyp|rpf|lua|js|html|css|svg|glb|mesh|model|atlas|bundle|assets|csv|toml|ya?ml|zip)$", RegexOptions.IgnoreCase);
        }

        internal static bool Installed(string mods)
        {
            try
            {
                var files = new ModFiles(mods, Manifest);
                string dll = ViceX.Current(mods, "homestead.dll");
                if (!files.Matches("homestead.dll", dll) || new FileInfo(dll).Length == 0 ||
                    !files.Matches(Stamp, Path.Combine(mods, Stamp)) || !Regex.IsMatch(Tag(mods), TagPattern)) return false;
                bool content = false;
                foreach (string key in files.Names.Where(n => n.StartsWith("Homestead\\", StringComparison.OrdinalIgnoreCase)))
                {
                    string path = Path.Combine(mods, key);
                    if (!files.Matches(key, path)) return false;
                    if (Resource(path))
                    {
                        if (new FileInfo(path).Length == 0) return false;
                        content = true;
                    }
                }
                return content;
            }
            catch (Exception) { return false; }
        }

        internal static bool On(Settings s) { return s.HomesteadOn && ViceX.Writable && Installed(Game.ModsDir); }

        internal static string Tag(string mods)
        {
            try
            {
                string file = Path.Combine(mods, Stamp);
                return File.Exists(file) && new FileInfo(file).Length < 256 ? File.ReadAllText(file).Trim() : "";
            }
            catch (Exception) { return ""; }
        }

        internal static void CheckDuplicates(string dir)
        {
            foreach (string other in new[] { Path.Combine(dir, @"bin\mods"), Path.Combine(Game.LarpDefaultHome, "mods") })
            {
                string dll = Path.Combine(other, "homestead.dll");
                if (!Game.SamePath(other, Path.Combine(dir, "mods")) && File.Exists(dll))
                    throw new IOException(L.T("Hay otra copia de Homestead. Deja una sola antes de activarlo. No se ha modificado este archivo:\n",
                                              "Another copy of Homestead was found. Keep just one before enabling it. This file was left untouched:\n") + dll);
            }
        }

        static string Read(string url, int limit, CancellationToken stop)
        {
            // Forgejo hands its files over from its own storage host (302).
            using (var response = LarpVersions.OpenHttps(url, 5000, stop))
            using (var input = response.GetResponseStream())
            using (var bytes = new MemoryStream())
            {
                if (response.ContentLength > limit) throw new InvalidDataException(url);
                byte[] buffer = new byte[8192];
                int n;
                while ((n = input.Read(buffer, 0, buffer.Length)) > 0)
                {
                    stop.ThrowIfCancellationRequested();
                    if (bytes.Length + n > limit) throw new InvalidDataException(url);
                    bytes.Write(buffer, 0, n);
                }
                return Encoding.UTF8.GetString(bytes.ToArray()).TrimStart('\uFEFF');
            }
        }

        internal static Release Latest(CancellationToken stop)
        {
            string json = Read(Api, 8000000, stop);
            var rows = (object[])new JavaScriptSerializer { MaxJsonLength = 8000000 }.DeserializeObject(json);
            Release zip = SelectRelease(rows);
            string url = Page + "/releases/download/" + zip.Tag + "/SHA256SUMS.txt";
            zip.Sha256 = Checksum(Read(url, 65536, stop), zip.ZipName);
            return zip;
        }

        internal static Release SelectRelease(object[] rows)
        {
            // RC releases count. Only accept the exact URLs of this release.
            foreach (Row row in rows.Cast<Row>().Where(r => !object.Equals(r["draft"], true))
                     .OrderByDescending(r => Updater.Str(r, "published_at"), StringComparer.Ordinal))
            {
                string tag = Updater.Str(row, "tag_name");
                if (!Regex.IsMatch(tag, TagPattern)) continue;
                string prefix = Page + "/releases/download/" + tag + "/";
                var assets = ((object[])row["assets"]).Cast<Row>().Select(Updater.ReadAsset)
                    .Where(a => a.ZipUrl == prefix + a.ZipName).ToList();
                Release zip = assets.FirstOrDefault(a => a.ZipName == ZipName(tag));
                Release sums = assets.FirstOrDefault(a => a.ZipName == "SHA256SUMS.txt");
                if (zip == null || sums == null || zip.ZipSize <= 0 || zip.ZipSize > (256L << 20) ||
                    sums.ZipSize <= 0 || sums.ZipSize > 65536) continue;
                zip.Tag = tag;
                return zip;
            }
            throw new InvalidDataException(L.T("No hay un paquete oficial con SHA-256.", "No official package with SHA-256 found."));
        }

        internal static string Checksum(string sums, string name)
        {
            var matches = Regex.Matches(sums, @"(?m)^([a-fA-F0-9]{64})[ \t]+\*?" + Regex.Escape(name) + @"[ \t]*\r?$");
            if (matches.Count != 1) throw new InvalidDataException("SHA-256: " + name);
            return matches[0].Groups[1].Value.ToLowerInvariant();
        }

        static void CheckTarget(string dir, int profile)
        {
            if (!ViceX.Writable || profile != Profiles.Active || !Game.SamePath(dir, Game.LarpDir) || Game.AnyGameRunning())
                throw new IOException(L.T("Cierra el juego y comprueba el perfil y la versión.", "Close the game and check the profile and version."));
            LarpVersions.PlainPath(dir);
            CheckDuplicates(dir);
        }

        internal static void Install(Settings s, string dir, int profile, Release zip, CancellationToken stop, Action<int> progress, bool repair = false)
        {
            if (!Regex.IsMatch(zip.Tag, TagPattern) || zip.ZipName != ZipName(zip.Tag) ||
                zip.ZipUrl != Page + "/releases/download/" + zip.Tag + "/" + zip.ZipName)
                throw new InvalidDataException(L.T("Origen de Homestead no válido.", "Invalid Homestead source."));
            CheckTarget(dir, profile);
            string stage = LarpVersions.Stage();
            try
            {
                string file = Path.Combine(stage, "homestead.part"), x = Path.Combine(stage, "new");
                LarpVersions.Fetch(zip, file, stop, progress, true);
                var required = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);
                using (var archive = ZipFile.OpenRead(file))
                {
                    if (archive.Entries.Count > 30000 || archive.Entries.Sum(e => e.Length) > (1024L << 20))
                        throw new InvalidDataException(zip.ZipName);
                    foreach (var entry in archive.Entries)
                    {
                        string name = entry.FullName.Replace('/', '\\');
                        if (name.StartsWith("Homestead\\", StringComparison.OrdinalIgnoreCase) &&
                            !name.EndsWith("\\") && !PlayerFile(name))
                            required.Add(name, entry.Length);
                    }
                }
                LarpVersions.Extract(file, x, stop);
                foreach (var item in required)
                {
                    string path = Path.Combine(x, item.Key);
                    if (!File.Exists(path) || new FileInfo(path).Length != item.Value)
                        throw new InvalidDataException(L.T("Recurso incompleto: ", "Incomplete resource: ") + item.Key);
                }
                string dll = Path.Combine(x, "homestead.dll");
                if (!File.Exists(dll) || !Pe.IsX64(dll))
                    throw new InvalidDataException(L.T("DLL de Homestead no válida.", "Invalid Homestead DLL."));
                Place(s, dir, profile, x, zip.Tag, stop, repair);
            }
            finally { try { LarpVersions.Clean(stage); } catch (Exception) { } }
        }

        internal static void Place(Settings s, string dir, int profile, string x, string tag, CancellationToken stop, bool repair = false)
        {
            string dll = Path.Combine(x, "homestead.dll"), data = Path.Combine(x, "Homestead");
            if (!File.Exists(dll) || new FileInfo(dll).Length == 0 || !Directory.Exists(data) || Directory.GetFileSystemEntries(data).Length == 0)
                throw new InvalidDataException(L.T("Paquete de Homestead incompleto.", "Incomplete Homestead package."));
            LarpVersions.PlainTree(x);
            stop.ThrowIfCancellationRequested();
            CheckTarget(dir, profile);
            MenuUpdate.Recover(dir);
            string mods = Path.Combine(dir, "mods");
            string[] files = Directory.GetFiles(data, "*", SearchOption.AllDirectories)
                .Where(f => !new[] { "ViceHook.dll", "homestead.dll" }.Contains(Path.GetFileName(f), StringComparer.OrdinalIgnoreCase)).ToArray();
            if (!files.Any(Resource) || files.Any(f => Resource(f) && new FileInfo(f).Length == 0))
                throw new InvalidDataException(L.T("Faltan datos de Homestead.", "Missing Homestead data."));
            string existing = ViceX.Current(mods, "homestead.dll");
            var owned = new ModFiles(mods, Manifest);
            // A repair of the same version must contain every previously shipped
            // resource, even if some other valid asset is still present.
            if (Tag(mods) == tag)
            {
                var incoming = new HashSet<string>(files.Select(f => f.Substring(x.Length + 1)), StringComparer.OrdinalIgnoreCase);
                foreach (string key in owned.Names)
                    if (key.StartsWith("Homestead\\", StringComparison.OrdinalIgnoreCase) && !PlayerFile(key) && !incoming.Contains(key))
                        throw new InvalidDataException(L.T("Falta un recurso de Homestead: ", "Missing Homestead resource: ") + key);
            }
            if (repair && owned.Expected("homestead.dll") != null)
            {
                // Snapshot before the save backup. Put rechecks the displaced bytes
                // and retains them in the transaction history on this volume.
                owned.Snapshot("homestead.dll", existing);
                owned.Snapshot(Stamp, Path.Combine(mods, Stamp));
                foreach (string key in owned.Names.ToArray())
                    if (key.StartsWith("Homestead\\", StringComparison.OrdinalIgnoreCase) && !PlayerFile(key))
                        owned.Snapshot(key, Path.Combine(mods, key));
            }
            if (File.Exists(existing) && !owned.Matches("homestead.dll", existing))
                throw new IOException(L.T("Homestead manual o modificado. Guarda esta copia fuera de mods antes de reparar:\n",
                                          "Manual or modified Homestead. Move this copy outside mods before repairing:\n") + existing);
            Game.BackupSaves(s, true);
            stop.ThrowIfCancellationRequested();
            CheckTarget(dir, profile);
            MenuUpdate.Commit(dir, changes =>
            {
                var currentFiles = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "homestead.dll", Stamp };
                string current = ViceX.Current(mods, "homestead.dll");
                string dest = Path.Combine(mods, "homestead.dll" + (s.HomesteadOn ? "" : ".off"));
                if (File.Exists(current) && current != dest) changes.Stash(current, owned.Expected("homestead.dll"));
                owned.Put(changes, "homestead.dll", dll, dest);
                foreach (string file in files)
                {
                    stop.ThrowIfCancellationRequested();
                    string key = file.Substring(x.Length + 1);
                    if (PlayerFile(file))
                    {
                        string path = Path.Combine(mods, key);
                        if (!File.Exists(path)) changes.Put(file, path, null);
                    }
                    else
                    {
                        owned.Put(changes, key, file);
                        currentFiles.Add(key);
                    }
                }
                owned.KeepOnly(currentFiles);
                owned.Text(changes, Stamp, tag);
                owned.Save(changes);
                stop.ThrowIfCancellationRequested();
                CheckTarget(dir, profile);
                if (!Installed(mods)) throw ModFiles.Conflict(mods);
            });
        }

        static bool PlayerFile(string file)
        {
            return Path.GetExtension(file).Equals(".ini", StringComparison.OrdinalIgnoreCase) ||
                   Path.GetExtension(file).Equals(".log", StringComparison.OrdinalIgnoreCase);
        }
    }

    public sealed partial class Ui
    {
        bool homesteadInstalling, homesteadClosing;

        void CheckHomesteadAndPlay()
        {
            if (!s.HomesteadOn || !ViceX.Writable || LegacyMods.Pair(Game.ModsDir, "homestead.dll"))
            { CheckMenuAndPlay(); return; }
            CheckHomestead(true, false);
        }

        void AskHomesteadOn()
        {
            Ask(L.T("¿Activar Homestead?", "Enable Homestead?"),
                Homestead.Warning + L.T("\n\nSe descarga del repositorio de svnvs. Se comprueba el SHA-256 y se hace una copia de tus partidas antes de instalar o actualizar.",
                                        "\n\nDownloaded from svnvs's repository. The launcher checks SHA-256 and backs up your saves before installing or updating."),
                L.T("Activar", "Enable"), L.T("Cancelar", "Cancel"), () => CheckHomestead(false, true), BuildSettingsLater);
        }

        async void CheckHomestead(bool play, bool enable)
        {
            try
            {
                if (!VersionIdle())
                {
                    BuildSettingsLater();
                    Message("Homestead", L.T("Espera a que termine la operación y cierra el juego.", "Wait for the operation to finish and close the game."));
                    return;
                }
                string dir = Game.LarpDir, mods = Game.ModsDir;
                int profile = Profiles.Active;
                bool installed = Homestead.Installed(mods);
                if (installed || !play) Homestead.CheckDuplicates(dir);
                else if (Game.OtherMods().Any(f => Path.GetFileName(f).Equals("homestead.dll", StringComparison.OrdinalIgnoreCase)))
                { CheckMenuAndPlay(); return; }
                if (installed && enable) { SetMod("Homestead", true); return; }
                if (installed && play && s.Get("ModMenuAutoUpdates", "1") == "0") { CheckMenuAndPlay(); return; }
                Release offer = null;
                versionBusy = true;
                try
                {
                    using (var limit = new CancellationTokenSource(5000))
                    {
                        CancellationToken token = limit.Token;
                        Task<Release> check = Task.Run(() => Homestead.Latest(token));
                        if (await Task.WhenAny(check, Task.Delay(5000)) == check) offer = await check;
                        else
                        {
                            limit.Cancel();
                            ObserveHomestead(check);
                            throw new TimeoutException(L.T("La consulta tardó más de cinco segundos.", "The check took over five seconds."));
                        }
                    }
                }
                catch (Exception) { if (!play) throw; }
                finally { versionBusy = false; }
                if (!w.IsVisible || !ModsIdle() || profile != Profiles.Active || !Game.SamePath(dir, Game.LarpDir))
                { BuildSettingsLater(); return; }
                if (offer == null && !installed)
                {
                    Ask("Homestead", L.T("No se pudo consultar el repositorio y esta versión del motor todavía no tiene Homestead.",
                                         "The repository could not be reached and this engine version has no Homestead installation yet."),
                        L.T("Jugar sin Homestead", "Play without Homestead"), L.T("Cancelar", "Cancel"), CheckMenuAndPlay, null);
                    return;
                }
                if (offer == null || (installed && Homestead.Tag(mods) == offer.Tag))
                {
                    if (play) CheckMenuAndPlay();
                    else Message("Homestead", L.T("Ya tienes la última versión.", "You have the latest version."));
                    return;
                }
                bool repair = !installed && File.Exists(Path.Combine(mods, Homestead.Manifest));
                Action install = () => InstallHomestead(dir, profile, offer, play, enable, repair);
                if (repair)
                {
                    Ask("Homestead " + offer.Tag,
                        L.T("Se guardará una copia de las partidas y de los archivos dañados antes de reemplazarlos. Encontrarás los originales en .pasttelito-history-* dentro de la carpeta del motor.",
                            "Saves and damaged files will be backed up before replacement. Originals are in .pasttelito-history-* in the engine folder."),
                        L.T("Respaldar y reparar", "Back up and repair"), play ? L.T("Jugar sin instalar", "Play without installing") : L.T("Cancelar", "Cancel"),
                        install, play ? (Action)CheckMenuAndPlay : (Action)BuildSettingsLater);
                    return;
                }
                if (enable) { install(); return; }
                Ask("Homestead " + offer.Tag, Homestead.Warning + L.T("\n\nSe comprobará el SHA-256 y se hará una copia de tus partidas.", "\n\nSHA-256 will be verified and your saves backed up."),
                    installed ? L.T("Actualizar", "Update") : L.T("Instalar o reparar", "Install or repair"),
                    play ? L.T("Jugar sin instalar", "Play without installing") : L.T("Cancelar", "Cancel"),
                    install, play ? (Action)CheckMenuAndPlay : null);
            }
            catch (Exception e)
            {
                BuildSettingsLater();
                Message("Homestead", e.Message);
            }
        }

        static void ObserveHomestead(Task check)
        {
            check.ContinueWith(t => t.Exception.Handle(e => true), TaskContinuationOptions.OnlyOnFaulted);
        }

        async void InstallHomestead(string dir, int profile, Release offer, bool play, bool enable, bool repair)
        {
            try
            {
                if (!ModsIdle() || profile != Profiles.Active || !Game.SamePath(dir, Game.LarpDir)) return;
                using (var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(3)))
                using (var stop = CancellationTokenSource.CreateLinkedTokenSource(timeout.Token))
                {
                    homesteadInstalling = versionBusy = true;
                    larpStop = stop;
                    try
                    {
                        ShowProgress("Homestead " + offer.Tag, Homestead.Installed(Game.ModsDir) ? L.T("Actualizando…", "Updating…") :
                            L.T("Instalando…", "Installing…"), Homestead.Warning, offer.ZipSize);
                        await Task.Run(() => Homestead.Install(s, dir, profile, offer, stop.Token,
                            n => w.Dispatcher.BeginInvoke(new Action(() => { if (larpStop == stop) SetProgress(Math.Min(n, 99)); })), repair));
                    }
                    catch (Exception)
                    {
                        if (timeout.IsCancellationRequested) throw new TimeoutException(L.T("Se agotó el tiempo de descarga.", "The download timed out."));
                        if (!stop.IsCancellationRequested) throw;
                        return;
                    }
                    finally
                    {
                        larpStop = null;
                        homesteadInstalling = versionBusy = false;
                        HideProgress();
                        if (homesteadClosing) w.Close();
                        else if (!play) OpenSettings("modmenu");
                    }
                }
                if (homesteadClosing || profile != Profiles.Active || !Game.SamePath(dir, Game.LarpDir)) return;
                if (enable) SetMod("Homestead", true);
                else
                {
                    ViceX.Sync(s);
                    ShowSummary();
                    BuildSettingsLater();
                    if (play) CheckMenuAndPlay();
                }
            }
            catch (Exception e)
            {
                BuildSettingsLater();
                if (homesteadClosing) return;
                if (play && Homestead.On(s))
                    Ask("Homestead", e.Message, L.T("Jugar con la instalada", "Play with installed version"), L.T("Cancelar", "Cancel"), CheckMenuAndPlay, null);
                else Message("Homestead", e.Message);
            }
        }
    }
}
