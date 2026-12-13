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
        const string Baseline = "locations.sha256";
        const string LegacyLocations = "7ee2edeea740ecd0c12779084f3ce1f8d6e96c48544eb49e6bebde5fe4dc760a";
        static readonly string[] PlayerFiles = { "settings.ini", "state.ini", "outfits.ini", "bookmarks.txt", "locations_fixes.txt" };
        const string StampPattern = "^kerosene=[a-f0-9]{40} vicehook=[a-f0-9]{40}$";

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
            if (feed.Length == 0) return null;
            if (DateTime.UtcNow - lastLook >= TimeSpan.FromMinutes(20))
            {
                lastLook = DateTime.UtcNow;   // (before: a refusal counts too)
                lastRelease = (Dictionary<string, object>)LarpVersions.Json(feed);
            }
            if (lastRelease == null) return null;
            var release = lastRelease;
            string tag = Updater.Str(release, "tag_name"), v = tag.TrimStart('v', 'V');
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
            // An official Kerosene put in by the launcher (Kerosene.cs) is not replaced by ours: only a new ViceHook counts.
            if (Kerosene.OfficialTag(mods).Length > 0 && HookPart(stamp) == HookPart(Installed(mods))) return null;
            return new Offer { Zip = zip, Stamp = stamp, Tag = tag };
        }

        static string HookPart(string stamp) { int i = stamp.IndexOf("vicehook="); return i < 0 ? "" : stamp.Substring(i); }

        /// A mods folder left aside by an install cut short goes back.
        internal static void Recover(string larp)
        {
            string mods = Path.Combine(larp, "mods"), backup = Path.Combine(larp, ".pasttelito-mods-backup");
            if (!Directory.Exists(backup)) return;
            LarpVersions.PlainTree(backup);
            if (Directory.Exists(mods)) LarpVersions.Clean(backup);
            else Directory.Move(backup, mods);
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

        static void Place(string extracted, string larp)
        {
            string mods = Path.Combine(larp, "mods");
            LarpVersions.PlainPath(larp);
            Recover(larp);
            string backup = Path.Combine(larp, ".pasttelito-mods-backup");
            string next = Path.Combine(larp, ".pasttelito-mods-" + Guid.NewGuid().ToString("N"));
            try
            {
                if (Directory.Exists(mods)) LarpVersions.CopyTree(mods, next);
                LarpVersions.CopyTree(extracted, next);
                // The package says which Kerosene it has: an official one (its stamp) or ours (none: an old stamp goes).
                if (!File.Exists(Path.Combine(extracted, Kerosene.OfficialStamp)) && File.Exists(Path.Combine(next, Kerosene.OfficialStamp)))
                    File.Delete(Path.Combine(next, Kerosene.OfficialStamp));
                string rel = @"plugins\Kerosene";
                string original = Path.Combine(mods, rel), target = Path.Combine(next, rel);
                Directory.CreateDirectory(target);
                foreach (string f in PlayerFiles)
                    if (File.Exists(Path.Combine(original, f))) File.Copy(Path.Combine(original, f), Path.Combine(target, f), true);
                // locations.txt: the player's own places stay (when they changed the file the menu came with).
                string locations = Path.Combine(original, "locations.txt"), incoming = Path.Combine(target, "locations.txt");
                string baseline = Path.Combine(mods, Baseline);
                string oldHash = File.Exists(baseline) ? File.ReadAllText(baseline).Trim() : LegacyLocations;
                if (File.Exists(incoming)) File.WriteAllText(Path.Combine(next, Baseline), Updater.Sha256Of(incoming));
                if (File.Exists(locations) && Updater.Sha256Of(locations) != oldHash) File.Copy(locations, incoming, true);
                if (Game.AnyGameRunning()) throw new IOException(L.T("El juego está abierto.", "The game is open."));
                if (Directory.Exists(mods)) Directory.Move(mods, backup);
                try { Directory.Move(next, mods); }
                catch { if (Directory.Exists(backup)) Directory.Move(backup, mods); throw; }
                // In place now: an old copy that will not go is not a failure (Recover clears it next time).
                try { LarpVersions.Clean(backup); } catch (Exception) { }
            }
            finally { try { LarpVersions.Clean(next); } catch (Exception) { } }
        }
    }

    public sealed partial class Ui
    {
        /// PLAY with the mod menu on (after the official Kerosene check, Kerosene.cs): a newer menu of ours is
        /// offered (a 5 s look at most; without internet, or slower, the game just starts).
        async void CheckOurMenuAndPlay()
        {
            if (!s.ModMenu || !Game.HasModMenu || s.Get("ModMenuAutoUpdates", "1") == "0" || LarpVersions.Active.StartsWith("custom:"))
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
            if (offer == null || !s.ModMenu) { CheckViceXAndPlay(); return; }
            Ask(L.T("Hay una versión nueva del mod menu", "A new version of the mod menu is out"),
                string.Format(L.T("Viene con ItsNotPasttelito VI {0}. Se descarga de nuestra página de GitHub, se comprueba con su SHA-256 y se instala conservando tus ajustes del menú, trajes, marcadores y ubicaciones.\n\nSi eliges jugar sin actualizar, se te volverá a preguntar la próxima vez.",
                                    "It comes with ItsNotPasttelito VI {0}. It is downloaded from our GitHub page, checked against its SHA-256 and installed keeping your menu settings, outfits, bookmarks and places.\n\nIf you play without updating, you will be asked again next time."), offer.Tag),
                L.T("Actualizar y jugar", "Update and play"), L.T("Jugar sin actualizar", "Play without updating"),
                () => InstallMenu(offer, dir), () => CheckViceXAndPlay());
        }

        void InstallMenu(MenuUpdate.Offer offer, string dir)
        {
            if (!VersionIdle()) return;
            versionBusy = true;
            larpStop = new CancellationTokenSource();
            CancellationTokenSource stop = larpStop;
            ShowProgress(L.T("Actualizando el mod menu", "Updating the mod menu"), L.T("Descargando el mod menu…", "Downloading the mod menu…"),
                         L.T("Tus ajustes del menú, trajes, marcadores y ubicaciones se conservan. Al terminar se abre el juego.",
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
                                t.Exception.GetBaseException().Message + L.T("\n\nEl mod menu sigue como estaba. Pulsa JUGAR para jugar con él.", "\n\nThe mod menu stays as it was. Press PLAY to play with it."));
                    else CheckViceXAndPlay();
                })));
        }
    }
}
