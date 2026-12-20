// ItsNotPasttelito VI - the engines (emulators) the game can run on: larp (LarpVersions.cs), Vodka
// (skuza-oss/vodka) and the ones of the player's, each named by its GitHub repository ("owner/name"). All of them
// come from larp and take its command line and LARP_* variables; a package is looked at before it is used, and
// what it lacks is said. A version's id is "eng:<engine>:<tag>", beside larp's "bundled", "dl:" and "custom:".
//   <home>\engines\<engine>\versions\<tag>   the version: bin\<its .exe>, mods\, .pasttelito-engine (its receipt)
//   <home>\engines\<engine>\cache            its shader cache (never shared with another engine's)
//   <home>\engines\runtimes\                 NVIDIA's Streamline, for engines whose frame generation needs it
// The saves are the same for every engine (Handover keeps a copy before another one first opens them).
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;

namespace Pasttelito
{
    internal sealed class Engine
    {
        internal string Key, Name, Repo;
        internal bool Custom;
        internal bool IsLarp { get { return Key == "larp"; } }
        internal string Page { get { return "https://github.com/" + Repo; } }
    }

    internal static class Engines
    {
        internal static readonly Engine Larp = new Engine { Key = "larp", Name = "larp", Repo = "larp-more-better/larp-more-better" };
        internal static readonly Engine Vodka = new Engine { Key = "vodka", Name = "Vodka", Repo = "skuza-oss/vodka" };
        const string TagPattern = @"[A-Za-z0-9](?:[A-Za-z0-9._+-]{0,58}[A-Za-z0-9])?";
        static readonly Regex Id = new Regex("^eng:(vodka|c[0-9]{1,4}):(" + TagPattern + ")$");
        internal const string Receipt = ".pasttelito-engine";   // id, the .exe's name, the repository, "flat" when the launcher made its bin\
        internal const string VodkaTested = "0.7.5";             // the Vodka played with this launcher before it was published
        const string Marker = ".motor";                          // in a data folder: the engine that last used it (none: larp)
        const int KeptBackups = 5;

        internal static string Root { get { return Path.Combine(Settings.Home, "engines"); } }
        static string Versions(string key) { return Path.Combine(Root, key, "versions"); }

        // ---- Which ---------------------------------------------------------------------------------------

        /// The player's engines (settings `EngineRepo.c<n>=owner/name`), as added.
        internal static List<Engine> Custom(Settings s)
        {
            var list = new List<Engine>();
            if (s == null) return list;
            foreach (string key in s.Keys.ToList())
            {
                Match m = Regex.Match(key, @"^EngineRepo\.(c[0-9]{1,4})$");
                if (!m.Success) continue;
                string repo = CleanRepo(s.Get(key, ""));
                if (repo != null) list.Add(new Engine { Key = m.Groups[1].Value, Repo = repo, Name = repo.Substring(repo.IndexOf('/') + 1), Custom = true });
            }
            return list.OrderBy(e => int.Parse(e.Key.Substring(1))).ToList();
        }

        /// The engine of that key, or null.
        internal static Engine ByKey(string key)
        {
            if (key == "larp") return Larp;
            if (key == "vodka") return Vodka;
            return Custom(LarpVersions.Config).FirstOrDefault(e => e.Key == key);
        }

        internal static bool IsId(string id) { return id != null && Id.IsMatch(id); }
        internal static string KeyOf(string id) { Match m = Id.Match(id ?? ""); return m.Success ? m.Groups[1].Value : "larp"; }
        internal static string TagOf(string id) { Match m = Id.Match(id ?? ""); return m.Success ? m.Groups[2].Value : ""; }
        internal static string IdFor(Engine e, string tag) { return "eng:" + e.Key + ":" + tag; }

        /// A tag this launcher can make a folder of.
        internal static bool GoodTag(string tag)
        {
            return Regex.IsMatch(tag ?? "", "^" + TagPattern + "$") && !Regex.IsMatch(tag, @"^(CON|PRN|AUX|NUL|COM[1-9]|LPT[1-9])(\.|$)", RegexOptions.IgnoreCase);
        }

        /// The engine in use.
        internal static Engine Active { get { return ByKey(KeyOf(LarpVersions.Active)) ?? Larp; } }

        /// The Ultimate Edition Upgrade's id in the Xbox store, as Vodka's LARP_OWNED takes it. Vodka does not check
        /// the purchase: the player says they bought it. Only Vodka (larp and the custom engines: never set).
        internal const string UltimateId = "9PN4LLBR8RCH";
        internal static bool UltimateOwned(Settings s) { return Active.Key == "vodka" && s.Get("VodkaUltimate", "0") == "1"; }
        /// The Vintage Vice City Pack (the pre-order bonus), in the same way: its id in the Xbox store (the game asks for it).
        internal const string VintageId = "9PLVSSH8849X";
        internal static bool VintageOwned(Settings s) { return Active.Key == "vodka" && s.Get("VodkaVintage", "0") == "1"; }
        /// What LARP_OWNED gets: the ids of the add-ons the player says they own, separated by commas ("" for none).
        internal static string OwnedIds(Settings s)
        {
            var ids = new List<string>();
            if (UltimateOwned(s)) ids.Add(UltimateId);
            if (VintageOwned(s)) ids.Add(VintageId);
            return string.Join(",", ids);
        }

        /// "larp 1.3.1", "Vodka 0.7.0": the one in use, for texts.
        internal static string ActiveLabel { get { return Label(LarpVersions.Active); } }

        internal static string Label(string id)
        {
            Engine e = ByKey(KeyOf(id)) ?? Larp;
            string v = Game.LarpVersionIn(LarpVersions.PathFor(id));
            return e.Name + (v.Length > 0 ? " " + v : "");
        }

        internal static string PathFor(string id)
        {
            Match m = Id.Match(id ?? "");
            return m.Success && GoodTag(m.Groups[2].Value) ? Path.Combine(Versions(m.Groups[1].Value), m.Groups[2].Value) : "";
        }

        /// A version's receipt (its lines), or null: not a folder of an engine's.
        internal static string[] ReceiptOf(string dir)
        {
            if (string.IsNullOrEmpty(dir)) return null;
            try
            {
                string f = Path.Combine(dir, Receipt);
                if (!File.Exists(f) || new FileInfo(f).Length > 2048) return null;
                string[] lines = File.ReadAllLines(f);
                return lines.Length >= 4 && IsId(lines[0]) && GoodExe(lines[1]) ? lines : null;
            }
            catch (Exception) { return null; }
        }

        static bool GoodExe(string name) { return Regex.IsMatch(name ?? "", @"^[A-Za-z0-9][A-Za-z0-9 ._-]{0,60}\.exe$", RegexOptions.IgnoreCase); }

        /// The .exe of that version's folder: an engine's by its receipt, else larp's.
        internal static string ExeIn(string dir)
        {
            string[] r = ReceiptOf(dir);
            return Path.Combine(dir ?? "", "bin", r != null ? r[1] : "larp.exe");
        }

        /// The version in that folder by its receipt's tag ("v0.7.0": "0.7.0"), or null when it is no engine's.
        internal static string VersionIn(string dir)
        {
            string[] r = ReceiptOf(dir);
            return r == null ? null : Regex.Replace(TagOf(r[0]), "^[vV](?=[0-9])", "");
        }

        internal static bool Installed(string id)
        {
            string dir = PathFor(id);
            if (dir.Length == 0 || ByKey(KeyOf(id)) == null) return false;
            string[] r = ReceiptOf(dir);
            if (r == null || r[0] != id || !File.Exists(Path.Combine(dir, "bin", r[1]))) return false;
            try { LarpVersions.PlainPath(dir); return true; }
            catch (IOException) { return false; }
            catch (UnauthorizedAccessException) { return false; }
        }

        /// The installed versions of an engine, newest first.
        internal static List<string> Local(string key)
        {
            var list = new List<string>();
            try
            {
                if (Directory.Exists(Versions(key)))
                    foreach (string d in Directory.GetDirectories(Versions(key)))
                    {
                        string id = "eng:" + key + ":" + Path.GetFileName(d);
                        if (Installed(id)) list.Add(id);
                    }
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            list.Sort((a, b) => Compare(TagOf(b), TagOf(a)));
            return list;
        }

        internal static string CacheDir(string key) { return ShaderFolder.Current(key); }

        /// The names (no ".exe") of every engine's program here, and of the known ones: what "the game is open" looks for.
        internal static HashSet<string> ProcessNames()
        {
            var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "larp", "victory", "vodka", "tequila" };
            try
            {
                if (Directory.Exists(Root))
                    foreach (string engine in Directory.GetDirectories(Root))
                    {
                        try
                        {
                            string versions = Path.Combine(engine, "versions");
                            if (!Directory.Exists(versions)) continue;
                            foreach (string d in Directory.GetDirectories(versions))
                            {
                                string[] r = ReceiptOf(d);
                                if (r != null) names.Add(Path.GetFileNameWithoutExtension(r[1]));
                            }
                        }
                        catch (Exception) { }   // (one that cannot be read does not hide the others)
                    }
            }
            catch (Exception) { }
            return names;
        }

        // ---- The player's repositories ---------------------------------------------------------------------

        /// "owner/name" out of what was pasted (a link to any page of the repository, or "owner/name"), or null.
        internal static string CleanRepo(string text)
        {
            text = (text ?? "").Trim().Trim('"', '<', '>');
            Match m = Regex.Match(text, @"^(?:(?:https?://)?(?:www\.)?github\.com/)?([A-Za-z0-9](?:[A-Za-z0-9-]{0,38}))/([A-Za-z0-9_.-]{1,100}?)(?:\.git)?(?:[/?#].*)?$", RegexOptions.IgnoreCase);
            if (!m.Success || m.Groups[2].Value.Trim('.').Length == 0) return null;
            return m.Groups[1].Value + "/" + m.Groups[2].Value;
        }

        internal sealed class Found { internal string Repo, About = "", Latest, Error; internal long Bytes; }

        /// Looks at a repository before it is added: is it there, has it Windows packages that can be checked? Nothing is downloaded.
        internal static Found Check(string text, Settings s, string variant)
        {
            var f = new Found { Repo = CleanRepo(text) };
            if (f.Repo == null)
            {
                f.Error = L.T("Eso no es un repositorio de GitHub. Pega su enlace, por ejemplo https://github.com/usuario/proyecto.",
                              "That is not a GitHub repository. Paste its link, for example https://github.com/user/project.");
                return f;
            }
            try
            {
                string body = LarpVersions.Get("https://api.github.com/repos/" + f.Repo, TimeSpan.FromMinutes(2), TimeSpan.Zero);
                if (body == null)
                {
                    f.Error = L.T("GitHub no encuentra ese repositorio: no existe, es privado o cambió de nombre.", "GitHub does not find that repository: it does not exist, is private or was renamed.");
                    return f;
                }
                var repo = (Dictionary<string, object>)LarpVersions.Read(body);
                string full = CleanRepo(Updater.Str(repo, "full_name"));
                if (full != null) f.Repo = full;   // (as GitHub writes it; a renamed one by its name now)
                f.About = Updater.Str(repo, "description");
                if (f.Repo.Equals(Larp.Repo, StringComparison.OrdinalIgnoreCase) || f.Repo.Equals(Vodka.Repo, StringComparison.OrdinalIgnoreCase))
                {
                    f.Error = L.T("Ese motor ya está en el launcher: elígelo arriba.", "That engine is already in the launcher: choose it above.");
                    return f;
                }
                if (Custom(s).Any(e => e.Repo.Equals(f.Repo, StringComparison.OrdinalIgnoreCase)))
                {
                    f.Error = L.T("Ese repositorio ya está en tu lista.", "That repository is already in your list.");
                    return f;
                }
                var list = Catalogue(new Engine { Key = "new", Name = f.Repo, Repo = f.Repo, Custom = true });
                if (list.Count == 0)
                {
                    f.Error = L.T("Ese repositorio no tiene versiones publicadas (Releases) para descargar.", "That repository has no published versions (Releases) to download.");
                    return f;
                }
                LarpVersions.Entry best = Newest(list, variant) ?? list.FirstOrDefault(e => Asset(e, variant) != null);
                string other = variant == "amd" ? "nvidia" : "amd";
                if (best == null && list.Any(e => Asset(e, other) != null))
                {
                    f.Error = string.Format(L.T("Sus paquetes son solo para gráficas {0}, y la tuya no lo es.", "Its packages are only for {0} cards, and yours is not one."), other == "amd" ? "AMD" : "NVIDIA");
                    return f;
                }
                if (best == null)
                {
                    f.Error = L.T("Ninguna de sus versiones tiene un paquete .zip para Windows con su huella SHA-256, y sin ella el launcher no instala nada.",
                                  "None of its versions has a .zip package for Windows with its SHA-256, and the launcher installs nothing without it.");
                    return f;
                }
                f.Latest = best.Tag;
                f.Bytes = Asset(best, variant).ZipSize;
            }
            catch (LarpVersions.RateLimited e) { f.Error = e.Message; }
            catch (LarpVersions.Blocked e) { f.Error = e.Message; }
            catch (Exception e) { f.Error = L.T("No se pudo consultar GitHub: ", "GitHub could not be reached: ") + e.Message; }
            finally { LarpVersions.SaveCache(); }
            return f;
        }

        /// Adds a checked repository; its engine (automatic updates off), or throws.
        internal static Engine Add(Settings s, string repo)
        {
            int n;
            // A number is never used twice: what another engine left under its own (settings, cache) stays apart.
            if (!int.TryParse(s.Get("EngineNext", "1"), out n) || n < 1) n = 1;
            while (s.Has("EngineRepo.c" + n) || Directory.Exists(Path.Combine(Root, "c" + n))) n++;
            if (n > 9999) throw new InvalidOperationException("EngineNext");
            string key = "c" + n;
            s.Set("EngineNext", (n + 1).ToString(CultureInfo.InvariantCulture));
            s.Set("EngineRepo." + key, repo);
            s.Set("EngineAuto." + key, "0");
            try { s.Save(); }
            catch (Exception) { s.Remove("EngineRepo." + key); s.Remove("EngineAuto." + key); throw; }
            return new Engine { Key = key, Repo = repo, Name = repo.Substring(repo.IndexOf('/') + 1), Custom = true };
        }

        /// Takes one of the player's engines out, with its downloaded versions and its shader cache. Not the one in use. An error, or null.
        internal static string Forget(Settings s, Engine e)
        {
            if (!e.Custom) return L.T("Ese motor no se puede quitar.", "That engine cannot be removed.");
            if (KeyOf(LarpVersions.Active) == e.Key) return L.T("Es el motor que usas: cambia a otro antes.", "It is the engine in use: change to another first.");
            try { LarpVersions.Archive(Path.Combine(Root, e.Key)); }
            catch (Exception x) { return L.T("No se pudo borrar: ", "It could not be deleted: ") + x.Message; }
            foreach (string k in new[] { "EngineRepo.", "EngineAuto.", "EngineSkip.", "EngineLast.", ShaderFolder.Prefix }) s.Remove(k + e.Key);
            if (KeyOf(s.Get("LarpPrevious", "")) == e.Key) s.Remove("LarpPrevious");
            if (KeyOf(LarpVersions.Requested) == e.Key) s.Set("LarpActive", "bundled");
            try { s.Save(); } catch (Exception x) { return x.Message; }
            return null;
        }

        // ---- Its versions ------------------------------------------------------------------------------------

        static Version Numbers(string tag)
        {
            Match m = Regex.Match(tag ?? "", @"(?<![0-9])([0-9]{1,6}(?:\.[0-9]{1,6}){1,3})");
            Version v;
            return m.Success && Version.TryParse(m.Groups[1].Value, out v) ? v : null;
        }

        static bool TestBuild(string tag) { return Regex.IsMatch(tag ?? "", @"[-.](rc|beta|alpha|pre|dev|test)", RegexOptions.IgnoreCase); }

        /// By number; with the same numbers, a test build before the plain one ("v1.0-rc.1" before "v1.0").
        internal static int Compare(string a, string b)
        {
            int c = (Numbers(a) ?? new Version(0, 0)).CompareTo(Numbers(b) ?? new Version(0, 0));
            if (c != 0) return c;
            if (TestBuild(a) != TestBuild(b)) return TestBuild(a) ? -1 : 1;
            return string.Compare(a, b, StringComparison.OrdinalIgnoreCase);
        }

        /// The releases of an engine, as GitHub lists them (the newest first).
        internal static List<LarpVersions.Entry> Catalogue(Engine e)
        {
            try
            {
                string body = LarpVersions.Get("https://api.github.com/repos/" + e.Repo + "/releases?per_page=60", TimeSpan.FromMinutes(2), TimeSpan.FromMinutes(1));
                var list = new List<LarpVersions.Entry>();
                if (body == null) return list;
                foreach (Dictionary<string, object> row in (object[])LarpVersions.Read(body))
                {
                    LarpVersions.Entry x = LarpVersions.Parse(row);
                    if (x != null && GoodTag(x.Tag) && !list.Any(o => o.Tag.Equals(x.Tag, StringComparison.OrdinalIgnoreCase))) list.Add(x);
                }
                return list.OrderByDescending(x => x.Published).ToList();
            }
            finally { LarpVersions.SaveCache(); }
        }

        /// The release's Windows package for this card: a .zip with its SHA-256; a whole one ("FULL") before another, one
        /// named for the card before one that names none; never another system's, an installer's or a source's. Null: none.
        internal static Release Asset(LarpVersions.Entry e, string variant)
        {
            Release best = null;
            int top = int.MinValue;
            foreach (var kv in e.Assets.OrderBy(a => a.Key, StringComparer.Ordinal))
            {
                string n = Regex.Replace(kv.Key.ToLowerInvariant(), "x86[-_]64", "x64");
                if (!n.EndsWith(".zip") || kv.Value.ZipSize <= 0 || !Regex.IsMatch(kv.Value.Sha256 ?? "", "^[a-f0-9]{64}$")) continue;
                if (Regex.IsMatch(n, @"(^|[-_. ])(linux|android|ios|freebsd|proton|steamdeck|deck|macos|mac|osx|darwin|arm64|aarch64|armv?[0-9]*[a-z]?|riscv64|x86|i[3-6]86|win32|arc|intel|source|src|symbols|pdb|debug|update|setup|installer|shaders?|cache|sdk)([-_. ]|$)")) continue;
                bool win = Regex.IsMatch(n, @"win(dows)?(64)?([-_. ]|$)"), amd = Regex.IsMatch(n, @"(^|[-_. ])(amd|radeon|rdna[0-9]?)([-_. ]|$)"),
                     nvidia = Regex.IsMatch(n, @"(^|[-_. ])(nvidia|geforce|rtx)([-_. ]|$)");
                if (variant == "amd" ? nvidia && !amd : amd && !nvidia) continue;   // (for the other make of card)
                int score = (win ? 4 : 0) + (n.Contains("full") ? 2 : 0) + (variant == "amd" ? (amd ? 8 : 0) : (nvidia ? 8 : 0));
                if (score > top) { top = score; best = kv.Value; }
            }
            return best;
        }

        /// The newest stable release with a package, or null.
        internal static LarpVersions.Entry Newest(List<LarpVersions.Entry> list, string variant)
        {
            LarpVersions.Entry best = null;
            foreach (var e in list)
                if (!e.Preview && Asset(e, variant) != null && (best == null || Compare(e.Tag, best.Tag) > 0)) best = e;
            return best;
        }

        internal static bool Auto(Settings s, Engine e) { return s.Get("EngineAuto." + e.Key, e.Custom ? "0" : "1") == "1"; }

        /// What the check at start offers for the engine in use: its newest stable version when newer, not skipped nor installed; else null.
        internal static LarpVersions.Entry ToOffer(Settings s, Engine e, LarpVersions.Entry newest, string variant)
        {
            if (e == null || e.IsLarp || newest == null || newest.Preview || !Auto(s, e) || KeyOf(LarpVersions.Active) != e.Key) return null;
            if (newest.Tag == s.Get("EngineSkip." + e.Key, "") || Asset(newest, variant) == null || Installed(IdFor(e, newest.Tag))) return null;
            return Compare(newest.Tag, TagOf(LarpVersions.Active)) > 0 ? newest : null;
        }

        // ---- Installing ------------------------------------------------------------------------------------

        static InvalidDataException Unfit(string es, string en)
        {
            return new InvalidDataException(L.T("Este paquete no es compatible con el launcher: ", "This package is not compatible with the launcher: ") + L.T(es, en));
        }

        /// Downloads a version, checks it (SHA-256, then that it is an emulator of larp's family this launcher can start),
        /// adds what it lacks and the launcher has, and puts it in its place. Nothing is left when it does not fit.
        internal static void Install(Engine e, LarpVersions.Entry entry, string variant, CancellationToken stop, Action<int> progress)
        {
            if (Installed(IdFor(e, entry.Tag))) { progress(100); return; }
            Release asset = Asset(entry, variant);
            if (asset == null || !GoodTag(entry.Tag)) throw new InvalidDataException(L.T("Esta versión no tiene paquete para Windows.", "This release has no package for Windows."));
            string prefix = "https://github.com/" + e.Repo + "/releases/download/";
            if (!asset.ZipUrl.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) throw new InvalidDataException("URL: " + asset.ZipUrl);
            string stage = LarpVersions.Stage();
            try
            {
                string zip = Path.Combine(stage, "download.part"), x = Path.Combine(stage, "x");
                LarpVersions.Fetch(asset, zip, stop, progress);
                LarpVersions.Extract(zip, x, stop);
                File.Delete(zip);
                Place(e, entry.Tag, stage, x, stop);
            }
            finally { try { LarpVersions.Clean(stage); } catch (Exception) { } }
        }

        static void Place(Engine e, string tag, string stage, string x, CancellationToken stop)
        {
            string exe = FindExe(x), from = Path.GetDirectoryName(exe), name = Path.GetFileName(exe), pack;
            if (!GoodExe(name)) throw Unfit("el nombre de su programa no es válido.", "its program's name is not valid.");
            bool flat = Game.SamePath(from, x) || !Path.GetFileName(from).Equals("bin", StringComparison.OrdinalIgnoreCase);
            if (flat)
            {
                // The program at the top of the package (Vodka): the launcher's own layout, with it in bin\.
                pack = Path.Combine(stage, "pack");
                Directory.CreateDirectory(pack);
                Directory.Move(from, Path.Combine(pack, "bin"));
            }
            else pack = Path.GetDirectoryName(from);
            string bin = Path.Combine(pack, "bin"), ours = Path.Combine(LarpVersions.Support, "bin");
            // Its own launcher is not used, and it would keep its data elsewhere: left out.
            foreach (string other in Directory.GetFiles(bin, "*launcher*.exe")) File.Delete(other);
            Direct3D(Path.Combine(bin, name), bin, ours);
            foreach (string dll in new[] { "msvcp140.dll", "vcruntime140.dll", "vcruntime140_1.dll" })
                if (!File.Exists(Path.Combine(bin, dll)) && File.Exists(Path.Combine(ours, dll))) File.Copy(Path.Combine(ours, dll), Path.Combine(bin, dll));
            // The mod menus as the player has them: from the version of this engine used last, else the larp in use, else the launcher's.
            string mods = Path.Combine(pack, "mods"), had = ModsFrom(e);
            if (had != null)
            {
                LarpVersions.Clean(mods);
                LarpVersions.CopyTree(had, mods);
                if (!Local(e.Key).Any(v => Game.SamePath(Path.Combine(LarpVersions.PathFor(v), "mods"), had))) UserMods.Strip(mods);
            }
            stop.ThrowIfCancellationRequested();
            // It answers as larp does (only its help: the game is not started).
            if (!LarpOptions.Ask(Path.Combine(bin, name)).Known)
                throw Unfit("su programa no respondió en este PC, o no entiende las órdenes de larp (run --execute).", "its program did not answer on this PC, or does not take larp's commands (run --execute).");
            stop.ThrowIfCancellationRequested();
            string id = IdFor(e, tag), dest = PathFor(id);
            File.WriteAllLines(Path.Combine(pack, Receipt), new[] { id, name, e.Repo, flat ? "flat" : "bin" });
            Directory.CreateDirectory(Path.GetDirectoryName(dest));
            // (What is there is not a whole version: out of the way, and back if this one cannot be put there.)
            string old = LarpVersions.Archive(dest);
            try { Directory.Move(pack, dest); }
            catch (Exception) { if (Directory.Exists(old) && !Directory.Exists(dest)) Directory.Move(old, dest); throw; }
        }

        /// For a new larp: the menus of the version in use (an added folder's are the player's business), else the included larp's, else the launcher's.
        internal static string ModsForLarp()
        {
            foreach (string id in new[] { LarpVersions.Active, "bundled" })
            {
                if (id.StartsWith("custom:") || !LarpVersions.Installed(id)) continue;
                string mods = Path.Combine(LarpVersions.PathFor(id), "mods");
                if (Directory.Exists(mods)) return mods;
            }
            return LarpVersions.FreshMods;
        }

        static string ModsFrom(Engine e)
        {
            var ids = new List<string> { LarpVersions.Config == null ? "" : LarpVersions.Config.Get("EngineLast." + e.Key, "") };
            ids.AddRange(Local(e.Key));
            if (!LarpVersions.Active.StartsWith("custom:")) ids.Add(LarpVersions.Active);
            ids.Add("bundled");
            foreach (string id in ids)
            {
                if (id.Length == 0 || !LarpVersions.Installed(id)) continue;
                string mods = Path.Combine(LarpVersions.PathFor(id), "mods");
                if (Directory.Exists(mods)) return mods;
            }
            string fresh = LarpVersions.FreshMods;
            return Directory.Exists(fresh) ? fresh : null;
        }

        /// The emulator's .exe in an unpacked package: x64, with larp's data and cache variables in it; never a launcher or installer.
        static string FindExe(string x)
        {
            string[] exes = Directory.GetFiles(x, "*.exe", SearchOption.AllDirectories);
            if (exes.Length == 0) throw Unfit("no trae ningún programa (.exe).", "it has no program (.exe) in it.");
            var fit = new List<string>();
            foreach (string f in exes)
            {
                if (Regex.IsMatch(Path.GetFileNameWithoutExtension(f), "launcher|setup|install|update|crash", RegexOptions.IgnoreCase)) continue;
                long size = new FileInfo(f).Length;
                if (size < 1 << 20 || size > 512L << 20) continue;
                byte[] data = File.ReadAllBytes(f);
                if (LarpOptions.Contains(data, Encoding.ASCII.GetBytes("LARP_DATA_DIR")) && LarpOptions.Contains(data, Encoding.ASCII.GetBytes("LARP_CACHE_DIR"))) fit.Add(f);
            }
            if (fit.Count > 1)
            {
                var graphics = fit.Where(f => Pe.Dword(f, "D3D12SDKVersion") > 0).ToList();
                if (graphics.Count == 1) fit = graphics;
            }
            if (fit.Count == 0) throw Unfit("no es un emulador derivado de larp (su programa no usa las carpetas de larp).", "it is not an emulator that comes from larp (its program does not use larp's folders).");
            if (fit.Count > 1) throw Unfit("trae varios emuladores y no se puede saber cuál usar.", "it has several emulators and which one to use cannot be told.");
            if (!Pe.IsX64(fit[0])) throw Unfit("su programa no es de Windows de 64 bits.", "its program is not a 64-bit Windows one.");
            return fit[0];
        }

        /// Microsoft's Direct3D 12 runtime the program asks for (its D3D12SDKVersion): its own, else the launcher's when it is the same one.
        static void Direct3D(string exe, string bin, string ours)
        {
            long want = Pe.Dword(exe, "D3D12SDKVersion");
            string dir = Path.Combine(bin, "D3D12");
            if (want <= 0 || File.Exists(Path.Combine(dir, "D3D12Core.dll"))) return;
            string core = Path.Combine(ours, "D3D12", "D3D12Core.dll");
            long have = File.Exists(core) ? Pe.Dword(core, "D3D12SDKVersion") : 0;
            if (have != want)
                throw Unfit("pide Direct3D 12 (Agility SDK) " + want + " y el launcher tiene " + (have > 0 ? have.ToString() : "ninguno") + ".",
                            "it asks for Direct3D 12 (Agility SDK) " + want + " and the launcher has " + (have > 0 ? have.ToString() : "none") + ".");
            LarpVersions.CopyTree(Path.Combine(ours, "D3D12"), dir);
        }

        /// Deletes an installed version (LarpVersions.Remove sees to it that it is not the one in use).
        internal static void Delete(string id)
        {
            string dir = PathFor(id);
            if (dir.Length > 0) LarpVersions.Archive(dir);
        }

        // ---- Starting ---------------------------------------------------------------------------------------

        /// What an engine's start needs beside larp's variables: where the DLSS and FSR files, Streamline and the mods are.
        internal static void Vars(SortedDictionary<string, string> env, string dir)
        {
            string[] r = ReceiptOf(dir);
            if (r == null) return;
            string bin = Path.Combine(dir, "bin"), ours = Path.Combine(LarpVersions.Support, "bin");
            if (!Directory.Exists(Path.Combine(bin, "dlss"))) env["LARP_DLSS_PATH"] = Path.Combine(ours, "dlss");
            if (!Directory.Exists(Path.Combine(bin, "fsr"))) env["LARP_FSR_PATH"] = Path.Combine(ours, "fsr");
            // larp looks for mods\ above bin\; an engine whose program was at the top of its package, beside it.
            if (r[3] == "flat") env["LARP_MODS_DIR"] = Path.Combine(dir, "mods");
            if (!Streamline.In(bin) && Streamline.Ready) env["LARP_STREAMLINE_DIR"] = Streamline.Dir;
        }

        /// The F10 settings of the engine in use, in a title's data folder: settings.ini when it was the last to play there, else the
        /// ones Handover will put in place at its next start (settings.<engine>.ini, which may not exist yet).
        internal static string F10In(string title) { return F10In(title, Active.Key); }

        internal static string F10In(string title, string engine)
        {
            string last = "larp", marker = Path.Combine(Path.GetDirectoryName(title), Marker);
            try { if (File.Exists(marker)) last = File.ReadAllText(marker).Trim(); } catch (Exception) { }
            return Path.Combine(title, last == engine ? "settings.ini" : "settings." + engine + ".ini");
        }

        /// Before the engine in use opens this profile's saves: when another one had them last, a copy is kept ("antes-de-cambiar-motor"),
        /// and each engine goes on with its own F10 settings (the first time, with the ones there). Throws: the game is not started.
        internal static void Handover(Settings s)
        {
            // The marker: "vodka", or "larp>vodka" from when each one's F10 settings are put aside until the change is whole
            // (cut short there, the next start goes on from it: what is live may already be the new engine's).
            string data = s.DataDir, marker = Path.Combine(data, Marker), now = Active.Key, before = "larp";
            bool cut = false;
            if (!Directory.Exists(data)) return;
            if (File.Exists(marker))
            {
                Match m = Regex.Match(File.ReadAllText(marker).Trim(), "^(larp|vodka|c[0-9]{1,4})(>(?:larp|vodka|c[0-9]{1,4}))?$");
                if (m.Success) { before = m.Groups[1].Value; cut = m.Groups[2].Success; }
            }
            if (before == now && !cut) return;
            // Nothing linked elsewhere is written to.
            LarpVersions.PlainPath(data);
            var titles = Directory.GetDirectories(data);
            foreach (string f in titles.Concat(titles.SelectMany(t => Directory.GetFiles(t, "settings*.ini"))).Concat(new[] { marker }))
                if ((File.Exists(f) || Directory.Exists(f)) && (File.GetAttributes(f) & FileAttributes.ReparsePoint) != 0) throw new IOException(L.T("Archivo enlazado: ", "Linked file: ") + f);
            try { SaveTools.Keep(s, "antes-de-cambiar-motor"); }
            catch (Exception e)
            {
                throw new IOException(L.T("No se pudo guardar la copia de tus partidas antes de usar otro motor, así que no se abre el juego. ",
                                          "The copy of your saves before using another engine could not be made, so the game is not started. ") + e.Message);
            }
            if (!cut)
                foreach (string title in titles)
                {
                    string live = Path.Combine(title, "settings.ini");
                    if (File.Exists(live)) Profiles.Atomic(Path.Combine(title, "settings." + before + ".ini"), File.ReadAllText(live));
                }
            Profiles.Atomic(marker, before + ">" + now);
            foreach (string title in titles)
            {
                string mine = Path.Combine(title, "settings." + now + ".ini");
                // (Going on from a change cut short to an engine without its own: the last one's, not what is live.)
                if (!File.Exists(mine) && cut) mine = Path.Combine(title, "settings." + before + ".ini");
                if (File.Exists(mine)) Profiles.Atomic(Path.Combine(title, "settings.ini"), File.ReadAllText(mine));
            }
            Profiles.Atomic(marker, now);
            try
            {
                var old = Directory.GetDirectories(SaveTools.Backups)
                    .Where(d => Path.GetFileName(d).Contains("_antes-de-cambiar-motor") && SaveTools.BackupName.IsMatch(Path.GetFileName(d)))
                    .OrderByDescending(SaveTools.OrderKey, StringComparer.Ordinal).Skip(KeptBackups).ToList();
                foreach (string d in old) Migration.SafeDelete(d, true, s.GameDir);
            }
            catch (Exception) { }
        }
    }
}
