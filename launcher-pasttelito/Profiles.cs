// ItsNotPasttelito VI - profiles: up to five players (or ways to play) on one PC, each with its own saves,
// backups, mod menu switches and play time. <home>\profiles\<n>\ (n = 1..5, never a live one's again):
// profile.ini (name, color, created, avatar), avatar.png, data\ (larp's LARP_DATA_DIR) and copias-partidas\.
// The per-profile keys stay in the launcher's settings.ini as P<n>.<key> (one file, written in one step).
// The shader cache, the logs and everything else are common. A name is only text to show: never in a path.
using System;
using System.IO;
using System.Linq;
using System.Globalization;
using System.Collections.Generic;
using System.Windows.Media.Imaging;
using System.Windows;
using System.Windows.Media;
using Microsoft.VisualBasic.FileIO;

namespace Pasttelito
{
    internal sealed class PlayerProfile
    {
        internal int Id;
        internal string Name, Color, Created, Avatar;
        internal string Dir { get { return Profiles.DirectoryFor(Id); } }
        internal void Write()
        {
            Profiles.Atomic(Path.Combine(Dir, "profile.ini"), "name=" + Name + "\r\ncolor=" + Color +
                "\r\ncreated=" + Created + "\r\navatar=" + Avatar + "\r\n");
        }
    }

    internal static class Profiles
    {
        internal static readonly string[] Keys = { "ModMenu", "ModMenuPlayNotice", "ViceX", "Homestead", "ViceXSkip", "VodkaNrSkip", "ComponentsSkip", "ModsOn", "ModsOff", "PlayedSeconds", "LastPlayed" };
        static readonly string[] Colors = { "#944567", "#346B80", "#70569C", "#39735E", "#96512E" };
        internal static string Root { get { return Path.Combine(Settings.Home, "profiles"); } }
        /// Why profiles are not in use (Active 0: the folders of before), or "".
        internal static string Notice = "";
        /// What the migration moved ("from → to" lines).
        internal static string Moves = "";
        /// The profile in use; 0: no profiles (the folders of before: <home>\larp\data, <home>\copias-partidas).
        internal static int Active;

        internal static string DirectoryFor(int id)
        {
            if (id < 1 || id > 5) throw new ArgumentException(L.T("Número de perfil no válido.", "Invalid profile number."));
            string path = Path.Combine(Root, id.ToString(CultureInfo.InvariantCulture));
            LarpVersions.PlainPath(path);
            return path;
        }
        // (No checks here: read at every turn; Initialize checked the folders.)
        static string Own { get { return Path.Combine(Root, Active.ToString(CultureInfo.InvariantCulture)); } }
        internal static string Data { get { return Active == 0 ? Path.Combine(Game.LarpHome, "data") : Path.Combine(Own, "data"); } }
        internal static string Backups { get { return Path.Combine(Active == 0 ? Settings.Home : Own, "copias-partidas"); } }

        /// A per-profile key of any profile, the active one or not (play time in the picker).
        internal static string ValueOf(Settings s, int id, string key, string def)
        {
            return s.RawGet("P" + id.ToString(CultureInfo.InvariantCulture) + "." + key, def);
        }
        /// The key as settings.ini keeps it: P<active>.<key> for a per-profile one.
        internal static string Key(string key)
        {
            return Active != 0 && Keys.Contains(key, StringComparer.OrdinalIgnoreCase) ? "P" + Active.ToString(CultureInfo.InvariantCulture) + "." + key : key;
        }
        internal static void Atomic(string path, string content)
        {
            string tmp = path + "." + Guid.NewGuid().ToString("N");
            File.WriteAllText(tmp, content);
            try { if (File.Exists(path)) File.Replace(tmp, path, null); else File.Move(tmp, path); }
            finally { if (File.Exists(tmp)) File.Delete(tmp); }
        }
        static string Name(string value)
        {
            string clean = (value ?? "").Trim();
            if (clean.Length == 0 || new StringInfo(clean).LengthInTextElements > 24 || clean.Any(c => char.IsControl(c) || char.GetUnicodeCategory(c) == UnicodeCategory.LineSeparator || char.GetUnicodeCategory(c) == UnicodeCategory.ParagraphSeparator))
                throw new ArgumentException(L.T("Escribe un nombre de entre 1 y 24 caracteres en una sola línea.", "Enter a name of 1 to 24 characters on one line."));
            return clean;
        }
        static string DefaultName(int id) { return L.T("Jugador ", "Player ") + id.ToString(CultureInfo.InvariantCulture); }

        internal static PlayerProfile Read(int id)
        {
            string file = Path.Combine(DirectoryFor(id), "profile.ini");
            if (SharedSettings.Linked(file)) throw new IOException(L.T("Perfil inaccesible.", "Profile unavailable."));
            var p = new PlayerProfile { Id = id, Name = DefaultName(id), Color = Colors[id - 1], Created = "", Avatar = "" };
            foreach (string line in File.ReadAllLines(file))
            {
                int split = line.IndexOf('=');
                if (split < 1) continue;
                string value = line.Substring(split + 1);
                switch (line.Substring(0, split))
                {
                    // (A name edited by hand that is not valid: the default one, the profile still there.)
                    case "name": try { p.Name = Name(value); } catch (ArgumentException) { } break;
                    case "color": if (Colors.Contains(value)) p.Color = value; break;
                    case "created": p.Created = value; break;
                    case "avatar": if (value == "avatar.png" && File.Exists(Path.Combine(DirectoryFor(id), value))) p.Avatar = value; break;
                }
            }
            // A damaged profile.ini (its avatar line lost) keeps the photo: avatar.png is only there while it has
            // one (removing the photo deletes the file).
            string photo = Path.Combine(DirectoryFor(id), "avatar.png");
            if (p.Avatar.Length == 0 && File.Exists(photo) && !SharedSettings.Linked(photo)) p.Avatar = "avatar.png";
            return p;
        }
        /// The profiles there are (one that cannot be read is left out).
        internal static List<PlayerProfile> All()
        {
            var list = new List<PlayerProfile>();
            for (int i = 1; i <= 5; i++)
            {
                try { if (File.Exists(Path.Combine(DirectoryFor(i), "profile.ini"))) list.Add(Read(i)); }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
            }
            return list;
        }
        static PlayerProfile Create(int id, string name)
        {
            var p = new PlayerProfile { Id = id, Name = Name(name), Color = Colors[id - 1], Created = DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture), Avatar = "" };
            Directory.CreateDirectory(p.Dir);
            p.Write();
            return p;
        }
        static void Closed()
        {
            if (Game.AnyGameRunning()) throw new IOException(L.T("Cierra el juego para continuar.", "Close the game to continue."));
        }
        static void Ready()
        {
            if (Active == 0) throw new IOException(Notice.Length > 0 ? Notice : L.T("Los perfiles no están disponibles.", "Profiles are not available."));
        }

        // ---- Migration (once, from a launcher without profiles) ----------------------------------------

        /// Any file at all in the folder (links refused: never counted through one).
        static bool HasFiles(string dir)
        {
            LarpVersions.PlainTree(dir);
            return Directory.EnumerateFiles(dir, "*", System.IO.SearchOption.AllDirectories).Any();
        }
        /// Both there: the one with nothing in it (only empty folders) goes, so the other one can take its place.
        static void Clear(string from, string to)
        {
            if (!Directory.Exists(from) || !Directory.Exists(to)) return;
            if (!HasFiles(to)) { Directory.Delete(to, true); return; }
            if (!HasFiles(from)) { Directory.Delete(from, true); return; }
            throw new IOException(L.T("Hay partidas en los dos sitios: ", "There are saves in both places: ") + from + " / " + to);
        }

        /// At each start, before the window: the profile in use, after moving the folders of before into
        /// profile 1 the first time (<home>\larp\data → profiles\1\data, <home>\copias-partidas →
        /// profiles\1\copias-partidas, same volume: a rename, nothing copied or deleted). profiles\.migrating
        /// says it is under way: "move" (finish it) or "rollback" (put everything back where it was). Every
        /// step can be done again. On failure the folders of before stay in use (Active 0, Notice says why).
        internal static void Initialize(Settings s)
        {
            Active = 0;
            Notice = "";
            string marker = Path.Combine(Root, ".migrating");
            LarpVersions.PlainPath(Root);
            if (File.Exists(marker) || !Enumerable.Range(1, 5).Any(i => Directory.Exists(DirectoryFor(i))))
            {
                if (Game.AnyGameRunning())
                {
                    Notice = L.T("Los perfiles se activarán cuando cierres el juego y vuelvas a abrir el launcher.", "Profiles will be set up once you close the game and open the launcher again.");
                    return;
                }
                Directory.CreateDirectory(Root);
                LarpVersions.PlainPath(Root);
                if (!File.Exists(marker)) Atomic(marker, "move");
                if (SharedSettings.Linked(marker)) throw new IOException(L.T("Archivo enlazado: ", "Linked file: ") + marker);
                string first = DirectoryFor(1);
                string[] old = { Path.Combine(Game.LarpHome, "data"), Path.Combine(Settings.Home, "copias-partidas") };
                string[] dest = { Path.Combine(first, "data"), Path.Combine(first, "copias-partidas") };
                try
                {
                    if (File.ReadAllText(marker).Trim() == "rollback")
                        throw new IOException(L.T("Se deshizo una migración que no terminó.", "A migration that did not finish was undone."));
                    Directory.CreateDirectory(first);
                    for (int i = 0; i < old.Length; i++)
                    {
                        LarpVersions.PlainPath(old[i]); LarpVersions.PlainPath(dest[i]);
                        if (!Directory.Exists(old[i])) continue;
                        Clear(old[i], dest[i]);
                        if (!Directory.Exists(old[i])) continue;
                        Directory.Move(old[i], dest[i]);
                        Moves += old[i] + " → " + dest[i] + Environment.NewLine;
                    }
                    if (!File.Exists(Path.Combine(first, "profile.ini"))) Create(1, DefaultName(1));
                    foreach (string k in Keys)
                        if (s.RawHas(k) && !s.RawHas("P1." + k)) s.RawSet("P1." + k, s.RawGet(k, ""));
                    s.RawSet("Profile", "1");
                    s.Save();
                    File.Delete(marker);
                }
                catch (Exception e)
                {
                    // Back as it was (the marker says so until it is done: cut short, the next start goes on with it).
                    Atomic(marker, "rollback");
                    for (int i = 0; i < old.Length; i++)
                    {
                        if (!Directory.Exists(dest[i])) continue;
                        LarpVersions.PlainPath(dest[i]); LarpVersions.PlainPath(old[i]);
                        // (Files in both: both stay where they are, nothing deleted; the other folder is still put back.)
                        try { Clear(dest[i], old[i]); }
                        catch (IOException) { continue; }
                        if (Directory.Exists(old[i])) continue;
                        Directory.CreateDirectory(Path.GetDirectoryName(old[i]));
                        Directory.Move(dest[i], old[i]);
                        Moves += dest[i] + " → " + old[i] + " (" + L.T("deshecho", "undone") + ")" + Environment.NewLine;
                    }
                    // Undone: the next start tries again.
                    Atomic(marker, "move");
                    Notice = L.T("Se siguen usando las carpetas de antes (no se perdió nada). ", "The previous folders are still in use (nothing was lost). ") + e.Message;
                    return;
                }
            }
            // A profile folder whose profile.ini is gone (an add cut short, a file deleted): written again, so its
            // saves do not go unseen and its number is not taken by a profile nobody can see (QA: even when others exist).
            for (int i = 1; i <= 5; i++)
                try
                {
                    if (!Directory.Exists(DirectoryFor(i))) continue;
                    string ini = Path.Combine(DirectoryFor(i), "profile.ini");
                    // A folder where the file goes (made by hand, a sync tool): set aside as it is, nothing in it
                    // deleted, and the file written again (QA-INFORME: the profile was left out of the list).
                    if (Directory.Exists(ini) && !SharedSettings.Linked(ini))
                    {
                        string aside = ini + ".bad-" + DateTime.Now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture);
                        for (int n = 2; Directory.Exists(aside) || File.Exists(aside); n++) aside = ini + ".bad-" + DateTime.Now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture) + "-" + n;
                        Directory.Move(ini, aside);
                    }
                    if (!File.Exists(ini) && !Directory.Exists(ini)) Create(i, DefaultName(i));
                }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
            var all = All();
            if (all.Count == 0) throw new IOException(L.T("No se encontró ningún perfil válido.", "No valid profile was found."));
            int id;
            if (!int.TryParse(s.RawGet("Profile", ""), NumberStyles.None, CultureInfo.InvariantCulture, out id) || all.All(p => p.Id != id)) id = all[0].Id;
            // Keys of before still there (a save that did not happen, an older launcher opened since): the active profile's.
            string own = "P" + id.ToString(CultureInfo.InvariantCulture) + ".";
            foreach (string k in Keys)
                if (s.RawHas(k))
                {
                    if (!s.RawHas(own + k)) s.RawSet(own + k, s.RawGet(k, ""));
                    s.RawRemove(k);
                }
            s.RawSet("Profile", id.ToString(CultureInfo.InvariantCulture));
            Active = id;
            try { s.Save(); } catch (Exception) { }
        }

        // ---- Changes ---------------------------------------------------------------------------------

        /// Changes when what is kept by profile number no longer is of the same profiles (undo).
        internal static int Revision;

        internal static void Add(Settings s, string name)
        {
            Revision++;
            Ready();
            Closed();   // (nothing about profiles changes while the game runs)
            string clean = Name(name);
            int id = Enumerable.Range(1, 5).FirstOrDefault(i => !Directory.Exists(DirectoryFor(i)));
            if (id == 0) throw new IOException(L.T("Ya hay cinco perfiles.", "There are already five profiles."));
            // A new profile starts from zero: no saves, mod menu and ViceX off.
            var copy = s.Copy();
            copy.RemovePrefix("P" + id.ToString(CultureInfo.InvariantCulture) + ".");
            ProConsole.Forget(copy, id);
            try
            {
                Create(id, clean);
                ProConsole.Inherit(copy, id);
                copy.Save(true);
                s.ReplaceValues(copy);
            }
            catch
            {
                if (Directory.Exists(DirectoryFor(id))) LarpVersions.Clean(DirectoryFor(id));
                throw;
            }
            AppLog.Write("perfil creado / profile made: " + id);
        }
        internal static void Use(Settings s, int id)
        {
            Ready();
            Closed();
            Read(id);
            int before = Active;
            Active = id;
            s.RawSet("Profile", id.ToString(CultureInfo.InvariantCulture));
            try { ViceX.Sync(s, s.Save); }
            catch
            {
                Active = before;
                s.RawSet("Profile", before.ToString(CultureInfo.InvariantCulture));
                throw;
            }
            AppLog.Write("perfil en uso / profile in use: " + id);
        }
        internal static void Rename(int id, string name) { Closed(); var p = Read(id); p.Name = Name(name); p.Write(); }
        /// To the Recycle Bin, never the last one, nothing through a link (refused if there is one inside).
        internal static void Delete(Settings s, int id)
        {
            CanDelete(id);
            Remove(s, id);
            AppLog.Write("perfil eliminado / profile deleted: " + id);
        }

        /// Where the saves of deleted profiles are kept (Delete keeping them): <home>\partidas-de-perfiles-eliminados.
        internal static string KeptSaves { get { return Path.Combine(Settings.Home, "partidas-de-perfiles-eliminados"); } }

        /// Whether the profile has saves of its own (the choice of keeping them is only offered then).
        internal static bool HasSaves(int id)
        {
            // (An import cut short first: its saves back in place, or the profile would look as if it had none.)
            try { string data = Path.Combine(DirectoryFor(id), "data"); if (!Game.AnyGameRunning()) SaveTools.Recover(data); return SaveTools.HasSaves(data); }
            catch (Exception) { return false; }
        }

        /// The same as Delete, its saves exported first (as Export save does) to
        /// <home>\partidas-de-perfiles-eliminados\<name>-<date>.zip and that zip read back. If any of it fails
        /// nothing is deleted. The zip's path ("" when the profile had no saves).
        internal static string DeleteKeepingSaves(Settings s, int id)
        {
            PlayerProfile p = CanDelete(id);
            string zip = "";
            if (HasSaves(id))
            {
                bool several;
                if (SaveTools.StoryPlayer(Path.Combine(p.Dir, "data", SharedSettings.Title, "saves"), out several) == null)
                    throw new IOException(L.T("Sus partidas están dañadas y la copia no se podría importar después: no se borra nada. Si aun así quieres eliminarlo, elige no guardarlas.", "Its saves are damaged and the copy could not be imported later: nothing is deleted. If you still want to delete it, choose not to keep them."));
                string dir = KeptSaves;
                Directory.CreateDirectory(dir);
                LarpVersions.PlainPath(dir);
                if (SharedSettings.Linked(dir)) throw new IOException(L.T("Carpeta enlazada: ", "Linked folder: ") + dir);
                // The name only as text in the file's name: letters, digits, spaces, - and _ (else "perfil-<n>").
                string safe = new string(p.Name.Where(c => char.IsLetterOrDigit(c) || c == ' ' || c == '-' || c == '_').ToArray()).Trim();
                if (safe.Length == 0) safe = L.T("perfil-", "profile-") + id.ToString(CultureInfo.InvariantCulture);
                string stem = safe + "-" + DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss", CultureInfo.InvariantCulture);
                zip = Path.Combine(dir, stem + ".zip");
                for (int n = 2; File.Exists(zip) || Directory.Exists(zip); n++) zip = Path.Combine(dir, stem + "-" + n.ToString(CultureInfo.InvariantCulture) + ".zip");
                int files = SaveTools.Export(Path.Combine(p.Dir, "data"), zip);
                // Read back: ours, whole, as many files as were written; else it goes and nothing is deleted.
                int read;
                try { SaveTools.Check(zip, out read); }
                catch (Exception e) { TryDelete(zip); throw new IOException(L.T("La copia de sus partidas no se pudo comprobar: no se borra nada. ", "The copy of its saves could not be checked: nothing is deleted. ") + e.Message); }
                if (read != files) { TryDelete(zip); throw new IOException(L.T("La copia de sus partidas está incompleta: no se borra nada.", "The copy of its saves is incomplete: nothing is deleted.")); }
            }
            Remove(s, id);
            AppLog.Write("perfil eliminado / profile deleted: " + id + (zip.Length > 0 ? " (partidas guardadas / saves kept)" : ""));
            return zip;
        }

        static void TryDelete(string file) { try { File.Delete(file); } catch (Exception) { } }

        /// What Delete checks first (nothing changed yet): profiles in use, the game closed, not the last one, no link inside.
        static PlayerProfile CanDelete(int id)
        {
            Ready();
            var p = Read(id);
            Closed();
            if (!All().Any(x => x.Id != id)) throw new IOException(L.T("Conserva al menos un perfil.", "Keep at least one profile."));
            try { LarpVersions.PlainTree(p.Dir); }
            catch (IOException e) { throw new IOException(L.T("Dentro del perfil hay una carpeta enlazada: no se borra nada. ", "There is a linked folder inside the profile: nothing is deleted. ") + e.Message); }
            // An import cut short whose saves could not be put back: never thrown away with the profile.
            SaveTools.Recover(Path.Combine(p.Dir, "data"));
            if (SaveTools.Pending(Path.Combine(p.Dir, "data")))
                throw new IOException(L.T("Una importación quedó a medias en este perfil y sus partidas no se pudieron recuperar (carpeta saves.replaced): no se borra nada.", "An import was cut short in this profile and its saves could not be put back (folder saves.replaced): nothing is deleted."));
            return p;
        }

        static void Remove(Settings s, int id)
        {
            Closed();   // (checked again: an export can take a while)
            var next = All().FirstOrDefault(x => x.Id != id);
            if (next == null) throw new IOException(L.T("Conserva al menos un perfil.", "Keep at least one profile."));
            string dir = DirectoryFor(id);
            UserMods.Leaving(id);
            Revision++;
            FileSystem.DeleteDirectory(dir, UIOption.OnlyErrorDialogs, RecycleOption.SendToRecycleBin, UICancelOption.ThrowException);
            bool switched = id == Active;
            if (switched) { Active = next.Id; s.RawSet("Profile", Active.ToString(CultureInfo.InvariantCulture)); }
            s.RemovePrefix("P" + id.ToString(CultureInfo.InvariantCulture) + ".");
            ProConsole.Forget(s, id);
            s.Save();
            // Deletion has already succeeded. A blocked sync is retried before play.
            if (switched)
                try { ViceX.Sync(s); } catch (Exception e) { AppLog.Write("Mods: " + e.Message); }
        }
        /// The profile's photo: a real image (PNG, JPG, BMP, GIF...) up to 20 MB, square-cropped from its centre
        /// and made 256x256 PNG. "": back to the initials.
        internal static void Photo(int id, string file)
        {
            Closed();
            var p = Read(id);
            string target = Path.Combine(p.Dir, "avatar.png");
            if (File.Exists(target) && SharedSettings.Linked(target)) throw new IOException(L.T("Archivo enlazado: ", "Linked file: ") + target);
            // (The file goes first: Read gives a photo back to a profile whose avatar.png is still there.)
            if (string.IsNullOrEmpty(file)) { if (File.Exists(target)) File.Delete(target); p.Avatar = ""; p.Write(); return; }
            if (!File.Exists(file)) throw new IOException(L.T("No se encuentra la imagen.", "The image is not found."));
            string tmp = target + "." + Guid.NewGuid().ToString("N");
            try
            {
                using (var stream = File.OpenRead(file))
                {
                    if (stream.Length > 20 * 1024 * 1024) throw new IOException(L.T("La imagen pesa más de 20 MB.", "The image is over 20 MB."));
                    try
                    {
                        var frame = BitmapDecoder.Create(stream, BitmapCreateOptions.DelayCreation, BitmapCacheOption.None).Frames[0];
                        int side = Math.Min(frame.PixelWidth, frame.PixelHeight);
                        if (side < 1 || (long)frame.PixelWidth * frame.PixelHeight > 64000000) throw new IOException(L.T("La imagen es demasiado grande.", "The image is too large."));
                        var crop = new CroppedBitmap(frame, new Int32Rect((frame.PixelWidth - side) / 2, (frame.PixelHeight - side) / 2, side, side));
                        var encoder = new PngBitmapEncoder();
                        encoder.Frames.Add(BitmapFrame.Create(new TransformedBitmap(crop, new ScaleTransform(256.0 / side, 256.0 / side))));
                        using (var output = File.Create(tmp)) encoder.Save(output);
                    }
                    catch (IOException) { throw; }
                    catch (Exception e)
                    {
                        // Not an image (a file renamed to .png), or one Windows cannot read.
                        if (e is OutOfMemoryException) throw;
                        throw new IOException(L.T("No es una imagen válida.", "It is not a valid image."));
                    }
                }
                if (File.Exists(target)) File.Replace(tmp, target, null); else File.Move(tmp, target);
                p.Avatar = "avatar.png";
                p.Write();
            }
            finally { if (File.Exists(tmp)) File.Delete(tmp); }
        }
    }
}
