// ItsNotPasttelito VI - the larp versions section from the console, for checking (no windows, no dialogs):
// the same LarpVersions calls the Settings buttons make.
//   --lv list | install <tag> [nvidia|amd] | use <id> | previous | delete <id> | skip <tag> | auto
//        | custom-add <folder> | custom-remove <id> | cache-size | cache-clear | menu-check | where <id>
//        | profiles | profile-add <name> | profile-use <n> | profile-rename <n> <name> | profile-photo <n> <image|"">
//        | profile-delete <n> [keep|delete] | migrate | env | nv-status | nv-fix-command [mb]
//        | save-import <zip|folder> | save-import-pick <what the import window gave: .zip, folder or a file in one>
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.IO;

namespace Pasttelito
{
    internal static class LvCommands
    {
        static int Fail(string why) { Console.WriteLine("ERROR: " + why); return 1; }

        internal static int Run(string[] args, Settings s, Hardware hw)
        {
            string cmd = args.Length > 1 ? args[1] : "list", arg = args.Length > 2 ? args[2] : "";
            string variant = args.Length > 3 && (args[3] == "amd" || args[3] == "nvidia") ? args[3] : LarpVersions.VariantFor(s, hw);
            try
            {
                switch (cmd)
                {
                    case "mod-add":
                        Console.WriteLine(UserMods.Warning);
                        if (args.Length < 3) return Fail(L.T("Falta el archivo.", "Missing file."));
                        foreach (string file in args.Skip(2)) UserMods.Add(file);
                        return 0;
                    // The list of Settings > Mods: mod-get <id> | mod-updates [install] | console <series-s|series-x|ps5-pro>
                    case "mod-get":
                        {
                            CatalogMod m = ModCatalog.All.First(x => x.Id == arg);
                            var offer = m.Latest(true);
                            m.Install(offer, System.Threading.CancellationToken.None, n => { });
                            Console.WriteLine("OK " + m.Name + " " + m.Version(Game.ModsDir, m.In(UserMods.List(Game.ModsDir))));
                            return 0;
                        }
                    case "mod-updates":
                        {
                            var failed = new List<string>();
                            foreach (ModUpdate u in ModUpdate.Find(s, Game.LarpDir, Profiles.Active, true, failed))
                            {
                                Console.WriteLine(u.Name + " " + u.From + " -> " + u.To);
                                if (arg == "install") u.Install(System.Threading.CancellationToken.None, n => { });
                            }
                            Console.WriteLine("failed: " + string.Join(", ", failed));
                            return 0;
                        }
                    case "console":
                        ProConsole.Pick(s, arg, Hardware.Detect());
                        s.Save();
                        Console.WriteLine(ProConsole.Name(s));
                        return 0;
                    case "mod-list":
                        foreach (var item in UserMods.List(Game.ModsDir))
                            Console.WriteLine("{0} {1} {2} {3}", item.Name, item.On ? "on" : "off",
                                item.Owned == null ? "detected" : "installed", string.Join(", ", item.Files));
                        return 0;
                    case "mod-on":
                    case "mod-off":
                    case "mod-remove":
                        UserMods.Change(arg, cmd == "mod-remove" ? (bool?)null : cmd == "mod-on");
                        return 0;
                    // engines | engine-check <repo> | engine-add <repo> | engine-list <key> | engine-install <key> <tag|latest>
                    // | engine-forget <key> | engine-streamline | handover (use, previous and delete take "eng:<key>:<tag>" too)
                    case "shaders-move":
                        if (args.Length != 4) return Fail("shaders-move <key> <folder|default>");
                        if (arg.StartsWith("custom:"))
                        {
                            if (!LarpVersions.Local().Contains(arg)) return Fail("unknown version");
                            arg = ShaderFolder.KeyOf(arg);
                        }
                        bool alone;   // (an open launcher would save its settings over the new folder; none opens meanwhile)
                        string warning;
                        using (new System.Threading.Mutex(true, "Local\\ItsNotPasttelitoVI", out alone))
                        {
                            if (!alone) return Fail("close the launcher");
                            warning = ShaderFolder.Move(arg, args[3] == "default" ? null : args[3], false,
                                System.Threading.CancellationToken.None, null, null);
                        }
                        Console.WriteLine("OK " + arg + " " + Engines.CacheDir(arg) + " " + warning);
                        return 0;
                    case "engines":
                        Console.WriteLine("in use " + LarpVersions.Active + " = " + Engines.ActiveLabel + " exe=" + Game.LarpExe + " cache=" + s.CacheDir + " prepares=" + Game.Prepares + " streamline=" + Streamline.Ready);
                        foreach (Engine en in new[] { Engines.Vodka }.Concat(Engines.Custom(s)))
                        {
                            Console.WriteLine(en.Key + " " + en.Repo + " auto=" + Engines.Auto(s, en) + " last=" + s.Get("EngineLast." + en.Key, ""));
                            foreach (string id in Engines.Local(en.Key)) Console.WriteLine("  installed " + id + " exe=" + Engines.ExeIn(LarpVersions.PathFor(id)));
                        }
                        Console.WriteLine("processes " + string.Join(",", Engines.ProcessNames().ToArray()) + " any=" + Game.AnyGameRunning());
                        return 0;
                    case "engine-check":
                    {
                        Engines.Found f = Engines.Check(arg, s, variant);
                        Console.WriteLine(f.Error != null ? "no: " + f.Error : "yes: " + f.Repo + " latest " + f.Latest + " " + f.Bytes + " | " + f.About);
                        return f.Error != null ? 1 : 0;
                    }
                    case "engine-add":
                    {
                        Engines.Found f = Engines.Check(arg, s, variant);
                        if (f.Error != null) return Fail(f.Error);
                        Console.WriteLine("added as " + Engines.Add(s, f.Repo).Key);
                        return 0;
                    }
                    case "engine-list":
                    case "engine-install":
                    {
                        Engine en = Engines.ByKey(arg);
                        if (en == null) return Fail("no engine " + arg);
                        var all = Engines.Catalogue(en);
                        LarpVersions.Entry best = Engines.Newest(all, variant);
                        if (cmd == "engine-list")
                        {
                            foreach (var x in all)
                            {
                                Release a = Engines.Asset(x, variant);
                                Console.WriteLine(x.Tag + (x.Preview ? " [pre]" : "") + (best != null && x.Tag == best.Tag ? " [newest]" : "") + " " + (a == null ? "no package" : a.ZipName + " " + a.ZipSize));
                            }
                            return 0;
                        }
                        string tag = args.Length > 3 ? args[3] : "latest";
                        LarpVersions.Entry pick = tag == "latest" ? best : all.FirstOrDefault(x => x.Tag == tag);
                        if (pick == null) return Fail("no release " + tag);
                        int last = -20;
                        Engines.Install(en, pick, LarpVersions.VariantFor(s, hw), CancellationToken.None, n => { if (n >= last + 20) { last = n; Console.WriteLine("  " + n + " %"); } });
                        Console.WriteLine("installed " + Engines.IdFor(en, pick.Tag) + " wants-streamline=" + Streamline.WantedBy(LarpVersions.PathFor(Engines.IdFor(en, pick.Tag))));
                        return 0;
                    }
                    case "engine-forget":
                    {
                        Engine en = Engines.ByKey(arg);
                        string error = en == null ? "no engine " + arg : Engines.Forget(s, en);
                        if (error != null) return Fail(error);
                        Console.WriteLine("removed " + arg);
                        return 0;
                    }
                    case "engine-streamline":
                        Streamline.Install(CancellationToken.None, n => Console.WriteLine("  " + n + " %"));
                        Console.WriteLine("streamline " + Streamline.Ready + " at " + Streamline.Dir);
                        return 0;
                    case "components":   // Vodka's optional runtimes: the list; "install <id>", "remove <id>"; what F10 asks for
                    {
                        if (arg == "install" || arg == "remove")
                        {
                            Component one = Components.All.First(c => c.Id == args[3]);
                            if (arg == "remove") Components.Remove(one);
                            else one.Install(CancellationToken.None, n => { });
                        }
                        foreach (Component c in Components.All)
                            Console.WriteLine(c.Id + " ready=" + c.Ready + " suits=" + c.Suits(hw) + " bytes=" + (c.Ready ? Directory.GetFiles(c.Dir, "*", SearchOption.AllDirectories).Sum(f => new FileInfo(f).Length) : 0));
                        Console.WriteLine("missing: " + string.Join(",", Components.Missing(Components.Read(NeuralRendering.F10()), hw, Components.Int8(s, hw), Path.Combine(Game.LarpDir, "bin")).Select(c => c.Id)));
                        return 0;
                    }
                    case "shader-find":   // what "use shaders already made" would find for the engine in use; "copy": and copy them
                    {
                        if (!ShaderImport.Available) return Fail("not for " + Engines.ActiveLabel);
                        string at = ShaderImport.Find(8, s.CacheDir);
                        if (at == null) { Console.WriteLine("nothing found"); return 0; }
                        ShaderImport.Found f = ShaderImport.Plan(at, s.CacheDir);
                        Console.WriteLine(f.Cache + " files=" + f.Files.Count + " bytes=" + f.Bytes + " theirs=" + f.TheirFiles + " lacking=" + f.Lacking + " worth=" + f.WorthIt);
                        if (arg != "copy") return 0;
                        ShaderImport.Result done = ShaderImport.Copy(f, s.CacheDir, () => false, null);
                        Console.WriteLine("copied=" + done.Copied + " skipped=" + done.Skipped + " failed=" + done.Failed + " " + done.Error);
                        return 0;
                    }
                    case "handover": Engines.Handover(s); Console.WriteLine("handed over to " + Engines.Active.Key); return 0;
                    case "list":
                    {
                        Console.WriteLine("active=" + LarpVersions.Active + " requested=" + LarpVersions.Requested + " previous=" + s.Get("LarpPrevious", "")
                                          + " version=" + Game.LarpVersion + " variant=" + variant + " auto=" + (s.Get("LarpAutoUpdates", "1") != "0") + " skip=" + s.Get("LarpSkip", ""));
                        foreach (string id in LarpVersions.Local())
                            Console.WriteLine("installed " + id + " v" + Game.LarpVersionIn(LarpVersions.PathFor(id)) + (id == LarpVersions.Active ? " [in use]" : "")
                                              + (LarpVersions.HasExe(LarpVersions.PathFor(id)) ? "" : " [missing]") + " at " + LarpVersions.PathFor(id));
                        LarpVersions.Entry latest = LarpVersions.Latest();
                        string tested = LarpVersions.Tested;
                        foreach (var e in LarpVersions.Catalogue(variant))
                        {
                            string v = e.Tag.TrimStart('v', 'V');
                            if (e.TagOnly || e.Unchecked)
                            {
                                Console.WriteLine("tag " + e.Tag + (e.TagOnly ? " [no release: nothing to download]" : " [not checked: " + e.Error + "]"));
                                continue;
                            }
                            Console.WriteLine("release " + e.Tag + (e.Preview ? " [pre-release]" : " [stable]")
                                + (latest != null && latest.Tag == e.Tag && !e.Preview ? " [recommended]" : "")
                                + (v == tested ? " [tested]" : "") + (LarpVersions.IdFor(e, variant) == LarpVersions.Active || (LarpVersions.IsBundledRelease(e, variant) && LarpVersions.Active == "bundled") ? " [in use]" : "")
                                + (LarpVersions.Installed(LarpVersions.IdFor(e, variant)) ? " [installed]" : "")
                                + (e.Asset(variant) == null ? " [no " + variant + " package]" : " " + e.Asset(variant).ZipSize / 1048576 + " MB"));
                        }
                        return 0;
                    }
                    case "install":
                    {
                        // As the window does: the catalogue's entry (from the tags, its SHA-256 is asked when installing), else by its tag.
                        LarpVersions.Entry e = LarpVersions.Catalogue(variant).FirstOrDefault(x => x.Tag == arg && !x.TagOnly) ?? LarpVersions.ByTag(arg);
                        if (e == null) return Fail("no release " + arg);
                        if (e.Asset(variant) == null) return Fail("no " + variant + " package for " + arg);
                        if (LarpVersions.IsBundledRelease(e, variant))
                        {
                            string err = LarpVersions.Use(s, "bundled");
                            if (err != null) return Fail(err);
                            Console.WriteLine("it is the included one: in use " + LarpVersions.Active);
                            return 0;
                        }
                        int last = -10;
                        if (!LarpVersions.Installed(LarpVersions.IdFor(e, variant))) LarpVersions.Install(e, variant, CancellationToken.None, n => { if (n >= last + 10) { last = n; Console.WriteLine("  " + n + " %"); } });
                        string error = LarpVersions.Use(s, LarpVersions.IdFor(e, variant));
                        if (error != null) return Fail(error);
                        Console.WriteLine("installed and in use: " + LarpVersions.Active + " at " + Game.LarpDir);
                        return 0;
                    }
                    case "use":
                    {
                        string error = LarpVersions.Use(s, arg);
                        if (error != null) return Fail(error);
                        Console.WriteLine("in use: " + LarpVersions.Active + " v" + Game.LarpVersion + " previous=" + s.Get("LarpPrevious", ""));
                        return 0;
                    }
                    case "previous":
                    {
                        string prev = s.Get("LarpPrevious", "");
                        if (prev.Length == 0 || prev == LarpVersions.Active || !LarpVersions.Installed(prev)) return Fail("no previous version");
                        string error = LarpVersions.Use(s, prev);
                        if (error != null) return Fail(error);
                        Console.WriteLine("back to: " + LarpVersions.Active + " v" + Game.LarpVersion);
                        return 0;
                    }
                    case "delete":
                    case "custom-remove":
                    {
                        string error = LarpVersions.Remove(s, arg);
                        if (error != null) return Fail(error);
                        Console.WriteLine("removed " + arg);
                        return 0;
                    }
                    case "skip":
                        LarpVersions.Skip(s, arg); s.Save();
                        Console.WriteLine("skipped " + arg);
                        return 0;
                    case "auto":
                    {
                        LarpVersions.Entry offer = LarpVersions.ToOffer(s, LarpVersions.Latest(), variant);
                        Console.WriteLine(offer == null ? "would offer nothing" : "would offer " + offer.Tag + " (" + offer.Asset(variant).ZipName + ")");
                        return 0;
                    }
                    case "custom-add":
                    {
                        string error = LarpVersions.AddCustom(s, arg);
                        if (error != null) return Fail(error);
                        Console.WriteLine("added: " + string.Join(", ", LarpVersions.Local().Where(i => i.StartsWith("custom:")).ToArray()));
                        return 0;
                    }
                    case "where":
                        Console.WriteLine(LarpVersions.PathFor(arg));
                        return 0;
                    case "cache-size":
                        ShaderFolder.Require(ShaderFolder.ActiveKey);
                        Console.WriteLine("shader cache " + LarpVersions.Size(LarpVersions.ShaderCacheSize(s.CacheDir)) + " at " + s.CacheDir);
                        return 0;
                    case "cache-clear":
                    {
                        ShaderFolder.Require(ShaderFolder.ActiveKey);
                        var r = LarpVersions.ClearShaderCache(s.CacheDir);
                        Console.WriteLine("freed " + LarpVersions.Size(r.Freed) + ", failed " + r.Failed);
                        return 0;
                    }
                    case "settings-export":
                        SharedSettings.Write(arg, SharedSettings.Collect(s), args.Length < 4 || args[3] != "launcher", args.Length < 4 || args[3] != "game");
                        Console.WriteLine(System.IO.File.ReadAllText(arg));
                        return 0;
                    case "settings-import":
                    {
                        bool g, l; int skipped;
                        var p = SharedSettings.Read(arg, out g, out l, out skipped);
                        SharedSettings.Apply(s, p, g, l); s.Save();
                        Console.WriteLine("game " + g + " launcher " + l + " skipped " + skipped + " f10 " + p.F10.Count);
                        return 0;
                    }
                    case "saves-list":
                        foreach (var b in SaveTools.List()) Console.WriteLine(b.Dir + " | " + b.Label + " | " + b.Bytes);
                        return 0;
                    case "saves-restore": SaveTools.Restore(s, arg); Console.WriteLine("restored"); return 0;
                    case "save-export": Console.WriteLine("files " + SaveTools.Export(s, arg)); return 0;
                    case "save-import": if (Directory.Exists(arg)) SaveTools.ImportFolder(s, arg); else SaveTools.Import(s, arg); Console.WriteLine("imported"); return 0;
                    case "save-import-pick":
                    {
                        // What the import button does with the path its window gives (a .zip, or a folder or a file in one).
                        if (File.Exists(arg) && string.Equals(Path.GetExtension(arg), ".zip", StringComparison.OrdinalIgnoreCase))
                        {
                            int zipFiles;
                            SaveTools.Check(arg, out zipFiles);
                            Console.WriteLine("zip files " + zipFiles);
                            SaveTools.Import(s, arg);
                        }
                        else
                        {
                            int count;
                            string found = SaveTools.PickedFolder(s, arg, out count);
                            Console.WriteLine("folder " + found + " files " + count);
                            SaveTools.ImportFolder(s, found);
                        }
                        Console.WriteLine("imported");
                        return 0;
                    }
                    case "notes":
                        {
                            LarpVersions.Entry e = LarpVersions.ByTag(arg);
                            if (e != null) Console.WriteLine(Ui.NotesText(e.Notes));
                        }
                        return 0;
                    case "vicex-install":
                    {
                        ViceX.Offer o = ViceX.Latest();
                        Console.WriteLine("latest " + o.Tag + " " + o.Zip.ZipUrl + " " + o.Zip.ZipSize + " newer=" + ViceX.Newer(o, Game.ModsDir));
                        if (arg != "check") ViceX.Install(o, Game.LarpDir, CancellationToken.None, n => { });
                        Console.WriteLine("installed=" + ViceX.Installed(Game.ModsDir) + " tag=" + ViceX.InstalledTag(Game.ModsDir));
                        return 0;
                    }
                    case "vicex-sync":   // vicex-sync <vicex 0|1><kerosene 0|1>, e.g. 10
                        s.Set("ViceX", arg.Substring(0, 1)); s.ModMenu = arg.Substring(1, 1) == "1";
                        s.Save();   // (the active profile's switches, as the Mod menu page keeps them)
                        ViceX.Sync(s);
                        Console.WriteLine("on=" + ViceX.On(s) + " hasMenu=" + Game.HasModMenu + " NO_MODS=" + (Game.ChildEnvironment(s, false).ContainsKey("LARP_NO_MODS") ? "1" : "0"));
                        foreach (string f in Directory.GetFiles(Game.ModsDir)) Console.WriteLine("  " + Path.GetFileName(f));
                        return 0;
                    case "kerosene":   // kerosene [check|install|back|keys|compat <asi>]: the official Kerosene (Kerosene.cs)
                    {
                        string mods = Game.ModsDir;
                        if (arg == "back") Console.WriteLine("back from " + Kerosene.Rollback(mods, true));
                        else if (arg == "keys") Kerosene.EnsureKeys(mods, null);
                        else if (arg == "compat") Console.WriteLine("compat: " + (Kerosene.Incompatible(args[3], Path.Combine(mods, "ViceHook.dll")) ?? "ok"));
                        else if (arg == "check" || arg == "install")
                        {
                            Kerosene.Offer o = Kerosene.Latest();
                            Console.WriteLine("latest " + (o == null ? "-" : o.Tag + " " + o.Zip.ZipUrl + " " + o.Zip.ZipSize + " sha256=" + o.Zip.Sha256) + " newer=" + Kerosene.Newer(o, mods, true));
                            if (arg == "install" && o != null) Kerosene.Install(o, Game.LarpDir, CancellationToken.None, n => { });
                        }
                        Console.WriteLine("installed=" + Kerosene.Describe(mods) + " pending=" + Kerosene.Pending(mods) + " previous=" + (Kerosene.HasPrevious(mods) ? Kerosene.PreviousTag(mods) + "|" + File.ReadAllText(Path.Combine(Kerosene.Prev(mods), "version.txt")) : "-"));
                        foreach (string k in Kerosene.HotkeyIni) Console.WriteLine("  " + k + "=" + ViceX.ReadIni(ViceX.KeroseneIni(mods), k));
                        return 0;
                    }
                    // ---- profiles ----
                    case "profiles":
                        Console.WriteLine("active=" + Profiles.Active + " data=" + s.DataDir + " backups=" + Profiles.Backups + (Profiles.Notice.Length > 0 ? " notice=" + Profiles.Notice : ""));
                        foreach (var p in Profiles.All())
                            Console.WriteLine("profile " + p.Id + (p.Id == Profiles.Active ? " [in use]" : "") + " name=\"" + p.Name + "\" color=" + p.Color + " avatar=" + (p.Avatar.Length > 0 ? p.Avatar : "-")
                                + " played=" + Profiles.ValueOf(s, p.Id, "PlayedSeconds", "0") + " last=" + Profiles.ValueOf(s, p.Id, "LastPlayed", "-")
                                + " modmenu=" + Profiles.ValueOf(s, p.Id, "ModMenu", "0") + " vicex=" + Profiles.ValueOf(s, p.Id, "ViceX", "0") + " dir=" + p.Dir);
                        return 0;
                    case "profile-add":
                        Profiles.Add(s, arg);
                        Console.WriteLine("added: " + string.Join(", ", Profiles.All().Select(p => p.Id + "=\"" + p.Name + "\"").ToArray()));
                        return 0;
                    case "profile-use":
                        Profiles.Use(s, int.Parse(arg));
                        Console.WriteLine("in use: " + Profiles.Active + " data=" + s.DataDir);
                        return 0;
                    case "profile-rename":
                        Profiles.Rename(int.Parse(arg), args.Length > 3 ? args[3] : "");
                        Console.WriteLine("renamed: \"" + Profiles.Read(int.Parse(arg)).Name + "\"");
                        return 0;
                    case "profile-photo":
                        Profiles.Photo(int.Parse(arg), args.Length > 3 ? args[3] : "");
                        Console.WriteLine("avatar=" + Profiles.Read(int.Parse(arg)).Avatar);
                        return 0;
                    case "profile-delete":   // profile-delete <n> keep|delete (the two choices of the dialog; keep if not said)
                    {
                        string how = args.Length > 3 ? args[3] : "keep";
                        if (how != "keep" && how != "delete") return Fail("profile-delete <n> keep|delete");
                        if (how == "keep")
                        {
                            string zip = Profiles.DeleteKeepingSaves(s, int.Parse(arg));
                            Console.WriteLine("saves kept: " + (zip.Length > 0 ? zip : "(no saves)"));
                        }
                        else Profiles.Delete(s, int.Parse(arg));
                        Console.WriteLine("deleted " + arg + " (Recycle Bin); in use: " + Profiles.Active);
                        return 0;
                    }
                    case "nv-status":   // what the NVIDIA fix would see: the GPU, the crash, larp.exe, the heap now (no Administrator)
                    {
                        Console.WriteLine("gpu=" + hw.GpuName + " nvidia=" + hw.IsNvidia + " vram=" + hw.VramGb.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture)
                                          + " crash=" + (Report.CrashLog(s) ?? "-") + " deviceRemoved=" + NvFix.IsDeviceRemoved(s));
                        Console.WriteLine("active larp=" + Game.LarpExe + " knows nv-profile=" + (File.Exists(Game.LarpExe) && NvFix.Knows(Game.LarpExe)));
                        string exe = NvFix.Exe();
                        Console.WriteLine("exe=" + (exe ?? "(none: no larp with nv-profile)"));
                        if (exe == null) return 0;
                        string said;
                        int now = NvFix.Status(exe, out said);
                        Console.WriteLine("heap=" + now + " (0: driver default 512 MiB, -1: unknown) want=" + NvFix.MbFor(hw) + " offer fix=" + (now < NvFix.MbFor(hw)));
                        Console.WriteLine("larp says: " + said);
                        return 0;
                    }
                    case "nv-fix-command":   // what "Fix" would run (it is not run) and the line to paste by hand
                    {
                        string exe = NvFix.Exe();
                        if (exe == null) return Fail("no larp with nv-profile");
                        int mb = arg.Length > 0 ? int.Parse(arg) : NvFix.MbFor(hw);
                        Console.WriteLine("runas: \"" + exe + "\" " + NvFix.Arguments(mb));
                        Console.WriteLine("powershell: " + NvFix.Command(exe, NvFix.Arguments(mb)));
                        return 0;
                    }
                    case "migrate":
                        // At this start Program already ran it (once): run again (it does nothing more once done), what it moved.
                        Profiles.Initialize(s);
                        Console.WriteLine("active=" + Profiles.Active + (Profiles.Notice.Length > 0 ? " notice=" + Profiles.Notice : ""));
                        Console.Write(Profiles.Moves.Length > 0 ? Profiles.Moves : "nothing moved\n");
                        return 0;
                    case "backup":   // the copy made before each start (Game.BackupSaves), into the active profile's
                        Game.BackupSaves(s);
                        foreach (var b in SaveTools.List()) Console.WriteLine(b.Dir + " | " + b.Label + " | " + b.Bytes);
                        return 0;
                    case "env":
                        foreach (var kv in Game.ChildEnvironment(s, false))
                            if (kv.Key.StartsWith("LARP_", StringComparison.OrdinalIgnoreCase)) Console.WriteLine(kv.Key + "=" + kv.Value);
                        return 0;
                    case "playtime":
                        Console.WriteLine(s.Get("PlayedSeconds", "-") + " " + s.Get("LastPlayed", "-"));
                        return 0;
                    case "larp-defaults":
                        DataReset.LarpDefaults(s); s.Save();
                        Console.WriteLine("larp defaults; F10 settings to the Recycle Bin: " + (arg == "f10" ? DataReset.ClearGameMenuSettings() : 0));
                        Console.WriteLine("command: " + Game.CommandLine(s));
                        return 0;
                    case "wipe":
                    {
                        if (arg != "keep" && arg != "all") return Fail("wipe keep|all");
                        var r = DataReset.Wipe(arg == "all");
                        foreach (string p in r.Recycled) Console.WriteLine("recycled " + p);
                        foreach (string p in r.Deleted) Console.WriteLine("deleted " + p);
                        foreach (string p in r.Kept) Console.WriteLine("kept " + p);
                        foreach (string p in r.Failed) Console.WriteLine("FAILED " + p);
                        return 0;
                    }
                    case "menu-update":
                    {
                        MenuUpdate.Offer o = MenuUpdate.Check(Game.ModsDir);
                        if (o == null) { Console.WriteLine("nothing to update"); return 0; }
                        MenuUpdate.Install(o, Game.LarpDir, CancellationToken.None, n => { });
                        Console.WriteLine("updated to " + MenuUpdate.Installed(Game.ModsDir));
                        return 0;
                    }
                    case "menu-check":
                    {
                        Console.WriteLine("installed menu: " + MenuUpdate.Installed(Game.ModsDir) + " feed " + Updater.Feed);
                        MenuUpdate.Offer o = MenuUpdate.Check(Game.ModsDir);
                        Console.WriteLine(o == null ? "would offer nothing" : "would offer " + o.Tag + " " + o.Stamp + " (" + o.Zip.ZipName + ")");
                        return 0;
                    }
                }
                return Fail("unknown command " + cmd);
            }
            catch (Exception e) { return Fail(e.GetBaseException().Message); }
        }
    }
}
