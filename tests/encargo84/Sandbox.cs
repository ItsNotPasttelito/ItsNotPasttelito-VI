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
 foreach(bool busy in new[]{true,false}){
 versionBusy=busy;settingsBody.Children.Clear();ModMenuTab();
 var tree=ChildrenOf(settingsBody).ToList();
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
 [STAThread] static int Main(){
 try{
 var s=LarpVersions.Config=new Settings();
 Check(Game.IsInside(Settings.Home,Game.LauncherDir)&&Game.IsInside(Game.LocalAppData,Game.LauncherDir),"paths");
 if(System.Diagnostics.Process.GetCurrentProcess().ProcessName=="larp"){
 Check(Game.AnyGameRunning(),"process name");
 Reject<IOException>(()=>ViceX.Sync(s));
 Reject<IOException>(()=>Homestead.Place(s,Game.LarpDir,Profiles.Active,Path.Combine(Game.LauncherDir,"payload"),"RC18",CancellationToken.None));
 Console.WriteLine("OK simulated open game rejects sync and install");return 0;}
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
 return 0;
 }catch(Exception e){Console.WriteLine(e);return 1;}
 }
}
}
