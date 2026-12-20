using System;
using System.IO;
using System.Threading;
using System.Linq;
using System.Collections.Generic;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using Row = System.Collections.Generic.Dictionary<string,object>;
namespace Pasttelito {
public sealed partial class Ui {
 static IEnumerable<DependencyObject> ChildrenOf(DependencyObject parent){
 foreach(var child in LogicalTreeHelper.GetChildren(parent).OfType<DependencyObject>()){
 yield return child;
 foreach(var item in ChildrenOf(child)) yield return item;
 }}
 internal void TestCards(Settings config){
 s=config;
 using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("Pasttelito.Main.xaml"))
 w=(Window)System.Windows.Markup.XamlReader.Load(stream);
 settingsBody=new StackPanel();dialogTitle=new TextBlock();dialogText=new TextBlock();
 dialogYes=new Button();dialogNo=new Button();dialogCheck=new CheckBox();dialogCheck2=new CheckBox();overlayDialog=new Grid();
 foreach(bool moved in new[]{false,true}){
 if(moved)s.RawSet(ShaderFolder.Prefix+"larp",Game.LauncherDir+"-disk");
 settingsBody.Children.Clear();ShaderRow(Engines.Larp);
 var controls=ChildrenOf(settingsBody).ToList();
 var labels=controls.OfType<Button>().Select(b=>b.Content.ToString()).ToList();
 if(!controls.OfType<TextBlock>().Any(t=>t.Text==Engines.CacheDir("larp"))||
 !labels.Contains(L.T("Abrir","Open"))||!labels.Contains(L.T("Cambiar","Change"))||
 labels.Contains(L.T("Volver a la carpeta original","Return to original folder"))!=moved)throw new Exception("shader row");
 s.RawRemove(ShaderFolder.Prefix+"larp");
 }
 Console.WriteLine("OK shaders WPF path / open / change / return");
 foreach(bool busy in new[]{true,false}){
 versionBusy=busy;settingsBody.Children.Clear();ModMenuTab();
 var tree=ChildrenOf(settingsBody).ToList();
 if(tree.OfType<Button>().Single(b=>object.Equals(b.Content,L.T("Agregar mod...","Add mod..."))).IsEnabled==busy)throw new Exception("add mod busy");
 var buttons=tree.OfType<Button>().Where(b=>object.Equals(b.Content,L.T("Buscar actualización","Check for update"))).ToArray();
 if(buttons.Length!=3||buttons.Any(b=>b.IsEnabled==busy))throw new Exception("12 update buttons");
 if(tree.OfType<CheckBox>().Take(3).Any(b=>b.IsEnabled==busy))throw new Exception("12 switches");
 if(!tree.OfType<TextBlock>().Any(t=>t.Text.EndsWith(Game.ModsDir))||!tree.OfType<TextBlock>().Any(t=>t.Text.EndsWith(ViceX.Folder(Game.ModsDir))))throw new Exception("13 notes");
 if(!busy){
 versionBusy=true;
 foreach(var button in buttons){
 dialogText.Text="";button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
 if(dialogText.Text.Length==0)throw new Exception("12 stale click");}
 }}
 Console.WriteLine("OK 12-13 WPF busy controls, stale clicks, paths");
 versionBusy=false;
 LaunchNow();
 if(!dialogText.Text.Contains(@"bin\mods\homestead.dll") || dialogYesAction==null)throw new Exception("11 external play warning");
 CloseDialog(false);
 var active=LarpOptions.Active;
 active.Known=true;active.Env.Add("LARP_NO_MODS");
 s.ModMenu=false;
 string duplicate=Path.Combine(Game.ModsDir,"homestead.dll");
 File.WriteAllText(duplicate,"extra");
 s.ModMenu=true;
 string asi=Path.Combine(Game.ModsDir,ModFiles.Asi);
 string extra=File.Exists(asi)?asi+".off":asi;
 File.WriteAllText(extra,"manual");
 LaunchNow();
 if(!dialogText.Text.Contains(asi+".off")||dialogYesAction==null)throw new Exception("88 mixed pair warning");
 CloseDialog(false);
 File.Move(extra,extra+".saved88");
 File.Move(duplicate+".off",duplicate+".backup88");
 LaunchNow();
 if(!dialogText.Text.Contains(duplicate)||dialogYesAction==null)throw new Exception("88 external Homestead warning");
 CloseDialog(false);
 File.Move(duplicate+".backup88",duplicate+".off");
 s.ModMenu=false;
 LaunchNow();
 if(!dialogText.Text.Contains("homestead.dll.off") || dialogYesAction==null)throw new Exception("8 conflict warning");
 CloseDialog(false);
 File.Move(duplicate,duplicate+".extra");
 s.ModMenu=true;
 Console.WriteLine("OK 8 and 11 WPF launch warnings");
 }
}
partial class Sandbox {
 static void Put(string p,string v) { Directory.CreateDirectory(Path.GetDirectoryName(p)); File.WriteAllText(p,v); }
 static void Check(bool b,string test) { if(!b)throw new Exception(test); }
 static void Reject<T>(Action a) where T:Exception { try{a();} catch(T){return;} throw new Exception("expected "+typeof(T)); }
 static string P(string p){return Path.Combine(Game.ModsDir,p);}
 static void TestUserMods(Settings s){
 string root=Game.ModsDir, saved=root+".before-user", work=Path.Combine(Game.LauncherDir,"user-test");
 Directory.Move(root,saved);
 Directory.CreateDirectory(work);
 string hook=Path.GetFullPath(Path.Combine(Game.LauncherDir,@"..\modmenu\ViceHook.dll"));
 File.Copy(hook,Path.Combine(LarpVersions.FreshMods,"ViceHook.dll"),true);
 byte[] pe=File.ReadAllBytes(hook);
 string zip=Path.Combine(work,"Demo.zip"), key=@"plugins\Demo.asi", ini=@"plugins\Demo\settings.ini";
 Action<string,string> pack=(extra,value)=>{
 using(var stream=File.Create(zip))
 using(var z=new System.IO.Compression.ZipArchive(stream,System.IO.Compression.ZipArchiveMode.Create)){
 using(var f=z.CreateEntry("Wrapper/larp/mods/plugins/Demo.asi").Open())f.Write(pe,0,pe.Length);
 foreach(string path in new[]{"Demo/settings.ini","Demo/image.png","Demo/skip.exe","Demo/run.bat","Demo/test.ps1","ViceHook.dll",extra})
 using(var f=new StreamWriter(z.CreateEntry("Wrapper/larp/mods/plugins/"+path).Open()))f.Write(value);
 z.CreateEntry("Wrapper/victory/mods/wrong.dll");
 }};
 bool menu=s.ModMenu;s.ModMenu=false;
 pack("Demo/info.txt","v1");
 UserMods.Add(zip);
 ViceX.Sync(s);
 Check(File.Exists(P(key))&&File.Exists(P(ini))&&ViceX.OwnHook(root)&&File.Exists(P("ViceHook.dll"))&&
 !File.Exists(P(@"plugins\ViceHook.dll"))&&!File.Exists(P(@"plugins\Demo\skip.exe"))&&
 !File.Exists(P(@"plugins\Demo\run.bat"))&&!File.Exists(P(@"plugins\Demo\test.ps1")),"ZIP data and hook");
 Check(!Game.ChildEnvironment(s,false).ContainsKey("LARP_NO_MODS")&&Game.ChildEnvironment(s,true).ContainsKey("LARP_NO_MODS"),"user env");
 string clone=Path.Combine(work,"clone");LarpVersions.CopyTree(root,clone);
 Check(UserMods.List(clone).Single().Owned.Matches(key,Path.Combine(clone,key)),"portable receipt");
 Console.WriteLine("OK user ZIP, data, variants, bundled ViceHook without Kerosene, copied receipt");
 UserMods.Change("Demo",false);
 Check(File.Exists(P(key+".off"))&&Game.ChildEnvironment(s,false).ContainsKey("LARP_NO_MODS"),"off");
 Put(P(ini),"custom");Put(P(@"plugins\Demo\created.dat"),"new");
 pack("Demo/info.txt","v2");UserMods.Add(zip);
 Check(File.Exists(P(key+".off"))&&File.ReadAllText(P(ini))=="custom"&&File.ReadAllText(P(@"plugins\Demo\image.png"))=="v2","update");
 UserMods.Change("Demo.asi",true);
 Check(File.Exists(P(key))&&!File.Exists(P(key+".off")),"on");
 Console.WriteLine("OK user off, update while off, custom INI, on");
 pack("../../escape.txt","bad");Reject<InvalidDataException>(()=>UserMods.Add(zip));
 pack("CON.txt","bad");Reject<InvalidDataException>(()=>UserMods.Add(zip));
 pack("game.rpf","bad");Reject<InvalidDataException>(()=>UserMods.Add(zip));
 string unsafeZip=Path.Combine(work,"unsafe.zip");
 using(var z=System.IO.Compression.ZipFile.Open(unsafeZip,System.IO.Compression.ZipArchiveMode.Create))
 using(var f=new StreamWriter(z.CreateEntry("sample/main.lua").Open()))f.Write("test");
 byte[] plain=File.ReadAllBytes(unsafeZip);
 int central=BitConverter.ToInt32(plain,plain.Length-6);
 Put(P("ViceLua.asi"),"host");
 foreach(int field in new[]{6,central+8,central+41,central+16}){
 byte[] bad=(byte[])plain.Clone();
 if(field==central+41)bad[field]=0xa0;else bad[field]^=1;
 File.WriteAllBytes(unsafeZip,bad);
 Reject<InvalidDataException>(()=>UserMods.Add(unsafeZip));
 Check(!File.Exists(P(@"scripts\sample\main.lua")),"no unsafe script");}
 File.WriteAllBytes(unsafeZip,plain);UserMods.Add(unsafeZip);Check(File.Exists(P(@"scripts\sample\main.lua")),"lua folder");
 UserMods.Change("sample",false);Check(File.Exists(P(@"scripts\sample\main.lua.off")),"lua off");UserMods.Change("sample",null);File.Delete(P("ViceLua.asi"));
 Reject<InvalidDataException>(()=>UserMods.Add(unsafeZip));
 Console.WriteLine("OK user ZIP encryption flags, symlink and CRC");
 Put(P(@"plugins\Demo\collision.txt"),"mine");
 pack("Demo/collision.txt","v3");Reject<IOException>(()=>UserMods.Add(zip));
 Check(File.ReadAllText(P(@"plugins\Demo\image.png"))=="v2"&&File.ReadAllText(P(@"plugins\Demo\collision.txt"))=="mine"&&
 File.ReadAllText(P(@"plugins\Demo\info.txt"))=="v2","rollback");
 Console.WriteLine("OK user traversal, device, RPF, collision and rollback");
 UserMods.Change("Demo",null);
 Check(!File.Exists(P(key))&&!File.Exists(P(@"plugins\Demo\image.png"))&&File.ReadAllText(P(ini))=="custom"&&
 File.ReadAllText(P(@"plugins\Demo\created.dat"))=="new","remove unchanged only");
 Put(P(@"scripts\manual\main.lua"),"manual");s.ModMenu=false;Check(Game.ChildEnvironment(s,false).ContainsKey("LARP_NO_MODS"),"found ones do not turn mods on");
 Check(UserMods.List(root).Single().Owned==null,"detect");
 Reject<IOException>(()=>UserMods.Change("manual",null));
 UserMods.Change("manual",false);UserMods.Change("manual",true);
 string lua=Path.Combine(work,"manual.lua");Put(lua,"other");Reject<InvalidDataException>(()=>UserMods.Add(lua));
 string dll=Path.Combine(work,"Road.dll");Put(dll,"bad");Reject<InvalidDataException>(()=>UserMods.Add(dll));
 File.Copy(hook,dll,true);UserMods.Add(dll);Check(File.Exists(P("Road.dll")),"loose dll");
 UserMods.Change("Road",null);
 string twice=Path.Combine(work,"Twice.asi");File.Copy(hook,twice,true);UserMods.Add(twice);
 Directory.CreateDirectory(P("plugins"));File.Move(P("Twice.asi"),P(@"plugins\Twice.asi"));File.WriteAllText(P(".pasttelito-user-Twice.asi.sha256"),File.ReadAllText(P(".pasttelito-user-Twice.asi.sha256")).Replace("Twice.asi",@"plugins\Twice.asi"));
 Reject<IOException>(()=>UserMods.Add(twice));Check(File.Exists(P(@"plugins\Twice.asi")),"same name elsewhere");UserMods.Change("Twice",null);
 byte[] viseMod=File.ReadAllBytes(hook);string viseFile=Path.Combine(work,"ForVise.asi");
 string latin=System.Text.Encoding.GetEncoding(28591).GetString(viseMod);
 latin=System.Text.RegularExpressions.Regex.Replace(latin,"ViceHook\\.dll","ViceXook.dll",System.Text.RegularExpressions.RegexOptions.IgnoreCase);latin=System.Text.RegularExpressions.Regex.Replace(latin,"V\0i\0c\0e\0H\0o\0o\0k","V\0i\0c\0e\0X\0o\0o\0k",System.Text.RegularExpressions.RegexOptions.IgnoreCase)+"vise_plugin_init";
 File.WriteAllBytes(viseFile,System.Text.Encoding.GetEncoding(28591).GetBytes(latin));Reject<InvalidDataException>(()=>UserMods.Add(viseFile));
 Func<string,string[],string> zipOf=(name,items)=>{string z=Path.Combine(work,name);using(var f=System.IO.Compression.ZipFile.Open(z,System.IO.Compression.ZipArchiveMode.Create))foreach(string i in items)
  using(var o=f.CreateEntry(i).Open()){byte[] b=i.EndsWith(".asi")?File.ReadAllBytes(hook):System.Text.Encoding.ASCII.GetBytes("x");o.Write(b,0,b.Length);}return z;};
 UserMods.Add(zipOf("a1.zip",new[]{"plugins/ViceLua.asi","scripts/Radio/main.lua"}));UserMods.Add(zipOf("a2.zip",new[]{"plugins/ViceLua.asi","scripts/Weather/main.lua"}));
 Check(File.Exists(P(@"scripts\Radio\main.lua"))&&File.Exists(P(@"scripts\Weather\main.lua")),"two Lua mods with one host");
 UserMods.Add(Path.Combine(work,"a1.zip"));Check(File.Exists(P(@"plugins\ViceLua.asi")),"Lua host updated with its mod");
 Reject<InvalidDataException>(()=>UserMods.Add(zipOf("ViceHook-Trainer.zip",new[]{"main.lua"})));UserMods.List(Game.ModsDir);
 UserMods.Change("Weather",null);UserMods.Change("Radio",null);Check(!File.Exists(P(@"plugins\ViceLua.asi")),"host goes with its mod");
 string host17=Path.Combine(work,"ViceLua.asi");File.Copy(hook,host17,true);UserMods.Add(host17);UserMods.Add(Path.Combine(work,"a2.zip"));
 Check(File.Exists(P("ViceLua.asi"))&&!File.Exists(P(@"plugins\ViceLua.asi"))&&File.Exists(P(@"scripts\Weather\main.lua")),"the Lua host here stays");
 UserMods.Change("Weather",null);UserMods.Change("ViceLua",null);
 string demo=zipOf("demo17.zip",new[]{"Demo17.asi","Demo17.ini"});UserMods.Add(demo);File.WriteAllText(P("Demo17.ini"),"mine");UserMods.Change("Demo17",null);UserMods.Add(demo);
 Check(File.Exists(P("Demo17.asi"))&&File.ReadAllText(P("Demo17.ini"))=="mine","added again over its settings");
 File.Copy(hook,P(@"plugins\Demo17.asi"));UserMods.Change("Demo17.asi",false);Check(File.Exists(P("Demo17.asi.off"))&&File.Exists(P(@"plugins\Demo17.asi")),"same name by hand");
 UserMods.Change("Demo17.asi",null);File.Delete(P(@"plugins\Demo17.asi"));File.Delete(P("Demo17.ini"));
 string cli=Path.Combine(work,"ConsoleTest.asi");File.Copy(hook,cli,true);Put(Path.Combine(work,"ConsoleTest.ini"),"a=1");
 foreach(string cmd in new[]{"mod-add","mod-list","mod-off","mod-on","mod-remove"}){
 Check(LvCommands.Run(new[]{"--lv",cmd,cmd=="mod-add"?cli:"ConsoleTest"},s,new Hardware())==0,cmd);
 if(cmd=="mod-off")Check(File.Exists(P(@"ConsoleTest.asi.off")),cmd);}
 Check(!File.Exists(P(@"ConsoleTest.asi"))&&!File.Exists(P(@"ConsoleTest.asi.off")),"CLI remove");
 Console.WriteLine("OK user --lv mod-add/list/off/on/remove");
 Console.WriteLine("OK user safe removal, detected Lua, manual collision, invalid and valid loose DLL");
 Directory.Move(root,Path.Combine(work,"done"));Directory.Move(saved,root);s.ModMenu=menu;
 }
 static void ShaderMoves(Settings s){
 string drive=Game.LauncherDir+"-disk",other=drive+"2",original=Engines.CacheDir("larp");
 Directory.CreateDirectory(drive);Directory.CreateDirectory(other);
 string file=Path.Combine(original,@"shaders\large"),list=Path.Combine(Game.LarpHome,@"cache-v06\pipelines\created-pipelines.bin");
 Put(file,"");File.WriteAllBytes(file,new byte[3*1024*1024]);Put(list,"list");
 Put(Path.Combine(Game.LarpHome,@"cache-lmb\pipelines\blobs-test\x"),"blob");
 Put(Path.Combine(original,"mine"),"keep");
 DateTime stamp=DateTime.UtcNow.AddDays(-4);File.SetLastWriteTimeUtc(file,stamp);
 Action<string,bool> move=(p,reuse)=>Check(ShaderFolder.Move("larp",p,reuse,CancellationToken.None,null,null)=="","cleanup");
 Reject<IOException>(()=>move(original,false));
 Reject<IOException>(()=>move(Game.LauncherDir,false));
 using(var stop=new CancellationTokenSource()){
 Reject<OperationCanceledException>(()=>ShaderFolder.Move("larp",drive,false,stop.Token,n=>{if(n>0&&n<99)stop.Cancel();},null));}
 Check(File.Exists(file)&&!Directory.GetFileSystemEntries(drive).Any()&&s.CacheDir==original,"cancel");
 s.Save();
 using(File.Open(Settings.FilePath,FileMode.Open,FileAccess.Read,FileShare.Read))
 Reject<IOException>(()=>move(drive,false));
 Check(File.Exists(file)&&!Directory.GetFileSystemEntries(drive).Any()&&s.CacheDir==original,"publication rollback");
 string linked=Path.Combine(original,@"shaders\link");
 using(var link=System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("cmd.exe","/c mklink /J \""+linked+"\" \""+other+"\""){UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true}))link.WaitForExit();
 Check(Directory.Exists(linked),"shader junction made");
 Reject<IOException>(()=>move(drive,false));
 Directory.Delete(linked);
 Check(File.Exists(file)&&!Directory.GetFileSystemEntries(drive).Any(),"shader junction rejected");
 Console.WriteLine("OK shaders cancel mid-file / locked settings rollback / protected paths / junction");
 move(drive,false);
 string root=Path.Combine(drive,@"ItsNotPasttelito-shaders\larp"),dest=Path.Combine(root,@"cache\shaders\large");
 Check(s.CacheDir==Path.Combine(root,"cache")&&Settings.Load().Get("ShaderFolder.larp","")==drive&&
 File.GetLastWriteTimeUtc(dest)==stamp&&!File.Exists(file)&&File.Exists(Path.Combine(original,"mine"))&&
 File.ReadAllText(Path.Combine(root,@"cache-v06\pipelines\created-pipelines.bin"))=="list"&&!File.Exists(list)&&
 File.ReadAllText(Path.Combine(root,@"cache-lmb\pipelines\blobs-test\x"))=="blob","all caches");
 Check(LarpVersions.ShaderCacheSize(s.CacheDir)==3*1024*1024&&!ShaderFolder.Changed("vodka"),"size and isolation");
 Console.WriteLine("OK shaders move all larp caches / timestamps / settings");
 Directory.Move(drive,drive+".offline");
 Reject<IOException>(()=>ShaderFolder.Require("larp"));
 Reject<IOException>(()=>move(null,false));
 Check(!Directory.Exists(drive)&&s.CacheDir!=original,"missing disk");
 Directory.Move(drive+".offline",drive);
 ShaderFolder.Require("larp");
 Console.WriteLine("OK shaders missing disk / retry");
 string existing=Path.Combine(other,@"ItsNotPasttelito-shaders\larp\cache\shaders\existing");Put(existing,"other");
 Reject<ShaderFolder.Occupied>(()=>move(other,false));
 Check(File.Exists(dest)&&File.ReadAllText(existing)=="other","conflict");
 move(other,true);
 Check(File.Exists(dest)&&!File.Exists(Path.Combine(s.CacheDir,@"shaders\large")),"no merge");
 ShaderFolder.Save("larp",null);
 Check(File.Exists(existing)&&File.Exists(dest)&&s.CacheDir==original,"forget only");
 move(drive,true);move(null,false);
 Check(s.CacheDir==original&&File.Exists(file)&&File.Exists(list)&&!File.Exists(dest)&&!Settings.Load().Has("ShaderFolder.larp"),"return");
 Console.WriteLine("OK shaders existing cache / fallback / return to original");
 Check(LvCommands.Run(new[]{"--lv","shaders-move","vodka",drive},s,new Hardware())==0,"vodka move");
 Put(Path.Combine(Engines.CacheDir("vodka"),@"shaders\x"),"test");
 Check(LvCommands.Run(new[]{"--lv","shaders-move","vodka","default"},s,new Hardware())==0&&
 File.Exists(Path.Combine(Engines.CacheDir("vodka"),@"shaders\x")),"vodka default");
 Console.WriteLine("OK shaders-move vodka / default");
 s.Set("EngineRepo.c9","test/engine");
 string custom=Engines.CacheDir("c9");Put(Path.Combine(custom,@"shaders\x"),"custom");
 ShaderFolder.Move("c9",other,false,CancellationToken.None,null,null);
 string changed=Engines.CacheDir("c9");
 Check(changed==Path.Combine(other,@"ItsNotPasttelito-shaders\c9")&&LarpVersions.ClearShaderCache(changed).Freed==6&&
 File.Exists(existing)&&File.Exists(file),"custom clear");
 ShaderFolder.Move("c9",null,false,CancellationToken.None,null,null);
 s.Remove("EngineRepo.c9");s.Save();
 Console.WriteLine("OK shaders custom engine / isolated clear");
 }
 [STAThread] static int Main(){
 try{
 var s=LarpVersions.Config=new Settings();
 Check(Game.IsInside(Settings.Home,Game.LauncherDir)&&Game.IsInside(Game.LocalAppData,Game.LauncherDir),"paths");
 if(System.Diagnostics.Process.GetCurrentProcess().ProcessName=="larp"){
 Check(Game.AnyGameRunning(),"process name");
 Reject<IOException>(()=>ProConsole.Apply(s,s.Copy(),null,null,(profile121,now)=>new Dictionary<string,string>{{"hdr","on"}}));
 Reject<IOException>(()=>UserMods.Add("blocked.lua"));
 Reject<IOException>(()=>ShaderFolder.Move("larp",null,false,CancellationToken.None,null,null));
 Reject<IOException>(()=>ViceX.Sync(s));
 Reject<IOException>(()=>Homestead.Place(s,Game.LarpDir,Profiles.Active,Path.Combine(Game.LauncherDir,"payload"),"RC18",CancellationToken.None));
 Console.WriteLine("OK simulated open game rejects sync and install");return 0;}
 ShaderMoves(s);
 Profiles.Initialize(s); Check(Profiles.Active==1,Profiles.Notice);
 Put(Path.Combine(s.DataDir,@"title\saves\story"),"save");
 // 1.0.16: no engine comes with the launcher, only the files the engines need.
 Check(!Game.HasLarp&&!LarpVersions.Local().Any()&&!ViceX.Writable&&LarpVersions.Use(s,"bundled")!=null,"no engine");
 Check(Game.SamePath(LarpVersions.Support,LarpVersions.Bundled),"support of an older install");
 string files=Path.Combine(Game.LauncherDir,"engine-files");
 Put(Path.Combine(files,@"bin\dlss\nvngx_dlss.dll"),"dlss");Put(Path.Combine(files,@"menu\ViceHook.dll"),"hook");
 string bare=Path.Combine(Game.LauncherDir,"bare");
 Put(Path.Combine(bare,Engines.Receipt),"eng:vodka:0.7.7\nvodka.exe\nskuza-oss/vodka\nflat");
 var vars=new SortedDictionary<string,string>();Engines.Vars(vars,bare);
 Check(vars["LARP_DLSS_PATH"]==Path.Combine(files,@"bin\dlss")&&vars["LARP_FSR_PATH"]==Path.Combine(files,@"bin\fsr"),"support files");
 Check((string)typeof(Engines).GetMethod("ModsFrom",BindingFlags.NonPublic|BindingFlags.Static).Invoke(null,new object[]{Engines.Vodka})==Path.Combine(files,"menu"),"fresh mods");
 // larp-more-better's own starting values, read from its package.
 var script=LarpDefaults.FromScript("$env:LARP_OUT = '1'\n$runtimeDefaults = [ordered]@{\n    LARP_A = '1'\n    LARP_B = $null\n    LARP_C = 'auto'\n}\n$env:LARP_D = '95'\n$env:LARP_E = Join-Path $bin 'x'\nif (-not $env:LARP_F) { $env:LARP_F = '0' }\n    $env:LARP_G = '1'\n");
 Check(string.Join(",",script.OrderBy(v=>v.Key,StringComparer.Ordinal).Select(v=>v.Key+"="+v.Value))=="LARP_A=1,LARP_C=auto,LARP_D=95,LARP_F=0","script values");
 var program=LarpDefaults.FromProgram(System.Text.Encoding.ASCII.GetBytes("\0MZ\"defaults\": {\"LARP_X\": \"9\"} {\"protocol\": \"run-v1\", \"paths\": {\"LARP_P\": \"p\"}, \"defaults\": {\n \"LARP_A\": \"1\", \"LARP_C\": \"auto\"\n}, \"LARP_Z\": \"1\""));
 Check(program.Count==2&&program["LARP_A"]=="1"&&program["LARP_C"]=="auto","program values");
 script["LARP_RT_OWN_COMPACTION"]="1";LarpDefaults.Adjust(script,new Hardware{GpuName="AMD Radeon RX 7800 XT",IsAmd=true,RamGb=64,VramGb=16},false,16,30.5);
 Check(script["LARP_RT_OWN_COMPACTION"]=="0"&&script["LARP_STREAM_POOL_12G"]=="1"&&script["LARP_DSTORAGE_CACHE_GB"]=="20"&&script["LARP_SUBRENDER_WORKERS"]=="8"&&!script.ContainsKey("LARP_INFLATE_CACHE_MB"),"values for an AMD card");
 LarpDefaults.Adjust(script,new Hardware{RamGb=16,VramGb=0},true,8,500);
 Check(!script.ContainsKey("LARP_RT_OWN_COMPACTION")&&script["LARP_STREAM_POOL_12G"]=="0"&&script["MIMALLOC_PURGE_DELAY"]=="10","values for an unknown card");
 LarpDefaults.FrameGeneration(script,"NVIDIA GeForce RTX 3060","frame_generation = 4x ; x\r\nframe_generator = default\r\n","",false,false,true);
 Check(script["LARP_FRAME_GENERATOR"]=="mvfg"&&script["LARP_FG_BACKEND"]=="streamline","frame generation");
 Func<string,string,string,bool,bool,string> fg=(gpu,ini,style,dll,folder)=>{var v=new Dictionary<string,string>();LarpDefaults.FrameGeneration(v,gpu,ini,style,dll,folder,true);return string.Join(",",v.OrderBy(kv=>kv.Key,StringComparer.Ordinal).Select(kv=>kv.Key.Substring(5)+"="+kv.Value));};
 Check(fg("NVIDIA GeForce RTX 4070","frame_generation = 3x","",false,false)=="FG_BACKEND=streamline,MFG_UNLOCKER=1"&&fg("NVIDIA GeForce RTX 4070","frame_generation = 3x","mfg_unlocker = 1\r\nmfg_unlocker = 0",true,false)=="FG_BACKEND=streamline"
  &&fg("NVIDIA GeForce RTX 4070","frame_generation = 2x","",false,false)=="FG_BACKEND=streamline"&&fg("NVIDIA GeForce RTX 3080","frame_generation = 3x","",false,true)=="FG_BACKEND=streamline"
  &&fg("AMD Radeon RX 7800 XT","","",false,false)=="FG_BACKEND=streamline","frame generation by card");
 Console.WriteLine("OK larp-more-better starting values");
 // Saves copied from elsewhere: a whole copy; and with a link in the origin to a copy cut short here, nothing is cleared.
 string from=Path.Combine(Game.LauncherDir,"vodka-data"),into=Path.Combine(s.DataDir,"");
 Put(Path.Combine(from,@"t1\saves\a"),"one");Put(Path.Combine(from,@"t1\storage\b"),"two");
 Check(Pasttelito.Migration.CopySaves(from,into,null).Copied==2&&File.ReadAllText(Path.Combine(into,@"t1\saves\a"))=="one"&&File.ReadAllText(Path.Combine(from,@"t1\saves\a"))=="one","saves copied");
 string cut=Path.Combine(into,@"t2\saves.copying");Put(Path.Combine(cut,"a"),"only");Put(Path.Combine(from,@"t2\saves\a"),"other");
 using(var link=System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("cmd.exe","/c mklink /J \""+Path.Combine(from,@"t2\storage")+"\" \""+cut+"\""){UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true}))link.WaitForExit();
 Check(Directory.Exists(Path.Combine(from,@"t2\storage")),"junction made");
 Reject<IOException>(()=>Pasttelito.Migration.CopySaves(from,into,null));
 Check(File.ReadAllText(Path.Combine(cut,"a"))=="only","linked origin kept");
 Directory.Delete(Path.Combine(from,@"t2\storage"));Directory.Delete(Path.Combine(into,"t1"),true);Directory.Delete(Path.Combine(into,"t2"),true);
 Console.WriteLine("OK saves from elsewhere / a linked origin is never cleared");
 Console.WriteLine("OK no engine included / support files / mods for a new engine");
 Put(Path.Combine(Game.LarpDir,@"bin\larp.exe"),"larp");
 Check(Game.HasLarp&&LarpVersions.Local().Single()=="bundled"&&ViceX.Writable,"larp of an older install kept");
 Migration(s);
 Put(P("ViceHook.dll"),"ours");
 Put(P("modmenu-version.txt"),"kerosene="+new string('a',40)+" vicehook="+new string('b',40));
 Put(P(@"plugins\Kerosene.asi"),"asi");
 Put(P(@"plugins\Kerosene\images\a.png"),"image");
 Put(P("vicehook.sha256"),ModFiles.Hash(P("ViceHook.dll")));
 File.WriteAllLines(P(ModFiles.Menu),new[]{"ViceHook.dll","vicehook.sha256",MenuUpdate.Marker,ModFiles.Asi,@"plugins\Kerosene\images\a.png"}.Select(key=>ModFiles.Hash(P(key))+" "+key));
 string vx=Path.Combine(Game.LauncherDir,"vx");
 Put(Path.Combine(vx,@"vicex\vicex_core.dll"),"core");Put(Path.Combine(vx,"vicex.dll"),"loader");
 typeof(ViceX).GetMethod("Place",BindingFlags.NonPublic|BindingFlags.Static).Invoke(null,new object[]{vx,Game.LarpDir,"v1.0.0"});
 string x=Path.Combine(Game.LauncherDir,"payload");
 Put(Path.Combine(x,"homestead.dll"),"RC16");
 Reject<InvalidDataException>(()=>Homestead.Place(s,Game.LarpDir,1,x,"RC16",CancellationToken.None));
 Put(Path.Combine(x,"ViceHook.dll"),"unwanted");
 Put(Path.Combine(x,@"Homestead\settings.ini"),"default");
 Put(Path.Combine(x,@"Homestead\notes.txt"),"readme");
 Reject<InvalidDataException>(()=>Homestead.Place(s,Game.LarpDir,1,x,"RC16",CancellationToken.None));
 Put(Path.Combine(x,@"Homestead\assets\item.png"),"old");
 Homestead.Place(s,Game.LarpDir,1,x,"RC16",CancellationToken.None);
 Check(File.Exists(P("homestead.dll.off")) && Directory.GetFiles(Profiles.Backups,"story",SearchOption.AllDirectories).Length==1,"backup");
 Put(P(@"Homestead\settings.ini"),"player"); Put(P(@"Homestead\pets"),"cat");
 Put(Path.Combine(x,@"Homestead\assets\item.png"),"new");
 Put(Path.Combine(x,"homestead.dll"),"RC17");
 Reject<OperationCanceledException>(()=>Homestead.Place(s,Game.LarpDir,1,x,"RC17",new CancellationToken(true)));
 Check(Homestead.Tag(Game.ModsDir)=="RC16","cancel");
 Homestead.Place(s,Game.LarpDir,1,x,"RC17",CancellationToken.None);
 Check(File.ReadAllText(P(@"Homestead\assets\item.png"))=="new"&&File.ReadAllText(P(@"Homestead\settings.ini"))=="player"&&File.ReadAllText(P(@"Homestead\pets"))=="cat"&&File.ReadAllText(P("ViceHook.dll"))=="ours","data");
 Console.WriteLine("OK install / incomplete / backup / cancel / update / data / hook");
 string id="eng:vodka:0.7.7",vodka=Engines.PathFor(id);
 Put(Path.Combine(vodka,Engines.Receipt),id+"\nvodka.exe\nskuza-oss/vodka\nflat");
 Put(Path.Combine(vodka,@"bin\vodka.exe"),"vodka");
 VodkaUpgrade(s,id);
 LarpVersions.CopyTree(Game.ModsDir,Path.Combine(vodka,"mods"));
 foreach(string motor in new[]{"bundled",id}){
 string err=LarpVersions.Use(s,motor); Check(err==null,err);
 for(int i=0;i<8;i++){
 bool k=s.ModMenu=(i&1)>0,v=(i&2)>0,h=s.HomesteadOn=(i&4)>0;
 s.Set("ViceX",v?"1":"0"); ViceX.Sync(s); ViceX.Sync(s);
 Check(Game.HasModMenu && File.Exists(P("ViceHook.dll"))==(k||h)&& File.Exists(P(@"plugins\Kerosene.asi"))==k&&File.Exists(P("vicex.dll"))==v&&File.Exists(P("homestead.dll"))==h&&File.Exists(P("homestead.dll.off"))!=h,"matrix "+i);
 var env=Game.ChildEnvironment(s,false);
 Check(env.ContainsKey("LARP_NO_MODS")==(i==0)&&Game.ChildEnvironment(s,true).ContainsKey("LARP_NO_MODS"),"env");
 Check(motor=="bundled"||env["LARP_MODS_DIR"]==Game.ModsDir,"flat");
 }
 Console.WriteLine("OK 8 states + shaders: "+motor);
 }
 Profiles.Add(s,"Another");Profiles.Use(s,2);
 Check(!s.HomesteadOn&&File.Exists(P("homestead.dll.off")),"off profile");
 string foreign=P("homestead.dll");
 File.Move(foreign+".off",foreign+".backup88");
 Put(foreign,"private");
 Profiles.Add(s,"Third");Profiles.Use(s,3);
 Check(Profiles.Active==3&&!s.HomesteadOn,"88 profile");
 Check(LarpVersions.Use(s,"bundled")==null&&LarpVersions.Use(s,id)==null,"88 engine");
 Check(File.ReadAllText(foreign)=="private"&&!File.Exists(foreign+".off"),"88 preserved");
 File.Move(foreign,foreign+".private");File.Move(foreign+".backup88",foreign+".off");
 Profiles.Use(s,2);
 Profiles.Use(s,1);Check(s.HomesteadOn&&File.Exists(P("homestead.dll")),"on profile");
 string hook119=Path.GetFullPath(Path.Combine(Game.LauncherDir,@"..\modmenu\ViceHook.dll")),own119=Path.Combine(Game.LauncherDir,"Own119.asi"),hand119=P(@"plugins\Hand119.asi");File.Copy(hook119,own119,true);UserMods.Add(own119);File.Copy(hook119,hand119);
 Func<string,bool> on119=n=>UserMods.List(Game.ModsDir).Single(i=>i.Name==n).On;
 Check(on119("Own119.asi")&&on119("Hand119.asi"),"119 on");
 Profiles.Use(s,2);Check(!on119("Own119.asi")&&on119("Hand119.asi"),"119 other profile without it");
 UserMods.Change("Hand119.asi",false);Profiles.Use(s,1);Check(on119("Own119.asi")&&on119("Hand119.asi"),"119 first one as it was");
 UserMods.Change("Own119.asi",false);Profiles.Use(s,2);Check(!on119("Own119.asi")&&!on119("Hand119.asi"),"119 second one as it was");
 UserMods.Change("Own119.asi",true);Directory.CreateDirectory(LarpVersions.FreshMods);File.Copy(hook119,Path.Combine(LarpVersions.FreshMods,"ViceHook.dll"),true);string now123=ModFiles.Hash(P("ViceHook.dll"));Put(P("ViceHook.dll"),"old hook");Put(P("vicehook.sha256"),ModFiles.Hash(P("ViceHook.dll")));
 File.WriteAllText(P(ModFiles.Menu),File.ReadAllText(P(ModFiles.Menu)).Replace(now123,ModFiles.Hash(P("ViceHook.dll"))));
 File.WriteAllLines(P(ModFiles.Menu),File.ReadAllLines(P(ModFiles.Menu)).Select(l=>l.EndsWith(" vicehook.sha256")?ModFiles.Hash(P("vicehook.sha256"))+" vicehook.sha256":l).ToArray());
 Check(ViceX.OwnHook(Game.ModsDir),"123 ours");ViceX.Sync(s);Check(ModFiles.Hash(P("ViceHook.dll"))==ModFiles.Hash(hook119)&&ViceX.OwnHook(Game.ModsDir),"123 a ViceHook that skipped the mods beside it is renewed");
 UserMods.Add(own119);Profiles.Use(s,1);Check(!on119("Own119.asi"),"119 an update turns nothing on");
 Profiles.Use(s,2);Check(on119("Own119.asi"),"119 kept on");File.Delete(P("Own119.asi"));Profiles.Use(s,1);Profiles.Use(s,2);Check(!on119("Own119.asi"),"119 missing file does not block");
 foreach(string k123 in s.Keys.Where(k=>k.EndsWith("ModsOn")||k.EndsWith("ModsOff")).ToArray())s.RawRemove(k123);s.Save();
 UserMods.Add(own119);UserMods.Change("Own119.asi",true);foreach(string k123 in s.Keys.Where(k=>k.EndsWith("ModsOn")||k.EndsWith("ModsOff")).ToArray())s.RawRemove(k123);ViceX.Sync(s);Check(on119("Own119.asi"),"123 one from before the switches of each profile stays on");
 UserMods.Change("Own119.asi",false);Profiles.Use(s,1);Check(on119("Own119.asi"),"123 the other profiles keep it on");Profiles.Use(s,2);Check(!on119("Own119.asi"),"123 off only here");
 Check(s.Keys.Any(k=>k.EndsWith("ModsOff")&&s.RawGet(k,"").Contains(Engines.Active.Key+":Own119.asi")),"123 each engine its own");
 UserMods.Change("Own119.asi",true);Profiles.Use(s,1);UserMods.Change("Own119.asi",false);Profiles.Use(s,2);s.RawRemove("P1.ModsOff");s.RawRemove("P1.ModsOn");
 UserMods.Leaving(2);Check(s.RawGet("P1.ModsOff","").Contains(Engines.Active.Key+":Own119.asi"),"125 the mods of a profile that goes stay off for the others");
 string strip125=Path.Combine(Path.GetTempPath(),"strip125");LarpVersions.CopyTree(Game.ModsDir,strip125);UserMods.Strip(strip125);
 Check(!File.Exists(Path.Combine(strip125,"Own119.asi"))&&UserMods.List(strip125).All(i=>i.Owned==null)&&UserMods.List(strip125).Any(i=>i.Name=="Hand119.asi")&&on119("Own119.asi"),"125 another engine does not get this one's mods");
 string f125=Path.Combine(Path.GetTempPath(),"f125.ini"),g125=Path.Combine(Path.GetTempPath(),"g125","T","settings.ini");
 File.WriteAllText(f125,ProConsole.Rewrite("",new Dictionary<string,string>{{"upscaler","fsr"},{"draw_distance","80%"}}));Directory.CreateDirectory(Path.GetDirectoryName(g125));File.WriteAllText(g125,"# mine\r\n[video]\r\nupscaler = dlss\r\nhdr = on\r\n");
 var read125=SharedSettings.ReadF10(f125);Check(read125.Count==2,"125 settings without a section are shared");SharedSettings.WriteF10(g125,read125);
 var now125=Components.Read(g125);Check(now125["upscaler"]=="fsr"&&now125["draw_distance"]=="80%"&&now125["hdr"]=="on"&&File.ReadAllLines(g125).Count(l=>l.StartsWith("upscaler"))==1,"125 and put in place");
 string cut125=Path.Combine(Path.GetTempPath(),"cut125");Directory.CreateDirectory(Path.Combine(cut125,".move-"+new string('a',32),"shaders"));Directory.CreateDirectory(Path.Combine(cut125,".move-mine"));s.RawSet("ShaderMoving",Path.Combine(cut125,".move-"+new string('a',32))+"|"+Path.Combine(cut125,".move-mine"));ShaderFolder.CleanCut();
 Check(Directory.GetDirectories(cut125).Length==1&&!s.RawHas("ShaderMoving"),"125 a copy of shaders cut short is cleaned, and only it");
 string game125=s.GameDir;s.GameDir=Path.Combine(Settings.Home,"Juego");Directory.CreateDirectory(s.GameDir);s.Save();Reject<IOException>(()=>DataReset.Wipe(false));Check(Directory.Exists(s.GameDir),"125 the game is never cleared");Directory.Delete(s.GameDir);s.GameDir=game125;s.Save();
 string pr125=Path.Combine(Path.GetTempPath(),"pr125"),on125=Path.Combine(pr125,"1","data-online","T","saves","a");Directory.CreateDirectory(Path.GetDirectoryName(on125));File.WriteAllText(on125,"x");
 string cut126=Path.Combine(pr125,"1","data","T","saves.replaced","a");Directory.CreateDirectory(Path.GetDirectoryName(cut126));File.WriteAllText(cut126,"x");
 string zip129=Path.Combine(pr125,"1","save-backups","a.zip"),lb129=Path.Combine(Path.GetTempPath(),"lb129");Directory.CreateDirectory(Path.GetDirectoryName(zip129));File.WriteAllText(zip129,"x");
 foreach(string f in new[]{@"save-backups\a",@"data-online\T\saves\a",@"data\T\saves\a",@"cache\a"}){Directory.CreateDirectory(Path.GetDirectoryName(Path.Combine(lb129,f)));File.WriteAllText(Path.Combine(lb129,f),"x");}
 DataReset.WipeLarp(lb129,false,new DataReset.Report());Check(File.Exists(Path.Combine(lb129,@"save-backups\a"))&&File.Exists(Path.Combine(lb129,@"data-online\T\saves\a"))&&File.Exists(Path.Combine(lb129,@"data\T\saves\a"))&&!Directory.Exists(Path.Combine(lb129,"cache")),"129 larp saves");
 DataReset.WipeProfiles(pr125,new DataReset.Report());Check(File.Exists(zip129)&&File.Exists(on125)&&File.Exists(cut126),"126 every save of a profile stays");
 s.Set("Vk.resolution","1920x1080");DataReset.LarpDefaults(s);Check(!s.Has("Vk.resolution"),"125 reset clears Vodka's options");Console.WriteLine("OK final review");
 UserMods.Add(own119);UserMods.Change("Own119.asi",null);File.Delete(P(@"plugins\Hand119.asi.off"));Profiles.Use(s,1);
 Check(!File.ReadAllText(Settings.FilePath).Contains("Own119"),"119 removed from every profile");
 Console.WriteLine("OK 119 each profile its own mods");
 Check(LarpVersions.Use(s,"bundled")==null&&LarpVersions.Use(s,id)==null,"88 restore both engines");
 foreach(string folder in new[]{Path.Combine(Game.LarpDir,@"bin\mods"),Path.Combine(Game.LarpDefaultHome,"mods")}){
 string f=Path.Combine(folder,"homestead.dll");Put(f,"other");Reject<IOException>(()=>ViceX.Sync(s));Check(File.ReadAllText(f)=="other","foreign");File.Move(f,f+".disabled");
 }
 Console.WriteLine("OK profiles + both duplicate paths");
 Directory.Move(Game.ModsDir,Path.Combine(Game.LarpDir,".pasttelito-mods-backup"));MenuUpdate.Recover(Game.LarpDir);
 Check(Homestead.Tag(Game.ModsDir)=="RC17","recover");
 s.ModMenu=false;s.HomesteadOn=false;
 Put(P("vicehook.sha256"),new string('0',64));ViceX.Sync(s);Check(File.Exists(P("ViceHook.dll")),"foreign untouched");Put(P("vicehook.sha256"),Updater.Sha256Of(P("ViceHook.dll")));ViceX.Sync(s);Check(File.Exists(P("ViceHook.dll.off")),"foreign hook");
 string tag="v0.2.0-rc.16",name="Homestead-0.2.0-rc.16.zip",platform="Homestead-0.2.0-rc.16-windows-x64.zip",sha=new string('a',64);
 Check(Homestead.Checksum(sha+" *"+name+"\r\n",name)==sha,"hash");
 Reject<InvalidDataException>(()=>Homestead.Checksum(sha+" other.zip",name));
 Func<string,string,Row> asset=(t,n)=>new Row{{"name",n},{"size",128},{"browser_download_url",Homestead.Page+"/releases/download/"+t+"/"+n}};
 string app="app-v1.0.0";
 var z=asset(tag,name);
 var rows=new object[]{
 new Row{{"draft",false},{"tag_name",app},{"assets",new object[]{asset(app,"Homestead.exe"),asset(app,"SHA256SUMS.txt")}}},
 new Row{{"draft",false},{"prerelease",true},{"tag_name",tag},{"assets",new object[]{asset(tag,"Homestead.exe"),asset(tag,platform),z,asset(tag,"SHA256SUMS.txt"),asset(tag,"THIRD-PARTY.txt")}}}};
 var selected=Homestead.SelectRelease(rows);
 Check(selected.Tag==tag&&selected.ZipName==name,"RC16 exact ZIP");
 Reject<InvalidDataException>(()=>Homestead.Install(s,Game.LarpDir,1,new Release{Tag=tag,ZipName=platform,ZipUrl=(string)asset(tag,platform)["browser_download_url"]},CancellationToken.None,n=>{}));
 z["browser_download_url"]="https://example.invalid/"+name;Reject<InvalidDataException>(()=>Homestead.SelectRelease(rows));
 Console.WriteLine("OK recovery + unknown hook + checksum + RC + foreign URL");
 string zip=Path.Combine(Game.LauncherDir,"test.zip");
 System.IO.Compression.ZipFile.CreateFromDirectory(x,zip);
 var rel=new Release{ZipUrl=new Uri(zip).AbsoluteUri,ZipSize=new FileInfo(zip).Length,ZipName=name,Sha256=new string('0',64)};
 Reject<InvalidDataException>(()=>LarpVersions.Fetch(rel,zip+".bad",CancellationToken.None,n=>{}));
 rel.Sha256=Updater.Sha256Of(zip);
 LarpVersions.Fetch(rel,zip+".good",CancellationToken.None,n=>{});
 LarpVersions.Extract(zip+".good",zip+".extracted",CancellationToken.None);
 Check(File.ReadAllText(Path.Combine(zip+".extracted","homestead.dll"))=="RC17","zip");
 string bad=Path.Combine(Game.LauncherDir,"bad.zip");
 using(var a=System.IO.Compression.ZipFile.Open(bad,System.IO.Compression.ZipArchiveMode.Create)){a.CreateEntry("../escaped.txt");}
 Reject<InvalidDataException>(()=>LarpVersions.Extract(bad,zip+".out",CancellationToken.None));
 Console.WriteLine("OK local ZIP SHA-256 bad / good + traversal");
 string kdata=Path.Combine(x,"kdata"),kasi=Path.Combine(x,"Kerosene.asi");
 Put(kasi,"updated");Put(Path.Combine(kdata,@"images\a.png"),"new image");
 typeof(Kerosene).GetMethod("Place",BindingFlags.NonPublic|BindingFlags.Static).Invoke(null,new object[]{kasi,kdata,Game.ModsDir,"v0.13.0"});
 Check(File.ReadAllText(P(@"plugins\Kerosene.asi.off"))=="updated"&&!File.Exists(P(@"plugins\Kerosene.asi")),"off update");
 Kerosene.Rollback(Game.ModsDir,false);
 Check(File.ReadAllText(P(@"plugins\Kerosene.asi.off"))=="asi"&&File.ReadAllText(P(@"plugins\Kerosene\images\a.png"))=="image","rollback");
 ViceX.Sync(s);
 string menu=Path.Combine(Game.LauncherDir,"menu");
 Put(Path.Combine(menu,"ViceHook.dll"),"new hook");Put(Path.Combine(menu,@"plugins\Kerosene.asi"),"new asi");
 Put(Path.Combine(menu,"homestead.dll"),"unwanted");Put(Path.Combine(menu,@"Homestead\pets"),"unwanted");
 typeof(MenuUpdate).GetMethod("Place",BindingFlags.NonPublic|BindingFlags.Static).Invoke(null,new object[]{menu,Game.LarpDir});
 Check(File.ReadAllText(P("ViceHook.dll.off"))=="new hook"&&File.ReadAllText(P(@"plugins\Kerosene.asi.off"))=="new asi"&&File.ReadAllText(P(@"Homestead\pets"))=="cat"&&!File.Exists(P("homestead.dll")),"menu");
 Console.WriteLine("OK disabled Kerosene install / rollback / images / menu update");
 using(var locked=File.Open(Path.Combine(s.DataDir,@"title\saves\story"),FileMode.Open,FileAccess.ReadWrite,FileShare.None)){
 Reject<IOException>(()=>Homestead.Place(s,Game.LarpDir,1,x,"RC18",CancellationToken.None));}
 Check(Homestead.Tag(Game.ModsDir)=="RC17","backup failed");
 Reject<IOException>(()=>Homestead.Place(s,Game.LarpDir,2,x,"RC18",CancellationToken.None));
 Reject<IOException>(()=>Homestead.Place(s,LarpVersions.Bundled,1,x,"RC18",CancellationToken.None));
 Reject<InvalidDataException>(()=>Homestead.Install(s,Game.LarpDir,1,new Release{Tag="RC16",ZipName=name,ZipUrl="https://example.invalid/"+name},CancellationToken.None,n=>{}));
 Console.WriteLine("OK locked save / stale profile / wrong engine");
 string backup=Path.Combine(Game.LarpDir,".pasttelito-mods-backup");
 Put(Path.Combine(backup,"only"),"safe");
 Reject<IOException>(()=>MenuUpdate.Recover(Game.LarpDir));
 Reject<IOException>(()=>Homestead.Place(s,Game.LarpDir,1,x,"RC18",CancellationToken.None));
 Check(File.ReadAllText(Path.Combine(backup,"only"))=="safe" && File.Exists(P("homestead.dll.off")),"1 ambiguous");
 Directory.Move(backup,backup+".saved");
 string pending=Path.Combine(Game.LarpDir,".pasttelito-pending-123");
 Put(Path.Combine(pending,"only"),"safe"); Reject<IOException>(()=>ViceX.Sync(s));Directory.Move(pending,pending.Replace("pending","history"));
 Console.WriteLine("OK 1 ambiguous backup and pending journal");
 string item=P(@"Homestead\assets\item.png");
 Reject<IOException>(()=>ChangeSet.Run(Game.LarpDir,c=>{
    c.Put(Path.Combine(x,"homestead.dll"),item,ModFiles.Hash(item));
    Put(P("other-player"),"changed");
    throw new IOException();
 }));
 Check(File.ReadAllText(item)=="new" && File.ReadAllText(P("other-player"))=="changed","2 concurrent");
 using(File.Open(P(ModFiles.Asi+".off"),FileMode.Open,FileAccess.Read,FileShare.Read)){
 Put(Path.Combine(menu,"ViceHook.dll"),"again");
 Put(Path.Combine(menu,ModFiles.Asi),"again asi");
 Reject<TargetInvocationException>(()=>typeof(MenuUpdate).GetMethod("Place",BindingFlags.NonPublic|BindingFlags.Static).Invoke(null,new object[]{menu,Game.LarpDir}));
 Check(File.ReadAllText(P("ViceHook.dll.off"))=="new hook","2 menu rollback");}
 Console.WriteLine("OK 2 independent edits and rollback");
 string race=Path.Combine(Game.LauncherDir,"race"),live=Path.Combine(race,@"mods\file");
 Put(live,"original");
 Reject<IOException>(()=>ChangeSet.Run(race,c=>{
   c.Put(Path.Combine(x,"homestead.dll"),live,ModFiles.Hash(live));
   Put(live,"player edit");
   throw new IOException();
 }));
 Check(File.ReadAllText(live)=="player edit" && Directory.GetFiles(race,"*",SearchOption.AllDirectories).Any(f=>File.ReadAllText(f)=="original"),"1/2 rollback collision");
 Reject<IOException>(()=>MenuUpdate.Recover(race));
 Console.WriteLine("OK 1-2 failed rollback preserves both versions and blocks retry");
 string manifest=P(ModFiles.Menu),hookHash=P("vicehook.sha256");
 File.Move(manifest,manifest+".saved");File.Move(hookHash,hookHash+".saved");
 Check(ViceX.OwnHook(Game.ModsDir),"3 legacy stamp fallback");
 File.Move(manifest+".saved",manifest);File.Move(hookHash+".saved",hookHash);
 s.ModMenu=true;s.HomesteadOn=true;s.Set("ViceX","1");ViceX.Sync(s);
 foreach(string key in new[]{"vicex.dll",ModFiles.Asi,"homestead.dll","ViceHook.dll"}){
 string path=P(key),old=File.ReadAllText(path);Put(path,"foreign");
 if(key=="homestead.dll")Reject<IOException>(()=>ViceX.Sync(s));else ViceX.Sync(s);
 if(key=="homestead.dll")Reject<IOException>(()=>Homestead.Place(s,Game.LarpDir,1,x,"RC18",CancellationToken.None));
 Check(File.ReadAllText(path)=="foreign","4/5 "+key);Put(path,old);}
 Console.WriteLine("OK 3-5 unverified hook and foreign binaries");
 string settings=P(@"vicex\settings.ini");
 Put(settings+".new","other");ViceX.SetIndex(Game.ModsDir,"menu.pad_open",2);
 Check(File.ReadAllText(settings+".new")=="other","settings temp");
 Put(settings,"manual");ViceX.SetIndex(Game.ModsDir,"menu.pad_open",1);
 Check(File.ReadAllText(settings).StartsWith("manual")&&ViceX.GetIndex(Game.ModsDir,"menu.pad_open",0,3)==1,"editable settings");
 string manual=P(Homestead.Manifest);
 File.Move(manual,manual+".away");
 Reject<IOException>(()=>Homestead.Place(s,Game.LarpDir,1,x,"RC18",CancellationToken.None));
 Check(File.ReadAllText(P("homestead.dll"))=="RC17","5 no manifest");
 File.Move(manual+".away",manual);
 s.ModMenu=false;s.HomesteadOn=false;s.Set("ViceX","0");
 using(File.Open(P("homestead.dll"),FileMode.Open,FileAccess.Read,FileShare.Read))
 Reject<IOException>(()=>ViceX.Sync(s));
 Reject<IOException>(()=>ViceX.Sync(s,()=>{throw new IOException();}));
 foreach(string key in new[]{"vicex.dll",ModFiles.Asi,"homestead.dll","ViceHook.dll"})Check(File.Exists(P(key))&&!File.Exists(P(key+".off")),"7 "+key);
 Console.WriteLine("OK 7 locked last rename and failed preference save");
 string bundledMods=Path.Combine(LarpVersions.Bundled,"mods");
 using(File.Open(Path.Combine(bundledMods,"homestead.dll"),FileMode.Open,FileAccess.Read,FileShare.Read))
 Check(LarpVersions.Use(s,"bundled")!=null && LarpVersions.Active==id,"7 version failure");
 foreach(string key in new[]{"vicex.dll",ModFiles.Asi,"homestead.dll","ViceHook.dll"})
 Check(File.Exists(Path.Combine(bundledMods,key)),"7 target restored "+key);
 Put(P("homestead.dll.off"),"other");
 var caps=new LarpOptions.Caps{Known=true};Check(!Game.SkipModSync(s,caps),"8 unsupported");
 caps.Env.Add("LARP_NO_MODS");Check(Game.SkipModSync(s,caps)&&Game.ChildEnvironment(s,false)["LARP_NO_MODS"]=="1","8 supported");
 Check(File.ReadAllText(P("homestead.dll.off"))=="other"&&File.Exists(P("homestead.dll")),"8 copies");
 File.Move(P("homestead.dll.off"),P("other-copy"));
 string custom=Path.Combine(Game.LauncherDir,"custom");
 Put(Path.Combine(custom,@"bin\larp.exe"),"exe");s.Set("LarpCustom.1",custom);
 Check(LarpVersions.Use(s,"custom:1")==null&&!ViceX.Writable,"9 custom");
 Put(P("ViceHook.dll"),"a");Put(P(ModFiles.Asi+".off"),"a");Check(!Game.HasModMenu,"9 off");
 File.Move(P(ModFiles.Asi+".off"),P(ModFiles.Asi));Check(Game.HasModMenu,"9 on");
 Check(LarpVersions.Use(s,id)==null,"return");
 Console.WriteLine("OK 8-9 no mods and custom active names");
 File.Move(item,item+".saved");Check(!Homestead.Installed(Game.ModsDir),"10 missing");
 Homestead.Place(s,Game.LarpDir,1,x,"RC17",CancellationToken.None);
 Check(Homestead.Installed(Game.ModsDir),"10 repair");
 Put(P("homestead.dll.off"),"");Check(!Homestead.Installed(Game.ModsDir),"10 empty");
 Put(item,"corrupt");
 string required=Path.Combine(x,@"Homestead\assets\item.png");
 File.Move(required,required+".saved");
 Put(Path.Combine(x,@"Homestead\assets\other.png"),"other");
 Reject<InvalidDataException>(()=>Homestead.Place(s,Game.LarpDir,1,x,"RC17",CancellationToken.None,true));
 File.Move(required+".saved",required);
 Homestead.Place(s,Game.LarpDir,1,x,"RC17",CancellationToken.None,true);
 Check(Homestead.Installed(Game.ModsDir)&&File.ReadAllText(item)=="new"&&HistoryContains("corrupt"),"86 repair with backup");
 string external=Path.Combine(Game.LarpDir,@"bin\mods\homestead.dll");Put(external,"external");
 File.Move(P("homestead.dll.off"),P("homestead.saved"));s.ModMenu=true;s.HomesteadOn=true;ViceX.Sync(s);
 Check(Game.OtherMods().Contains(external),"11 warning");File.Move(P("homestead.saved"),P("homestead.dll.off"));
 Reject<IOException>(()=>ViceX.Sync(s));s.HomesteadOn=false;ViceX.Sync(s);
 Check(File.ReadAllText(external)=="external","11 preserved");
 Console.WriteLine("OK 10-11 incomplete, repair, external only and duplicate");
 Check(Game.ModsDir==Path.Combine(vodka,"mods")&&ViceX.Folder(Game.ModsDir)==Path.Combine(vodka,@"mods\vicex"),"13 paths");
 new Ui().TestCards(s);
 TestUserMods(s);
 Check(LarpVersions.Use(s,"bundled")==null,"return bundled");
 Put(Path.Combine(vodka,@".pasttelito-mods-backup\only"),"safe");
 Check(LarpVersions.Remove(s,id)==null&&!Directory.Exists(vodka),"6 remove engine");
 string dl="dl:v1.2.3-amd";Put(Path.Combine(LarpVersions.PathFor(dl),@"mods\custom"),"safe");
 Check(LarpVersions.Remove(s,dl)==null,"6 remove larp");
 string lockedId="dl:v2.3.4-amd",lockedPath=Path.Combine(LarpVersions.PathFor(lockedId),@"mods\only");
 Put(lockedPath,"safe");
 Put(Path.Combine(Engines.Root,@"custom84\version\mods\foreign"),"custom engine");
 Check(Engines.Forget(s,new Engine{Custom=true,Key="custom84"})==null && Directory.GetFiles(LarpVersions.ArchiveRoot,"foreign",SearchOption.AllDirectories).Length==1,"6 forget");
 string retired=LarpVersions.ArchiveRoot;
 Directory.Move(retired,retired+".saved");Put(retired,"busy");
 Check(LarpVersions.Remove(s,lockedId)!=null && File.ReadAllText(lockedPath)=="safe","6 cannot archive");
 File.Move(retired,retired+".busy");Directory.Move(retired+".saved",retired);
 foreach(string file in new[]{"only","custom","pets","settings.ini","other-player"})
 Check(Directory.GetFiles(LarpVersions.ArchiveRoot,file,SearchOption.AllDirectories).Length>0,"6 "+file);
 Console.WriteLine("OK 6 and 13 archived engine, larp, pending backups and paths");
 Func<int,Hardware> rtx=n=>new Hardware{GpuName="GeForce RTX",IsNvidia=true,RtxSeries=n};
 string f10=P("f10.ini");
 Func<string,Dictionary<string,string>> f10Of=t=>{Put(f10,t);return Components.Read(f10);};
 string x4="frame_generation = 2x\r\n; frame_generation = off\r\nframe_generation = 4x ; now\r\nframe_generator = dlss\r\n";
 Func<string,int,string,string> needs=(t,n,int8)=>string.Join(",",Components.Missing(f10Of(t),rtx(n),int8,P("bin-none")).Select(c=>c.Id));
 Check(needs(x4,40,"off")=="streamline,mfg"&&needs(x4,30,"off")=="streamline,mfg"&&needs(x4,50,"off")=="streamline","17 x4 by card");
 Check(needs("frame_generation = 2x",40,"off")=="streamline"&&needs("frame_generation = 2x",20,"off")=="streamline,mfg","17 x2 by card");
 Check(needs("frame_generation = 4x\nframe_generator = fsr",40,"off")==""&&needs("frame_generation = off",30,"off")=="","17 not DLSS");
 Check(needs(x4,30,"auto-precision")=="streamline,int8"&&needs("ray_reconstruction = on\nframe_warp = on\nupscaler = xess",40,"off")=="warp,xess","17 others");
 Check(Components.Missing(f10Of(x4+"ray_reconstruction = on\nframe_warp = on"),new Hardware{IsAmd=true},"off",P("bin-none")).Count==0,"17 AMD");
 Check(Components.FrameGen(f10Of("neural_rendering = on"),rtx(30),"off")==""&&Components.FrameGen(f10Of(x4+"neural_rendering = on"),rtx(30),"off")=="mfg"&&Components.FrameGen(f10Of(""),rtx(30),"off")=="mfg","17 with openNR");
 Check(Components.Seen("")=="[Overlay]\r\nFirstLaunchMenuShown=1\r\n"&&Components.Seen("[A]\nx=1\n[Overlay]\nFirstLaunchMenuShown=0\nk=2")=="[A]\r\nx=1\r\n[Overlay]\r\nFirstLaunchMenuShown=1\r\nk=2"
  &&Components.Seen("[overlay]\nFirstLaunchMenuShown = 1")=="[overlay]\nFirstLaunchMenuShown = 1","17 menu seen");
 string own17=P("bin-env"),sl=Path.Combine(own17,@"bin\streamline");Directory.CreateDirectory(sl);Check(!Streamline.In(Path.Combine(own17,"bin")),"17 streamline folder alone");Put(Path.Combine(sl,"sl.interposer.dll"),"x");
 foreach(string c in new[]{"mfg","warp","xess"})foreach(var f in Components.Get(c).Files)Put(Path.Combine(Components.Get(c).Dir,f[0]),c);
 Put(Path.Combine(own17,@"bin\dlss\nvngx_dlss.dll"),"own");
 var told=new SortedDictionary<string,string>();f10Of(x4);Components.Vars(told,own17,s,rtx(40),f10,false);
 string rr17=Path.Combine(own17,@"bin\dlss\nvngx_latewarp.dll");
 Check(!File.Exists(rr17)&&!File.Exists(Path.Combine(own17,"RTX40MFG-UI.ini")),"17 asking writes nothing");
 Put(rr17,"theirs");Components.Vars(told,own17,s,rtx(40),f10,false,true);Check(File.ReadAllText(rr17)=="theirs","17 the version's own file");
 File.Delete(rr17);told.Clear();Components.Vars(told,own17,s,rtx(40),f10,false,true);
 Check(File.ReadAllText(rr17)=="warp"&&File.Exists(rr17+".pasttelito"),"17 ours marked");
 Put(rr17,"changed");Components.Vars(told,own17,s,rtx(40),f10,false,true);Check(File.ReadAllText(rr17)=="changed","17 changed by the player");
 Check(told["LARP_MFG_UNLOCKER"]==Path.Combine(Components.Get("mfg").Dir,"MFGUnlocker.dll")&&told.ContainsKey("LARP_XESS_PATH")&&!told.ContainsKey("LARP_XESS_FG")
  &&File.Exists(rr17)&&File.Exists(Path.Combine(own17,"RTX40MFG-UI.ini")),"17 variables");
 told.Clear();Components.Vars(told,own17,s,rtx(50),f10,false);Check(!told.ContainsKey("LARP_MFG_UNLOCKER"),"17 not on RTX 50");
 told.Clear();f10Of("frame_generation = 3x\nframe_generator = xess");Components.Vars(told,own17,s,rtx(30),f10,false);
 Check(told["LARP_XESS_FG"]=="3"&&!told.ContainsKey("LARP_MFG_UNLOCKER"),"17 XeSS frame generation");
 Console.WriteLine("OK 17 optional components: what each card needs, 4x, and what the game is told");
 // What Vodka's own launcher gives its engine (launcher/src-tauri/src/process/environment.rs, v0.8.1), option by option.
 foreach(string c in "3840,2400,1920x1200,3840x2400;3840,2160,2560x1440,3840x2160;3440,1440,2560x1440,3440x1440;2880,1800,1920x1200,2560x1600;1366,768,1280x720,1280x720;1024,600,1280x720,1280x720;1920,1080,1920x1080,1920x1080;2560,1440,2560x1440,2560x1440".Split(';'))
 {string[] d=c.Split(',');int w=int.Parse(d[0]),h=int.Parse(d[1]);Check(VodkaSettings.AutoSize("series-s",w,h)==d[2]&&VodkaSettings.AutoSize("series-x",w,h)==d[3],"128 auto size "+c);}
 var v128=new SortedDictionary<string,string>{{"LARP_PROMPTS","auto"},{"LARP_DS_TRIGGERS","1"}};bool full128=s.Fullscreen;s.Fullscreen=true;
 VodkaSettings.Environment(s,v128,false);Check(!v128.ContainsKey("LARP_PROMPTS")&&!v128.ContainsKey("LARP_DS_TRIGGERS"),"128 nothing forced on Auto");
 foreach(string c in ("resolution=2560x1440:RESOLUTION=2560x1440;ultrawide=true:ULTRAWIDE=1;mipBias=-0.5:MIP_BIAS=-0.5;gpuCrashDiagnostics=true:D3D12_DRED=1;dlssPreset=M:DLSS_PRESET=M;subrenderWorkers=6:SUBRENDER_WORKERS=6;"
  +"lazyPipelines=true:LAZY_PIPELINES=1;perfOverlay=true:PERF_OVERLAY=1;hidePipelineBanner=true:HIDE_PIPELINE_BANNER=1;gameLanguage=es-MX:GAME_LANGUAGE=es-MX;allowTearing=false:NO_TEARING=1;vsync=true:VSYNC=1;"
  +"asyncCompute=false:ASYNC_COMPUTE=0;weatherFix=true:WEATHER_FIX=1;rainFix=true:RAIN_FIX=1;dsTriggers=false:DS_TRIGGERS=0;dsHaptics=false:DS_HAPTICS=0;dsTriggerStrength=weak:DS_TRIGGER_STRENGTH=weak;"
  +"dsLightbar=blue:DS_LIGHTBAR=blue;keptMipsMb=512:KEPT_MIPS_MB=512;dstorageCacheGb=20:DSTORAGE_CACHE_GB=20;prompts=xbox:PROMPTS=xbox;dsInput=native:DS_SDL=0;dsInput=sdl:DS_SDL=1").Split(';'))
 {
  string[] side=c.Split(':'),o=side[0].Split('='),e=side[1].Split('=');s.Set("Vk."+o[0],o[1]);v128.Clear();VodkaSettings.Environment(s,v128,false);
  Check(v128.ContainsKey("LARP_"+e[0])&&v128["LARP_"+e[0]]==e[1],"128 on "+c);
  s.Set("Vk."+o[0],VodkaSettings.Options[o[0]].Default);v128.Clear();VodkaSettings.Environment(s,v128,false);Check(!v128.ContainsKey("LARP_"+e[0])||e[0]=="RESOLUTION","128 back "+c);
 }
 s.Fullscreen=full128;
 Console.WriteLine("OK 128 every start option of Vodka reaches the engine as with its own launcher, and goes back");
 System.Text.RegularExpressions.Match scan=Ui.ReScan.Match("containers   scanning for shaders (files scanned: 80, unique shaders: 12053, processed: 830)");
 Check(scan.Success&&scan.Groups[3].Value=="830"&&!Ui.ReScan.IsMatch("containers   scanning for shaders"),"17 scan");
 Check(Ui.RePrepared.Match("prepared     25900/25985 shaders (1 cached, 2 newly translated, 3 pipelines, 85 skipped)").Groups[1].Value=="25900"
  &&Ui.RePrepared.Match("prepared     0/0 shaders (no shader containers found)").Groups[1].Value=="0","17 prepared");
 Console.WriteLine("OK 17 making shaders with Vodka: progress while it reads the game, and its result");
 string larp117=s.CacheDir,folder117=Path.Combine(Game.LauncherDir,"custom117"),disk117=Game.LauncherDir+"-disk";
 Check(LarpVersions.Use(s,"custom:1")==null&&s.CacheDir==larp117,"117 old custom shares larp");
 Put(Path.Combine(custom,"BUILD.txt"),"cache_dir=cache-old");larp117=s.CacheDir;
 Put(Path.Combine(folder117,@"bin\larp.exe"),"exe");Put(Path.Combine(folder117,"BUILD.txt"),"cache_dir=cache-test");
 Check(LarpVersions.AddCustom(s,folder117)==null&&LarpVersions.Use(s,"custom:2")==null,"117 new custom");
 string own117=s.CacheDir,key117=ShaderFolder.ActiveKey;
 Check(key117=="custom-2"&&Path.GetFileName(own117)=="cache-test"&&Game.IsInside(own117,Settings.Home)&&own117!=larp117,"117 own cache");
 Check(Game.ChildEnvironment(s,false)["LARP_CACHE_DIR"]==own117&&Game.IsInside(Game.PreloadList(s),own117),"117 launch paths");
 Put(Path.Combine(own117,@"shaders\mine"),"mine");
 Action<string> move117=p=>Check(ShaderFolder.Move(key117,p,false,CancellationToken.None,null,null)=="","117 move");
 move117(disk117);string moved117=s.CacheDir;
 Check(Game.IsInside(moved117,disk117)&&File.Exists(Path.Combine(moved117,@"shaders\mine"))&&Engines.CacheDir("larp")==larp117,"117 moved");
 move117(null);Check(s.CacheDir==own117&&File.Exists(Path.Combine(own117,@"shaders\mine")),"117 back");
 move117(disk117);Put(Path.Combine(own117,@"shaders\left"),"archive");
 Check(LarpVersions.Use(s,"bundled")==null&&LarpVersions.Remove(s,"custom:2")==null&&!Directory.Exists(own117)&&!s.Has("LarpCustomShaders.2")&&!ShaderFolder.Changed(key117),"117 remove");
 Check(LarpVersions.AddCustom(s,folder117)==null&&LarpVersions.Use(s,"custom:2")==null&&s.CacheDir==own117&&!File.Exists(Path.Combine(own117,@"shaders\mine"))&&File.Exists(Path.Combine(moved117,@"shaders\mine")),"117 no inheritance");
 var names117=Ui.CustomShaderNames();
 Check(names117["custom:1"].EndsWith("(custom)")&&names117["custom:2"].EndsWith("(custom117)"),"117 duplicate version names");
 Check(LarpVersions.Use(s,"bundled")==null,"117 switch before failed save");
 Put(Path.Combine(own117,@"shaders\rollback"),"keep");
 s.Set(ShaderFolder.MadeKey(key117),"yes");s.Set("LarpPrevious","custom:2");s.Save();
 using(var locked117=File.Open(Settings.FilePath,FileMode.Open,FileAccess.Read,FileShare.Read))
     Check(LarpVersions.Remove(s,"custom:2")!=null,"117 save blocked");
 Check(File.Exists(Path.Combine(own117,@"shaders\rollback"))&&LarpVersions.PathFor("custom:2")==folder117&&ShaderFolder.KeyOf("custom:2")==key117&&s.Get(ShaderFolder.MadeKey(key117),"")=="yes"&&s.Get("LarpPrevious","")=="custom:2","117 rollback");
 Check(LarpVersions.Use(s,"custom:2")==null,"117 restored custom");
 Console.WriteLine("OK 117 separate, shared, moved and removed shader caches");
 string vodka118=Path.Combine(Settings.Home,@"engines\vodka\versions\v0.8.1");Put(Path.Combine(vodka118,@"bin\vodka.exe"),"exe");
 Put(Path.Combine(vodka118,Engines.Receipt),"eng:vodka:v0.8.1\nvodka.exe\nskuza-oss/vodka\nflat");
 Check(LarpVersions.Use(s,"eng:vodka:v0.8.1")==null&&ProConsole.Offered&&!ProConsole.On(s),"118 offered");
 string f118=NeuralRendering.F10()??Engines.F10In(Path.GetDirectoryName(SharedSettings.F10File));Put(f118,"[picture]\r\nreflex = off ; mine\r\n[untested]\r\nwater_quality = low\r\nmap_msaa = on\r\n");
 var rtx118=new Hardware{GpuName="NVIDIA GeForce RTX 4080",VramGb=16,IsNvidia=true,RtxSeries=40};s.Console="series-s";
 ProConsole.Pick(s,"ps5-pro",rtx118);var r118=Components.Read(NeuralRendering.F10());
 Check(s.Console=="series-x"&&ProConsole.Name(s)=="PS5 Pro"&&r118["reflex"]=="boost"&&r118["water_quality"]=="high"&&r118["bvh_quality"]=="ultra","118 pro");
 ProConsole.Pick(s,"series-s",rtx118);r118=Components.Read(NeuralRendering.F10());
 Check(s.Console=="series-s"&&ProConsole.Name(s)=="Series S"&&r118["reflex"]=="off"&&r118["water_quality"]=="low"&&r118["map_msaa"]=="on"&&!r118.ContainsKey("bvh_quality"),"118 back");
 ProConsole.Pick(s,"ps5-pro",rtx118);Check(LarpVersions.Use(s,"bundled")==null,"118 to larp");ProConsole.Pick(s,"series-s",rtx118);
 Check(!ProConsole.On(s)&&LarpVersions.Use(s,"eng:vodka:v0.8.1")==null,"118 back to Vodka");ProConsole.Settle(s);r118=Components.Read(NeuralRendering.F10());
 Check(r118["reflex"]=="off"&&r118["water_quality"]=="low"&&!s.Has("ProBefore."+Profiles.Active),"118 settled");
 s.Console="series-x";foreach(string k118 in new[]{"one","two"}){ProConsole.Pick(s,"ps5-pro",rtx118);Check(ProConsole.On(s),"118 again "+k118);ProConsole.Pick(s,"series-x",rtx118);
  r118=Components.Read(NeuralRendering.F10());Check(ProConsole.Name(s)=="Series X"&&r118["water_quality"]=="low","118 to X "+k118);}
 s.Console="series-s";s.FrameRate=120;Check(s.FrameRateNow==120&&Game.ChildEnvironment(s,false)["LARP_FRAME_RATE"]=="120","118 120 FPS");
 var mod118=new CatalogMod{Id="t118",Name="T",Repo="a/b",Main="T118.asi",Asset=@"^T-v[\d.]+\.zip$"};
 Func<string,string,bool,string,object> rel118=(tg8,day8,pre8,nm8)=>new Dictionary<string,object>{{"tag_name",tg8},{"published_at",day8},{"draft",false},{"prerelease",pre8},{"assets",new object[]{new Dictionary<string,object>{{"name",nm8},{"size",5},{"digest","sha256:"+new string('a',64)},{"browser_download_url","https://github.com/a/b/releases/download/"+tg8+"/"+nm8}}}}};
 var o118=mod118.Select(new[]{rel118("v1","2026-01-01",false,"T-v1.0.zip"),rel118("v3","2026-03-01",true,"T-v3.0.zip"),rel118("x","2026-02-01",false,"T-v2.0.zip"),rel118("y","2026-02-02",false,"Other.zip")});
 Check(o118.Version=="2.0"&&o118.Package.Tag==""&&ModCatalog.All.Select(m=>m.Id).Distinct().Count()==ModCatalog.All.Length,"118 newest stable");
 Check(LarpVersions.Use(s,"bundled")==null&&!ProConsole.Offered&&s.FrameRateNow==60,"118 only Vodka 0.8");s.FrameRate=60;
 var rec118=mod118.Select(new[]{rel118("x","2026-02-01",false,"T-v2.0.zip")});string md118=Game.ModsDir;
 Check(!mod118.Newer(rec118,md118,null)&&!mod118.Newer(rec118,md118,new UserMods.Item{Key="T118.asi",Files=new[]{"T118.asi"}}),"118 by hand is never updated");
 Console.WriteLine("OK 118 PS5 Pro, 120 FPS and the mod list");
 // Vodka 0.8.1 bindings.rs::format_ini(Bindings::default()), excluding the comment header.
 string stockKeys=@"Enabled = 1
Sensitivity = 0.135
NativeAim = 1
AimSensitivity = 0.0015
InvertY = 0
MenuMouse = 1
Prompts = auto
KeyboardDriving = 1
VehicleAutoCenter = auto
NativeActions = 1
AutoPadLayout = 1
WheelWeaponSwitch = 1
Headlights = H
QuickThrow = G
SwitchShoulder = X
Dive = Ctrl
VehicleAim = Mouse2
Horn = N
Handbrake = Space
AircraftYawLeft = Q
AircraftYawRight = E
AircraftPitchForward = Shift
AircraftPitchBack = Ctrl
AircraftGear = G
Focus = CapsLock, Mouse4
RightStickMouse = Alt
MoveUp = W
MoveDown = S
MoveLeft = A
MoveRight = D
Sprint = none
SprintMode = tap
RT = Mouse1
LT = Mouse2
A = Shift, Enter
B = R, Backspace
X = Space, X
Y = F
LB = Tab
RB = Q, Mouse5
LS = Ctrl
RS = C, Mouse3
Menu = Esc
View = V
DpadUp = Up
DpadDown = Down
DpadLeft = Left
DpadRight = E, Right
LookUp = I
LookDown = K
LookLeft = J
LookRight = L
".Replace("\r","");
 Check(LarpVersions.Use(s,"eng:vodka:v0.8.1")==null,"keys select Vodka");
 const string envKeys="LARP_MNK_BINDINGS";
 string sharedKeys=Path.Combine(Settings.Home,@"engines\vodka\bindings.ini");
 var keyFile=VodkaKeys.Load(s);
 Check(!File.Exists(sharedKeys)&&!Game.ChildEnvironment(s,false).ContainsKey(envKeys),"keys untouched");
 Check(keyFile.Format().Substring(keyFile.Format().IndexOf("\nEnabled = ")+1)==stockKeys,"bindings.rs default format");
 Check(VodkaKeys.Groups().Count()==39&&VodkaKeys.Groups().Select(a=>a.Id).OrderBy(keyId=>keyId).SequenceEqual(VodkaKeys.Actions.OrderBy(keyId=>keyId)),"39 actions");
 Check(VodkaKeys.Overlap("Ctrl","0xA3")&&!VodkaKeys.Overlap("LCtrl","RCtrl")&&VodkaKeys.Overlap("W","0x57"),"key overlap");
 Check(VodkaKeys.Capture(System.Windows.Input.Key.RightShift)=="Shift"&&VodkaKeys.Capture(System.Windows.Input.Key.NumPad4)=="Num4"&&VodkaKeys.Capture(System.Windows.Input.Key.OemComma)=="0xBC","key capture");
 var legacyKeys=new VodkaKeys("A = N, mb4\nA = none\nA = return\nYawLeft = J\nAircraftYawLeft = K\nAircraftPitchBack = F2\n");
 Check(legacyKeys.Values["A"]=="N, Mouse4, Enter"&&legacyKeys.Values["AircraftYawLeft"]=="K"&&legacyKeys.Values["AircraftPitchForward"]==""&&legacyKeys.Values["Focus"]=="CapsLock"&&legacyKeys.Values["Horn"]==""&&legacyKeys.Values["AutoPadLayout"]=="0"&&legacyKeys.Values["Sensitivity"]=="0.045","keys legacy migration");
 Check(legacyKeys.Format().Contains("Horn = none\n")&&!legacyKeys.Format().Contains("\nMoveUp ="),"none vs omitted");
 foreach(string singleKey in VodkaKeys.Single){
  legacyKeys.Values[singleKey]="A, B";Reject<InvalidDataException>(()=>legacyKeys.Format());legacyKeys.Values[singleKey]="A";
 }
 string rootKeys=Path.Combine(Game.LarpDir,"bindings.ini"),binKeys=Path.Combine(Game.LarpDir,@"bin\bindings.ini"),dataKeys=Path.Combine(s.DataDir,@"larp\bindings.ini");
 Put(dataKeys,"MoveUp = F1\n");Check(VodkaKeys.Load(s).Values["MoveUp"]=="F1","keys data fallback");
 Put(binKeys,"MoveUp = F2\n");Check(VodkaKeys.Load(s).Values["MoveUp"]=="F2","keys bin fallback");
 string importedKeys="# mine\n[future]\nExtra = ABC # leave\nEnabled = no\nPrompts = ps\nMoveUp = F3 # forward\n";
 Put(rootKeys,importedKeys);keyFile=VodkaKeys.Load(s);
 Check(keyFile.Values["MoveUp"]=="F3"&&!File.Exists(sharedKeys),"keys root first and lazy");
 new Ui().TestVodkaKeys(s);
 Check(!File.Exists(sharedKeys),"opening editor does not write");
 var staleKeys=VodkaKeys.Load(s);
 keyFile.Values["MoveUp"]="F4";keyFile.Save(s);
 Reject<IOException>(()=>staleKeys.Save(s));
 Check(File.ReadAllText(rootKeys)==importedKeys&&Game.ChildEnvironment(s,false)[envKeys]==sharedKeys,"keys shared path");
 var editsKeys=new Dictionary<string,string>{{"Sensitivity","5"},{"AimSensitivity","0.00005"},{"NativeAim","0"},{"MenuMouse","0"},{"InvertY","1"},{"KeyboardDriving","0"},{"NativeActions","0"},{"AutoPadLayout","0"},{"WheelWeaponSwitch","0"},{"SprintMode","holda"},{"VehicleAutoCenter","off"}};
 foreach(string actionKey in VodkaKeys.Actions)editsKeys[actionKey]=VodkaKeys.Single.Contains(actionKey)?"Mouse5":"WheelDown, F12, Num0, 0xBC";
 foreach(var editKey in editsKeys)keyFile.Values[editKey.Key]=editKey.Value;
 keyFile.Save(s);keyFile=VodkaKeys.Load(s);
 foreach(var editKey in editsKeys){
  Check(keyFile.Values[editKey.Key]==editKey.Value&&File.ReadAllText(sharedKeys).Contains("\n"+editKey.Key+" = "+editKey.Value),"keys edit "+editKey.Key);
  keyFile.Values[editKey.Key]=VodkaKeys.Defaults[editKey.Key];
 }
 keyFile.Save(s);keyFile=VodkaKeys.Load(s);
 foreach(var editKey in editsKeys)Check(keyFile.Values[editKey.Key]==VodkaKeys.Defaults[editKey.Key],"keys reset "+editKey.Key);
 string finalKeys=File.ReadAllText(sharedKeys);
 Check(finalKeys.Contains("# mine\n[future]\nExtra = ABC # leave\n")&&finalKeys.Contains("MoveUp = W # forward\n")&&finalKeys.Contains("Enabled = 0\n")&&finalKeys.Contains("Prompts = playstation\n")&&finalKeys==keyFile.Format(),"keys comments and unrelated fields");
 foreach(string badKey in new[]{"Sensitivity = 5.01","AimSensitivity = 0.00001","AimSensitivity = 0.051","SprintMode = invalid","MoveUp = F13"})Reject<InvalidDataException>(()=>new VodkaKeys(badKey).Format());
 string gameBeforeKeys=s.GameDir;s.GameDir=Path.GetDirectoryName(sharedKeys);
 Reject<IOException>(()=>keyFile.Save(s));Check(!Game.ChildEnvironment(s,false).ContainsKey(envKeys),"keys game protected");s.GameDir=gameBeforeKeys;
 string homeKeys=Settings.Home,linkedKeys=Path.Combine(Game.LauncherDir,"key-link"),outsideKeys=Path.Combine(Game.LauncherDir,"key-destination");
 Directory.CreateDirectory(outsideKeys);
 using(var junctionKeys=System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("cmd.exe","/c mklink /J \""+linkedKeys+"\" \""+outsideKeys+"\""){UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true})){
  junctionKeys.WaitForExit();Check(junctionKeys.ExitCode==0,"keys junction");
 }
 try{
  Environment.SetEnvironmentVariable("PASTTELITO_HOME",linkedKeys);
  Reject<IOException>(()=>VodkaKeys.Load(s));Reject<IOException>(()=>keyFile.Save(s));
  Check(!Directory.GetFileSystemEntries(outsideKeys).Any(),"keys no write through junction");
 }finally{Environment.SetEnvironmentVariable("PASTTELITO_HOME",homeKeys);}
 Check(LarpVersions.Use(s,"bundled")==null&&!Game.ChildEnvironment(s,false).ContainsKey(envKeys),"keys Vodka only");
 Console.WriteLine("OK Vodka 39 actions, 11 settings, bindings.rs, import and reset");
 Check(LarpVersions.Use(s,"eng:vodka:v0.8.1")==null,"121 engine");
 Vodka121(s,rtx118);
 return 0;
 }catch(Exception e){Console.WriteLine(e);return 1;}
 }
 static void Vodka121(Settings s,Hardware hw) {
 var config=new Settings();
 var empty=new Dictionary<string,string>();
 var original=Game.BaseEnvironment(config,false,false);
 // (but for the two its launcher leaves unset, and a size that depends on the screen.)
 Func<IDictionary<string,string>,string> same121=e=>string.Join("\n",e.Where(k=>k.Key!="LARP_PROMPTS"&&k.Key!="LARP_DS_TRIGGERS"&&k.Key!="LARP_RESOLUTION").Select(k=>k.Key+"="+k.Value));
 Check(same121(original)==same121(Game.ChildEnvironment(config,false))&&same121(Game.BaseEnvironment(config,true,false))==same121(Game.ChildEnvironment(config,true)),"121 unchanged default environment");
 original=new SortedDictionary<string,string>(original,original.Comparer);VodkaSettings.Environment(config,original,false);
 const string text="; head\r\n[picture]\r\nunknown = keep ; note\r\n";
 string dll=Path.Combine(Settings.Home,"fixture.dll");Put(dll,"fixture");
 int count=0;
 foreach(var o in VodkaOptions.All.Where(x=>x.Target=="launch"||x.Target=="F10")){
  if(o.Key=="console")continue;
  var values=o.Values.Length>0?o.Values:o.Kind=="integer"?new[]{o.Min,o.Max}:o.Kind=="decimal"?new[]{"-0.75","0","1"}:new[]{o.Kind=="dll"?dll:Settings.Home};
  foreach(string value in values){
   count++;
   Check(o.Valid(value),"121 valid "+o.Key+" "+value);
   if(o.Target=="F10"){
    string changed=ProConsole.Rewrite(text,new Dictionary<string,string>{{o.Key,value}});
    Check((value=="default"||changed.Contains(o.Key+" = "+value+"\r\n"))&&ProConsole.Rewrite(changed,new Dictionary<string,string>{{o.Key,"default"}})==text,"121 F10 "+o.Key+" "+value);
   }else{
    VodkaSettings.Launch(config,o,value);
    Check(VodkaSettings.Read(config,o,empty)==value,"121 read "+o.Key+" "+value);
    if(o.Key=="prepareMode")Check(VodkaSettings.PrepareArgument(config,new LarpOptions.Caps{Balanced=true,PrepareModes=true})==" --prepare-mode "+value,"121 prepare");
    if(o.Key=="cardBudget")Check(VodkaSettings.CardArgument(config)==" --card-budget "+value,"121 card");
    var applied=new SortedDictionary<string,string>(original,original.Comparer);
    VodkaSettings.Environment(config,applied,false);
    if(value!=o.Default&&!new[]{"prepareMode","frame_rate","display_mode","streamBudget","cardBudget","skipIntro","ultimateEdition","viceCityPack","dlssInt8","mfgUnlocker","useMfgUnlocker"}.Contains(o.Key))
     Check(!applied.SequenceEqual(original),"121 applied "+o.Key+" "+value);
    VodkaSettings.Launch(config,o,o.Default);
    var env=new SortedDictionary<string,string>(original,original.Comparer);
    VodkaSettings.Environment(config,env,false);
    Check(!config.Has("Vk."+o.Key)&&env.SequenceEqual(original)&&VodkaSettings.Read(config,o,empty)==o.Default,"121 reset "+o.Key);
   }
  }
 }
 Check(same121(Game.ChildEnvironment(config,false))==same121(original)&&VodkaSettings.CardArgument(config)=="","121 roundtrip");
 var ids=Profiles.All().Select(p=>p.Id).ToArray();
 Check(ids.Length>=2,"121 multiple profiles");
 foreach(int id in ids)Put(ProConsole.FileNow(id),text+"water_quality = "+(id==ids[0]?"low":"medium")+" ; own\r\n");
 Action<string> apply=v=>ProConsole.Apply(s,s.Copy(),null,hw,(id,now)=>new Dictionary<string,string>{{"texture_detail",v}});
 apply("1 level down");
 foreach(int id in ids)Check(Components.Read(ProConsole.FileNow(id))["texture_detail"]=="1 level down","121 shared");
 apply("default");
 var files=ids.Select(ProConsole.FileNow).ToArray();
 var saved=files.Select(File.ReadAllText).ToArray();
 using(var locked=File.Open(files.Last(),FileMode.Open,FileAccess.Read,FileShare.Read))Reject<IOException>(()=>apply("full"));
 Check(files.Select(File.ReadAllText).SequenceEqual(saved),"121 rollback");
 ProConsole.Pick(s,"ps5-pro",hw);
 foreach(int id in ids)Check(s.Has("ProBefore."+id)&&Components.Read(ProConsole.FileNow(id))["water_quality"]=="high","121 pro");
 Profiles.Add(s,"Copy121");
 int added=Profiles.All().Single(p=>!ids.Contains(p.Id)).Id;
 Check(File.ReadAllText(ProConsole.FileNow(added))==File.ReadAllText(ProConsole.FileNow(Profiles.Active))&&s.Has("ProBefore."+added),"121 inherits");
 ProConsole.Pick(s,"series-s",hw);
 Check(files.Select(File.ReadAllText).SequenceEqual(saved),"121 restore");
 Console.WriteLine("OK 121 Vodka "+count+" values, environment, sharing, inheritance and rollback");
 }
}
public sealed partial class Ui {
 internal void TestVodkaKeys(Settings config){
 s=config;
 using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("Pasttelito.Main.xaml"))
 w=(Window)System.Windows.Markup.XamlReader.Load(stream);
 settingsBody=new StackPanel();vodkaKeysOpen=true;VodkaKeysPage();
 var tree=ChildrenOf(settingsBody).ToArray();
 if(tree.OfType<Slider>().Count()!=2||tree.OfType<CheckBox>().Count()!=7||
 VodkaKeys.Groups().Any(a=>!tree.OfType<TextBlock>().Any(t=>t.Text==a.Label)))throw new Exception("Vodka WPF controls");
 dialogTitle=new TextBlock();dialogText=new TextBlock();dialogYes=new Button();dialogNo=new Button();
 dialogCheck=new CheckBox();dialogCheck2=new CheckBox();overlayDialog=new Grid();
 running=true;
 var flag=tree.OfType<CheckBox>().First();bool? oldFlag=flag.IsChecked;flag.IsChecked=!oldFlag;
 var slider=tree.OfType<Slider>().First();double oldValue=slider.Value;slider.Value=slider.Maximum;
 if(flag.IsChecked!=oldFlag||slider.Value!=oldValue||dialogText.Text.Length==0)
 throw new Exception("Vodka WPF busy rollback");
 running=false;
 }
}
}
