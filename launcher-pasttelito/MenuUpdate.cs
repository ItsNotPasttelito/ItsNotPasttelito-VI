// ItsNotPasttelito VI - the mod menu's updates, from our own releases: each one carries the menu as
// build-modmenu.ps1 made it (Kerosene-ViceHook-modmenu-<v>.zip) and its stamp (the same name, .txt:
// "kerosene=<commit> vicehook=<commit>"). At PLAY, with the mod menu and its updates on, the stamp (a few
// bytes) is compared with the installed one (mods\modmenu-version.txt); when they differ the player is
// asked, and the zip is downloaded, checked (SHA-256 and the same stamp inside) and installed keeping the
// player's own files. Only in our larp folders (the included one and the downloaded ones), never a custom one.
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace Pasttelito
{
    internal static class MenuUpdate
    {
        internal const string Marker = "modmenu-version.txt";
        internal const string StampPattern = "^kerosene=[a-f0-9]{40} vicehook=[a-f0-9]{40}$";

        internal sealed class Offer { internal Release Zip; internal string Stamp, Tag; }

        internal static string Installed(string mods)
        {
            try
            {
                string f = Path.Combine(mods, Marker);
                return File.Exists(f) && new FileInfo(f).Length < 256 ? File.ReadAllText(f).Trim() : "";
            }
            catch (Exception) { return ""; }
        }

        /// The newer mod menu of our newest release, or null (the same one, or none there). GitHub is asked once
        /// every 20 minutes at most, however many times PLAY is pressed.
        static Dictionary<string, object> lastRelease;
        static DateTime lastLook = DateTime.MinValue;
        internal static Offer Check(string mods)
        {
            string feed = Updater.Feed;
            if (feed.Length == 0 || !ViceX.OwnHook(mods)) return null;
            if (DateTime.UtcNow - lastLook >= TimeSpan.FromMinutes(20))
            {
                lastLook = DateTime.UtcNow;   // (before: a refusal counts too)
                lastRelease = (Dictionary<string, object>)LarpVersions.Json(feed);
            }
            if (lastRelease == null) return null;
            var release = lastRelease;
            string tag = Updater.Str(release, "tag_name"), v = tag.TrimStart('v', 'V');
            // A release older than this launcher carries an older menu: never offered.
            Release page = Updater.OnlyTag(tag);
            if (page == null || page.Version < Updater.Current) return null;
            var assets = ((object[])release["assets"]).Cast<Dictionary<string, object>>().Select(Updater.ReadAsset).ToList();
            Release zip = assets.FirstOrDefault(a => a.ZipName == "Kerosene-ViceHook-modmenu-" + v + ".zip");
            Release txt = assets.FirstOrDefault(a => a.ZipName == "Kerosene-ViceHook-modmenu-" + v + ".txt");
            if (zip == null || txt == null || txt.ZipSize <= 0 || txt.ZipSize > 256 || !Regex.IsMatch(txt.Sha256, "^[a-f0-9]{64}$")) return null;
            byte[] data;
            using (var c = Updater.Client()) data = c.DownloadData(txt.ZipUrl);
            string sha;
            using (var h = System.Security.Cryptography.SHA256.Create())
                sha = BitConverter.ToString(h.ComputeHash(data)).Replace("-", "").ToLowerInvariant();
            if (sha != txt.Sha256) throw new InvalidDataException("SHA-256: " + txt.ZipName);
            string stamp = System.Text.Encoding.UTF8.GetString(data).Trim();
            if (!Regex.IsMatch(stamp, StampPattern)) throw new InvalidDataException(txt.ZipName);
            if (stamp == Installed(mods)) return null;
            // With official Kerosene, only a new ViceHook warrants a bundle offer.
            if (Kerosene.OfficialTag(mods).Length > 0 && HookPart(stamp) == HookPart(Installed(mods))) return null;
            return new Offer { Zip = zip, Stamp = stamp, Tag = tag };
        }

        static string HookPart(string stamp) { int i = stamp.IndexOf("vicehook="); return i < 0 ? "" : stamp.Substring(i); }

        /// A mods folder left aside by an install cut short goes back.
        internal static void Recover(string larp)
        {
            string mods = Path.Combine(larp, "mods"), backup = Path.Combine(larp, ".pasttelito-mods-backup");
            ChangeSet.Check(larp);
            if (!Directory.Exists(backup)) return;
            LarpVersions.PlainTree(backup);
            if (Directory.Exists(mods) || File.Exists(mods))
                throw new IOException(L.T("Hay dos carpetas de mods. Se conservan ambas. Revisa ", "Two mods folders found. Both kept. Check ") + backup);
            Directory.Move(backup, mods);
        }

        /// Downloads, checks and installs the offered menu into larp\mods, keeping the player's files.
        internal static void Install(Offer offer, string larp, CancellationToken stop, Action<int> progress)
        {
            string stage = LarpVersions.Stage();
            try
            {
                string zip = Path.Combine(stage, "menu.part"), extracted = Path.Combine(stage, "new");
                LarpVersions.Fetch(offer.Zip, zip, stop, progress);
                LarpVersions.Extract(zip, extracted, stop);
                string stamp = Path.Combine(extracted, Marker);
                if (!File.Exists(stamp) || File.ReadAllText(stamp).Trim() != offer.Stamp)
                    throw new InvalidDataException(L.T("El paquete del mod menu no coincide con su versión.", "The mod menu package does not match its version."));
                if (!File.Exists(Path.Combine(extracted, "ViceHook.dll")) || !File.Exists(Path.Combine(extracted, @"plugins\Kerosene.asi")))
                    throw new InvalidDataException(L.T("Paquete de mod menu incompleto.", "Incomplete mod menu package."));
                stop.ThrowIfCancellationRequested();
                Place(extracted, larp);
            }
            finally { try { LarpVersions.Clean(stage); } catch (Exception) { } }
        }

        internal static void Commit(string larp, Action<ChangeSet> apply)
        {
            Action check = delegate
            {
                if (!ViceX.Writable || !Game.SamePath(larp, Game.LarpDir) || Game.AnyGameRunning())
                    throw new IOException(L.T("Cierra el juego y comprueba la versión activa.", "Close the game and check the active version."));
            };
            check();
            ChangeSet.Run(larp, apply, check);
        }

        static void Place(string extracted, string larp)
        {
            string mods = Path.Combine(larp, "mods");
            LarpVersions.PlainTree(extracted);
            Commit(larp, changes =>
            {
                if (!ViceX.OwnHook(mods)) throw ModFiles.Conflict(Path.Combine(mods, "ViceHook.dll"));
                var menu = ModFiles.Legacy(mods, ModFiles.Menu, changes);
                bool hookOnly = Kerosene.KeepOfficial(mods, extracted);
                string hook = Path.Combine(extracted, "ViceHook.dll"), asi = Path.Combine(extracted, ModFiles.Asi);
                if (new FileInfo(hook).Length == 0 || (!hookOnly && new FileInfo(asi).Length == 0))
                    throw new InvalidDataException(extracted);
                if (!hookOnly)
                    Kerosene.Upgrade(menu, changes, mods, asi, Path.Combine(extracted, @"plugins\Kerosene"), Kerosene.OfficialTag(extracted));
                menu.Put(changes, "ViceHook.dll", hook, ViceX.Current(mods, "ViceHook.dll"));
                menu.Text(changes, "vicehook.sha256", menu.Expected("ViceHook.dll"));
                if (hookOnly)
                {
                    string old = Installed(mods), next = Installed(extracted);
                    if (Regex.IsMatch(old, StampPattern))
                        next = old.Substring(0, old.IndexOf("vicehook=", StringComparison.Ordinal)) + HookPart(next);
                    menu.Text(changes, Marker, next);
                    menu.Save(changes);
                    return;
                }
                string marker = Path.Combine(extracted, Marker);
                if (File.Exists(marker)) menu.Put(changes, Marker, marker);
                string licenses = Path.Combine(extracted, "licenses");
                if (Directory.Exists(licenses))
                    foreach (string file in Directory.GetFiles(licenses, "*", SearchOption.AllDirectories))
                        menu.Put(changes, file.Substring(extracted.Length + 1), file, null, true);
                menu.Save(changes);
            });
        }
    }

    public sealed partial class Ui
    {
        /// PLAY with the mod menu on (after the official Kerosene check, Kerosene.cs): a newer menu of ours is
        /// offered (a 5 s look at most; without internet, or slower, the game just starts).
        async void CheckOurMenuAndPlay(bool manual = false)
        {
            if (!manual && (!s.ModMenu || !Game.HasModMenu || s.Get("ModMenuAutoUpdates", "1") == "0" || LarpVersions.Active.StartsWith("custom:")))
            { CheckViceXAndPlay(); return; }
            if (!VersionIdle()) return;
            string dir = Game.LarpDir, mods = Game.ModsDir;
            versionBusy = true;
            MenuUpdate.Offer offer = null;
            try
            {
                Task<MenuUpdate.Offer> check = Task.Run(() => MenuUpdate.Check(mods));
                if (await Task.WhenAny(check, Task.Delay(5000)) == check && !check.IsFaulted) offer = check.Result;
                else { Task late = check.ContinueWith(t => { if (t.IsFaulted) t.Exception.Handle(e => true); }); }
            }
            catch (Exception) { }
            finally { versionBusy = false; }
            if (!w.IsVisible || !VersionIdle() || !Game.SamePath(dir, Game.LarpDir)) return;
            if (manual && offer == null)
            {
                Message("Kerosene", L.T("Hace falta un ViceHook nuevo y no se encontró el paquete compatible.", "A newer ViceHook is required and no compatible package was found."));
                return;
            }
            if (offer == null || (!manual && !s.ModMenu)) { CheckViceXAndPlay(); return; }
            if (manual)
            {
                Ask(L.T("Actualizar ViceHook y Kerosene", "Update ViceHook and Kerosene"),
                    L.T("Kerosene necesita un ViceHook nuevo. Se instalará el paquete del launcher y se guardará tu menú anterior.",
                        "Kerosene needs a newer ViceHook. The launcher package will be installed and your previous menu kept."),
                    L.T("Actualizar", "Update"), L.T("Cancelar", "Cancel"), () => InstallMenu(offer, dir, true), null);
                return;
            }
            Ask(L.T("Hay una versión nueva del mod menu", "A new version of the mod menu is out"),
                string.Format(L.T("El paquete de ViceHook y Kerosene viene con ItsNotPasttelito VI {0}. Se descarga de nuestra página de GitHub, se comprueba con su SHA-256 y se instala conservando tus ajustes del menú, trajes, marcadores y ubicaciones.\n\nSi eliges jugar sin actualizar, se te volverá a preguntar la próxima vez.",
                                    "The ViceHook and Kerosene package comes with ItsNotPasttelito VI {0}. It is downloaded from our GitHub page, checked against its SHA-256 and installed keeping your menu settings, outfits, bookmarks and places.\n\nIf you play without updating, you will be asked again next time."), offer.Tag),
                L.T("Actualizar y jugar", "Update and play"), L.T("Jugar sin actualizar", "Play without updating"),
                () => InstallMenu(offer, dir), () => CheckViceXAndPlay());
        }

        void InstallMenu(MenuUpdate.Offer offer, string dir, bool manual = false)
        {
            if (!VersionIdle()) return;
            versionBusy = true;
            larpStop = new CancellationTokenSource();
            CancellationTokenSource stop = larpStop;
            ShowProgress(L.T("Actualizando el mod menu", "Updating the mod menu"), L.T("Descargando el mod menu…", "Downloading the mod menu…"),
                         manual ? L.T("Se conserva tu menú anterior.", "Your previous menu is kept.") : L.T("Tus ajustes del menú, trajes, marcadores y ubicaciones se conservan. Al terminar se abre el juego.",
                             "Your menu settings, outfits, bookmarks and places are kept. When it ends the game opens."), offer.Zip.ZipSize);
            Task.Factory.StartNew(() => MenuUpdate.Install(offer, dir, stop.Token,
                n => w.Dispatcher.BeginInvoke(new Action(() => SetProgress(n >= 100 ? 99 : n)))))
                .ContinueWith(t => w.Dispatcher.BeginInvoke(new Action(() =>
                {
                    versionBusy = false;
                    larpStop = null;
                    HideProgress();
                    bool cancelled = stop.IsCancellationRequested;
                    stop.Dispose();
                    if (cancelled) return;
                    if (t.IsFaulted)
                        Message(L.T("No se pudo actualizar el mod menu", "The mod menu could not be updated"),
                                t.Exception.GetBaseException().Message);
                    else if (manual) BuildSettingsLater();
                    else CheckViceXAndPlay();
                })));
        }
    }
}
