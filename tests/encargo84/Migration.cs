using System;
using System.IO;
using System.Linq;
using System.Reflection;

namespace Pasttelito
{
    partial class Sandbox
    {
        static bool HistoryContains(string text)
        {
            return Directory.GetDirectories(Game.LarpDir, ".pasttelito-history-*")
                .SelectMany(d => Directory.GetFiles(d)).Any(f => File.ReadAllText(f) == text);
        }

        static void VodkaUpgrade(Settings s, string id)
        {
            s.ModMenu = true;
            string package = Path.GetFullPath(Path.Combine(Game.LauncherDir, @"..\modmenu"));
            var offer = new Kerosene.Offer { Tag = "v0.13.1-alpha", Version = new Version(0, 13, 1) };
            string hook = Path.Combine(package, "ViceHook.dll");
            Check(Kerosene.Incompatible(Path.Combine(package, ModFiles.Asi), hook) == null, "91 actual package");
            // Simulate an older PE without the pixels export, leaving the original DLL untouched.
            byte[] old = File.ReadAllBytes(hook);
            int offset = System.Text.Encoding.ASCII.GetString(old).IndexOf("createTextureFromPixels\0", StringComparison.Ordinal);
            Check(offset >= 0, "91 createTextureFromPixels");
            old[offset] = (byte)'_';
            foreach (string version in new[] { "v0.13.0-alpha", "v0.12.0-alpha" })
            {
                string mods = Path.Combine(Engines.PathFor(id), "mods");
                Put(Path.Combine(mods, MenuUpdate.Marker), "kerosene=cfaa42191c9370c42a05fe49a65b30aed38ccb33 vicehook=1f455cf52d5d4e4d722792cc6cebd95b3d009377");
                File.WriteAllBytes(Path.Combine(mods, "ViceHook.dll"), old);
                Put(Path.Combine(mods, ModFiles.Asi), version);
                Put(Path.Combine(mods, Kerosene.OfficialStamp), version);
                Put(Path.Combine(mods, @"plugins\Kerosene\banner.png"), "old banner");
                Put(Path.Combine(mods, @"plugins\Kerosene\settings.ini"), "player=yes");
                Put(Path.Combine(mods, @"plugins\Kerosene\locales\es-MX.ini"), "old language");
                Put(Path.Combine(mods, @"plugins\Kerosene\themes\midnight_gold.ini"), "old theme");
                Put(Path.Combine(mods, @"plugins\Kerosene\themes\mine.ini"), "player's theme");
                Check(LarpVersions.Use(s, id) == null && Game.ModsDir == mods && File.Exists(P(ModFiles.Asi)), "91 Vodka");
                Check(Kerosene.Newer(offer, mods, false) && Kerosene.NeedsHook(offer, mods), "91 bundle first");
                typeof(MenuUpdate).GetMethod("Place", BindingFlags.Static | BindingFlags.NonPublic)
                    .Invoke(null, new object[] { package, Game.LarpDir });
                Check(!Kerosene.NeedsHook(offer, mods) && Kerosene.InstalledTag(mods) == offer.Tag &&
                      Kerosene.PreviousTag(mods) == version && Kerosene.Pending(mods) == offer.Tag &&
                      File.ReadAllText(ViceX.KeroseneIni(mods)).Contains("player=yes"), "91 backup and pending");
                foreach (string own in new[] { @"plugins\Kerosene\locales\es-MX.ini", @"plugins\Kerosene\themes\midnight_gold.ini" })
                    Check(ModFiles.Hash(P(own)) == ModFiles.Hash(Path.Combine(package, own)), "95 updated " + own);
                Check(File.ReadAllText(P(@"plugins\Kerosene\themes\mine.ini")) == "player's theme", "95 player's theme");
                Check(Kerosene.Arm(mods) != null, "91 arm");
                Kerosene.Rollback(mods, true);
                Check(Kerosene.Pending(mods) == "" && Kerosene.InstalledTag(mods) == version &&
                      File.ReadAllText(ViceX.Current(mods, ModFiles.Asi)) == version &&
                      File.ReadAllText(P(@"plugins\Kerosene\banner.png")) == "old banner" &&
                      File.ReadAllText(P(@"plugins\Kerosene\locales\es-MX.ini")) == "old language" &&
                      !Kerosene.NeedsHook(offer, mods), "91 restore menu and keep new hook");
                Check(LarpVersions.Use(s, "bundled") == null, "91 back to larp");
                Directory.Move(mods, Path.Combine(Game.LauncherDir, version));
                Console.WriteLine("OK 91 Vodka " + version + " -> 0.13.1 + ViceHook, arm and rollback");
            }
        }

        static void GameFolder()
        {
            string ini = ViceX.KeroseneIni(Game.ModsDir), game = Path.Combine(Game.LauncherDir, "juego \u00f1"), own = Path.Combine(Game.LauncherDir, "otro");
            const string store = @"data\ttdb\ui\ttdb_ui.ttpf";
            Put(ini, "# header\r\nmenu_key=F4");
            Kerosene.PointToGame(Game.ModsDir, game);
            Check(ViceX.ReadIni(ini, "game_folder") == null, "93 no store, nothing written");
            Put(Path.Combine(game, store), "store");
            Kerosene.PointToGame(Game.ModsDir, game);
            Check(ViceX.ReadIni(ini, "game_folder") == game && ViceX.ReadIni(ini, "menu_key") == "F4" && File.ReadAllBytes(ini)[0] == (byte)'#', "93 written, rest kept, no BOM");
            string hash = ModFiles.Hash(ini);
            Kerosene.PointToGame(Game.ModsDir, game);
            Check(ModFiles.Hash(ini) == hash, "93 second time unchanged");
            Put(Path.Combine(own, store), "store");
            Put(ini, "game_folder=" + own);
            Kerosene.PointToGame(Game.ModsDir, game);
            Check(ViceX.ReadIni(ini, "game_folder") == own, "93 player's folder kept");
            Put(ini, "game_folder=" + own + "\r\ngame_folder=C:\\no-existe|mal");
            Kerosene.PointToGame(Game.ModsDir, game);
            Check(ViceX.ReadIni(ini, "game_folder") == game, "93 broken folder replaced");
            File.Delete(ini);
            Console.WriteLine("OK 93 Kerosene game_folder");
        }

        static void CutUpdate()
        {
            string mods = Game.ModsDir, here = Game.LauncherDir, pack = Path.Combine(Updater.UpdateDir, @"new\any"), exe = "ItsNotPasttelito VI.exe";
            string aside = Path.Combine(Settings.Home, "update-aside.txt");
            string[] files = { exe, @"larp\a.txt", @"larp\mods\plugins\Kerosene\locations.txt", @"larp\mods\plugins\Kerosene\peds.txt", @"larp\mods\plugins\Kerosene\vehicles.txt" };
            string kept = File.Exists(Path.Combine(here, exe)) ? Path.Combine(here, "exe.kept") : null;
            if (kept != null) File.Move(Path.Combine(here, exe), kept);
            // Cut at each file, as a missing, a partial and a not yet reached one; list missing, empty or torn.
            for (int at = 1; at <= files.Length; at++)
                for (int how = 0; how < 4; how++)
                {
                    foreach (string f in files) Put(Path.Combine(pack, f), "package " + f);
                    for (int i = 0; i < files.Length; i++)
                    {
                        string to = Path.Combine(here, files[i]);
                        if (File.Exists(to)) File.Delete(to);
                        if (i < at || (i == at && how != 2)) Put(to + ".old", "mine " + files[i]);
                        else Put(to, "mine " + files[i]);
                        if (i < at) Put(to, "package " + files[i]);
                        else if (i == at && how == 1) Put(to, "pack");
                    }
                    if (File.Exists(aside)) File.Delete(aside);
                    if (how > 0) Put(aside, how == 1 ? "" : Path.Combine(here, files[0]) + (how == 2 ? ".ol" : ".old\r\n"));
                    Updater.CleanUp();
                    for (int i = 0; i < files.Length; i++)
                    {
                        string to = Path.Combine(here, files[i]);
                        Check(File.ReadAllText(to) == (files[i].EndsWith("locations.txt") ? "mine " : "package ") + files[i] && !File.Exists(to + ".old"), "97 cut " + at + how + i);
                    }
                    Check(!File.Exists(aside) && !Directory.Exists(Updater.UpdateDir), "97 clean");
                }
            // Not ours to finish: another launcher's package, and mods left out by a 1.0.15 update.
            foreach (string f in files) Put(Path.Combine(pack, f), "later " + f);
            Updater.CleanUp();
            Check(File.ReadAllText(Path.Combine(here, files[1])) == "package " + files[1], "98 other package");
            foreach (string f in files) Put(Path.Combine(pack, f), (f == exe ? "package " : "later ") + f);
            Put(Path.Combine(Updater.UpdateDir, "keep-mods"), "");
            Updater.CleanUp();
            Check(File.ReadAllText(Path.Combine(here, files[1])) == "later " + files[1] &&
                  File.ReadAllText(Path.Combine(here, files[3])) == "package " + files[3], "98 keep mods");
            foreach (string f in new[] { files[0], files[1] }) File.Delete(Path.Combine(here, f));
            if (kept != null) File.Move(kept, Path.Combine(here, exe));
            Check(!ModFiles.Unreadable(mods, ModFiles.VX), "97 no list");
            string list = P(ModFiles.VX);
            Put(list, "damaged");
            Check(ModFiles.Unreadable(mods, ModFiles.VX), "97 damaged list");
            File.Delete(list);
            Directory.Move(mods, Path.Combine(Game.LauncherDir, "cut-mods"));
            Console.WriteLine("OK 97 cut 1.0.14 update and unreadable list");
        }

        static void Migration(Settings s)
        {
            CutUpdate();
            GameFolder();
            string mods = Game.ModsDir, dir = Game.LarpDir;
            for (int i = 0; i < 8; i++)
            {
                bool k = s.ModMenu = (i & 1) != 0, v = (i & 2) != 0;
                s.Set("ViceX", v ? "1" : "0");
                string suffix = i < 4 ? "14" : "unlisted";
                // v1.0.14 Sync always left the ASI live, disabled the hook only
                // for ViceX alone, and removed the top loader when ViceX was off.
                Put(P("ViceHook.dll" + (v && !k ? ".off" : "")), "hook" + suffix);
                Put(P(ModFiles.Asi), "asi" + suffix);
                Put(P(MenuUpdate.Marker), "kerosene=cfaa42191c9370c42a05fe49a65b30aed38ccb33 vicehook=1f455cf52d5d4e4d722792cc6cebd95b3d009377\r\n");
                Put(P(Kerosene.OfficialStamp), "v0.10.1-alpha");
                Put(P(@"plugins\.kerosene-anterior\Kerosene.asi"), "asi" + suffix);
                Put(P(@"plugins\.kerosene-anterior\tag.txt"), "v0.10.0-alpha");
                Put(P(@"plugins\.kerosene-anterior\Kerosene\settings.ini"), "older");
                Put(P(@"plugins\Kerosene\settings.ini"), "keep=yes\nmenu_key=F4");
                Put(P(@"plugins\Kerosene\banner.png"), "banner");
                Put(P(@"vicex\vicex_core.dll"), "core" + suffix);
                Put(P(@"vicex\vicex.dll.pasttelito"), "loader" + suffix);
                Put(P(@"vicex\.pasttelito-vicex"), "v1.0.0");
                Put(P(@"vicex\settings.ini"), "player=yes\nmenu.pad_open=0");
                if (v) Put(P("vicex.dll"), "loader" + suffix);
                Check(ViceX.OwnHook(mods), "14 hook eligibility");
                ViceX.Sync(s, s.Save);
                ViceX.Sync(s);
                Check(File.Exists(P(ModFiles.Asi)) == k && File.Exists(P("ViceHook.dll")) == k &&
                      File.Exists(P("vicex.dll")) == v, "14 states " + i);
                if (i < 4)
                {
                    var menu = new ModFiles(mods, ModFiles.Menu);
                    var vx = new ModFiles(mods, ModFiles.VX);
                    Check(menu.Matches(ModFiles.Asi, ViceX.Current(mods, ModFiles.Asi)) &&
                          menu.Matches("ViceHook.dll", ViceX.Current(mods, "ViceHook.dll")) &&
                          vx.Matches(@"vicex\vicex_core.dll", P(@"vicex\vicex_core.dll")) &&
                          vx.Matches(@"vicex\vicex.dll.pasttelito", P(@"vicex\vicex.dll.pasttelito")), "14 catalog");
                }
                string ini = P(@"vicex\settings.ini");
                Reject<IOException>(() => ViceX.EditIni(ini, lines =>
                {
                    lines.Add("menu.open_key=1");
                    Put(ini, "player=yes\nconcurrent=yes");
                }));
                Check(File.ReadAllText(ini).Contains("concurrent=yes"), "86 INI race");
                ViceX.SetIndex(mods, "menu.pad_open", 1);
                ViceX.SetKeroseneKey(mods, "F12");
                Check(File.ReadAllText(P(@"vicex\settings.ini")).Contains("player=yes") &&
                      File.ReadAllText(ViceX.KeroseneIni(mods)).Contains("keep=yes"), "14 ini");
                string payload = Path.Combine(Game.LauncherDir, "new14");
                Put(Path.Combine(payload, "vicex.dll"), "loader15");
                Put(Path.Combine(payload, @"vicex\vicex_core.dll"), "core15");
                typeof(ViceX).GetMethod("Place", BindingFlags.Static | BindingFlags.NonPublic)
                    .Invoke(null, new object[] { payload, dir, "v1.0.1" });
                Put(Path.Combine(payload, "Kerosene.asi"), "asi15");
                Put(Path.Combine(payload, @"data\banner.png"), "new banner");
                typeof(Kerosene).GetMethod("Place", BindingFlags.Static | BindingFlags.NonPublic)
                    .Invoke(null, new object[] { Path.Combine(payload,"Kerosene.asi"), Path.Combine(payload,"data"), mods, "v0.13.1-alpha" });
                string session = Kerosene.Arm(mods);
                DateTime now = DateTime.Now;
                Check(session != null && Kerosene.Verdict(mods, now, now, true, false, null) == null &&
                      Kerosene.Verdict(mods, now, now, true, false, session) != null, "86 session");
                Check(!Kerosene.Armed(mods, session + "old"), "86 stale");
                Kerosene.Rollback(mods, false);
                Check(File.ReadAllText(ViceX.Current(mods, ModFiles.Asi)) == "asi" + suffix &&
                      File.ReadAllText(P(@"plugins\Kerosene\banner.png")) == "banner", "14 previous");
                if (i == 2)
                {
                    Put(P("ViceHook.dll"), "packaged");
                    Put(P("ViceHook.dll.old"), "manual");
                    Put(P(@"vicex\settings.ini.old"), "previous ini");
                    string es = @"plugins\Kerosene\locales\es-MX.ini", mine = @"plugins\Kerosene\themes\mine.ini", set = @"plugins\Kerosene\settings.ini";
                    Put(P(es), "new language");
                    Put(P(es + ".old"), "old language");
                    Put(P(mine + ".old"), "my theme");
                    string was = File.Exists(P(set)) ? File.ReadAllText(P(set)) : "";
                    Put(P(set), "packaged");
                    Put(P(set + ".old"), "mine=1");
                    Updater.PreserveOldMods(new[] { P("ViceHook.dll.old"), P(@"vicex\settings.ini.old"), P(es + ".old"), P(mine + ".old"), P(set + ".old") });
                    Check(File.ReadAllText(P(es)) == "new language" && HistoryContains("old language") &&
                          File.ReadAllText(P(mine)) == "my theme" && File.ReadAllText(P(set)) == "mine=1", "95 full update languages");
                    Put(P(set), was);
                    Check(HistoryContains("manual") && File.ReadAllText(P(@"vicex\settings.ini")) == "previous ini" &&
                          File.ReadAllText(P("ViceHook.dll")) == "packaged" && File.ReadAllText(P("ViceHook.dll.off")) == "hook14" &&
                          Updater.IsModPath(@"larp\mods\x") &&
                          !Updater.IsModPath(@"larp\bin\x"), "86 full update");
                }
                if (i != 2)
                {
                    string update = Path.Combine(Game.LauncherDir, "menu15");
                    Put(Path.Combine(update, "ViceHook.dll"), "hook15");
                    Put(Path.Combine(update, ModFiles.Asi), "asi15");
                    Put(Path.Combine(update, MenuUpdate.Marker), "kerosene=732dd890f33b16819bf4bd81edee52bba9d55f87 vicehook=48e0e7f59c7566a8e2a926abe9a1c4c46d49e092");
                    Put(Path.Combine(update, Kerosene.OfficialStamp), "v0.13.1-alpha");
                    if (i == 6 || i == 7)
                    {
                        Put(P(Kerosene.OfficialStamp), "v0.14.0-alpha");
                        Put(Path.Combine(update, @"plugins\Kerosene\bundle.dat"), "older");
                    }
                    typeof(MenuUpdate).GetMethod("Place", BindingFlags.Static | BindingFlags.NonPublic)
                        .Invoke(null, new object[] { update, dir });
                    Check(File.ReadAllText(ViceX.Current(mods, "ViceHook.dll")) == "hook15" &&
                          ViceX.OwnHook(mods) && File.Exists(P("ViceHook.dll")) == k, "14 hook upgrade");
                    if (i == 6 || i == 7)
                    {
                        Check(Kerosene.OfficialTag(mods) == "v0.14.0-alpha" &&
                              File.ReadAllText(P(ModFiles.Asi + (k ? "" : ".off"))) == "asiunlisted" &&
                              !File.Exists(P(@"plugins\Kerosene\bundle.dat")) &&
                              MenuUpdate.Installed(mods).StartsWith("kerosene=cfaa4219") &&
                              MenuUpdate.Installed(mods).EndsWith("vicehook=48e0e7f59c7566a8e2a926abe9a1c4c46d49e092"), "88 hook only");
                    }
                    else Check(Kerosene.OfficialTag(mods) == "v0.13.1-alpha", "88 allow upgrade");
                }
                Directory.Move(mods, Path.Combine(dir, "fixture-" + i));
            }
            string before = File.ReadAllText(Settings.FilePath);
            s.ModMenu = !s.ModMenu;
            string conflict = null;
            Reject<IOException>(() => ChangeSet.Run(dir, c => c.Put(c.Text("temporary"), P("probe"), null), () =>
            {
                s.Save();
                string journal = Directory.GetDirectories(dir, ".pasttelito-pending-*").Single();
                conflict = journal.Replace("pending-", "history-");
                Put(conflict, "busy");
            }, true));
            Check(File.ReadAllText(Settings.FilePath) == before && !File.Exists(P("probe")), "86 finish rollback");
            File.Move(conflict, conflict + ".saved");
            Directory.Move(Directory.GetDirectories(dir, ".pasttelito-pending-*").Single(), conflict);
            s.ModMenu = false;
            s.Set("ViceX", "0");
            for (int i = 0; i < 3; i++)
            {
                Put(P(@"vicex\vicex_core.dll"), "core14");
                Put(P(@"vicex\vicex.dll.pasttelito"), "loader14");
                string[] keys = { "ViceHook.dll", ModFiles.Asi, "vicex.dll" };
                string[] values = { "hook14", "asi14", "loader14" };
                for (int j = 0; j < keys.Length; j++)
                {
                    Put(P(keys[j]), i == 1 ? values[j] : "manual");
                    Put(P(keys[j] + ".off"), i == 2 ? values[j] : "other");
                }
                Put(P("homestead.dll"), "private");
                s.ModMenu = true;
                s.Set("ViceX", "1");
                ViceX.Sync(s, s.Save);
                s.ModMenu = false;
                s.Set("ViceX", "0");
                ViceX.Sync(s, s.Save);
                for (int j = 0; j < keys.Length; j++)
                    Check(File.ReadAllText(P(keys[j])) == (i == 1 ? values[j] : "manual") &&
                          File.ReadAllText(P(keys[j] + ".off")) == (i == 2 ? values[j] : "other"), "88 pair " + keys[j]);
                Check(File.ReadAllText(P("homestead.dll")) == "private" && !File.Exists(P("homestead.dll.off")), "88 external");
                Put(P("homestead.dll.off"), "disabled");
                s.HomesteadOn = true;
                ViceX.Sync(s);
                Check(File.ReadAllText(P("homestead.dll")) == "private" &&
                      File.ReadAllText(P("homestead.dll.off")) == "disabled", "88 Homestead pair");
                s.HomesteadOn = false;
                Directory.Move(mods, Path.Combine(dir, "copies-" + i));
            }
            Console.WriteLine("OK 88 mixed and unknown pairs, external Homestead, official Kerosene active/off");
            Console.WriteLine("OK 1.0.14 -> 1.0.15 four states with and without catalog, upgrades, INI, session, full ZIP and Finish rollback");
        }
    }
}
