using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using Microsoft.Win32;
using System.Diagnostics;
using System.IO.Compression;
using System.Text;
[assembly:AssemblyTitle("Private Magic Chests (No More Communism)")]
[assembly:AssemblyVersion("0.5.0.1")]
[assembly:AssemblyInformationalVersion("0.5.0-alpha.1+private-magic-chests.5")]
static class Install {
 const string Receipt=".ashborne-v4.sha256", Previous=".ashborne-v3.txt";
 const string Mod="ashborne.magic-chest-permissions";
 const string Current="189a2b130a91ebcd87a5735c48e54ec6f6e29f8c91db6d49c3fece672add8478";
 static readonly string[] OldPaths={"powrprof.dll","powrprof.dll.sig","mods/enshwick/enshwick.dll","mods/enshwick/enshwick.dll.sig","mods/"+Mod+"/main.luau","mods/"+Mod+"/pack.toml","Ashborne-Enshwick-LICENSE.txt"};
 static readonly string[] OldHashes={
   "8a75345f5d50bb0f9d1d4fa98651ec897c09cbedcc0d9a3655402c5f739bc811",
   "72111a1c791ce2052086fd475f191fcae7fe346eb73258e08bdeb0a8e3a998e1",
   "7a6847b9f97c5c151a7a467b3544a090effd99011da3b8bd8949b3074370c347",
   "5d94665031695853e0ea97ae75dcfd488dbe8294e93395b904377547dcf24a64",
   "38c2c73e963c9ec8ce769f3fa2518406301dfca08dde253eb111323929eef492",
   "c8cbec76cec112845cbc355ee8bebed4784c0659ea41206f26f971a44c67d702",
   "c5636061768ce41f5d816437da0c848bfd1efcfc0fc6cb07e7eab371bd628d8d",
 };
 public static string CleanPath(string raw){
  return raw.Trim().Trim(new char[]{'"'}).Replace('/',Path.DirectorySeparatorChar);
 }
 public static string Find(string root){
  if(String.IsNullOrEmpty(root))return "";
  var libs=new List<string>{root};
  var f=Path.Combine(root,"steamapps","libraryfolders.vdf");
  if(File.Exists(f))foreach(Match m in Regex.Matches(File.ReadAllText(f),"\"path\"\\s+\"([^\"]+)\"",RegexOptions.IgnoreCase))libs.Add(m.Groups[1].Value.Replace(@"\\",@"\"));
  foreach(var l in libs.OrderByDescending(x=>File.Exists(Path.Combine(x,"steamapps","appmanifest_1203620.acf")))){
   string g=Path.Combine(l,"steamapps","common","Enshrouded");
   if(File.Exists(Path.Combine(g,"enshrouded.exe")))return CleanPath(g);
  }
  return "";
 }
 public static string Detect(){
  foreach(var k in new[]{@"HKEY_CURRENT_USER\Software\Valve\Steam",@"HKEY_LOCAL_MACHINE\SOFTWARE\WOW6432Node\Valve\Steam",@"HKEY_LOCAL_MACHINE\SOFTWARE\Valve\Steam"}){
   try{var s=Find(Registry.GetValue(k,k.Contains("CURRENT_USER")?"SteamPath":"InstallPath","") as string);if(s!="")return s;}catch{}
  }
  try{return Find(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),"Steam"));} catch{return "";}
 }
 static void Check(string p){
  if((Directory.Exists(p)||File.Exists(p)) && (File.GetAttributes(p)&FileAttributes.ReparsePoint)!=0)throw new IOException("Linked path refused. Check "+p);
 }
 static string Hash(string file) {
  using(var s=File.OpenRead(file)) using(var h=SHA256.Create())
   return BitConverter.ToString(h.ComputeHash(s)).Replace("-","").ToLowerInvariant();
 }
 static string At(string root,string relative) {
  string path=root;
  Check(root);
  foreach(var part in relative.Split('/')){
   if(part.Length==0 || part=="." || part==".." || part.Contains("\\") || part.Contains(":"))throw new IOException("Invalid path.");
   path=Path.Combine(path,part);Check(path);
  }
  return path;
 }
 static Stream Resource(string name){
  var s=Assembly.GetExecutingAssembly().GetManifestResourceStream(name);
  if(s==null)throw new IOException("Setup is incomplete. Extract the archive again.");
  return s;
 }
 static string Index(string name){
  using(var r=new StreamReader(Resource(name)))return r.ReadToEnd();
 }
 static List<string> Legacy(string root){
  var record=At(root,Previous);
  var list=new List<string>();
  if(!File.Exists(record)){
   if(File.Exists(At(root,OldPaths[0]))||File.Exists(At(root,OldPaths[2])))
    throw new IOException("An unrecognized Enshwick installation was found. Use its original uninstaller first.");
   return list;
  }
  var lines=File.ReadAllLines(record);
  if(lines.Length!=8||lines[0]!="0.3.0-beta.1")throw new IOException("Unrecognized V3 installation. Use its original uninstaller first.");
  string mods=At(root,"mods");
  if(Directory.Exists(mods) && Directory.GetDirectories(mods).Any(p=>!new[]{Mod,"enshwick"}.Contains(Path.GetFileName(p),StringComparer.OrdinalIgnoreCase)))
   throw new IOException("Other mods are installed. Check whether they need Enshwick before moving them.");
  for(int i=0;i<OldPaths.Length;i++){
   string f=At(root,OldPaths[i]);
   if(!File.Exists(f))continue;
   if(lines[i+1].ToLowerInvariant()!=OldHashes[i]||Hash(f)!=OldHashes[i])
    throw new IOException("Shared or modified V3 file. Check "+OldPaths[i]);
   list.Add(OldPaths[i]);
  }
  list.Add(Previous);return list;
 }
 public static string Folder(string raw) {
  string dir=CleanPath(raw);
  if(string.IsNullOrWhiteSpace(dir))throw new IOException("Choose your Enshrouded game folder.");
  dir=Path.GetFullPath(dir);
  if(File.Exists(dir) && Path.GetFileName(dir).Equals("enshrouded.exe",StringComparison.OrdinalIgnoreCase))dir=Path.GetDirectoryName(dir);
  if(!File.Exists(At(dir,"enshrouded.exe")) || File.Exists(At(dir,"enshrouded_server.exe")))
   throw new IOException("Select the Windows game folder containing enshrouded.exe.");
  return dir;
 }
 // A previous launch's log is never evidence for this game process.
 static string Recent(string root,string relative,DateTime since,int limit){
  string path=At(root,relative);
  if(!File.Exists(path) || File.GetLastWriteTimeUtc(path)<since)return "";
  using(var f=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete)){
   if(f.Length>limit)return "";
   using(var reader=new StreamReader(f))return reader.ReadToEnd();
  }
 }
 public static string Evidence(string state,string log,int pid){
  if(!Regex.IsMatch(state,"\\\"pid\\\"\\s*:\\s*"+pid+"\\s*[,}]")||!Regex.IsMatch(state,"\\\"side\\\"\\s*:\\s*\\\"client\\\""))
    return "Kiln has not yet been detected in the current game session.";
  if(!Regex.IsMatch(log,@"(?im)^\s*\d+\.\s+ashborne 0\.5\.0-alpha\.1 \[loaded\] faults 0\b"))
    return "Kiln is running. Private Magic Chests has not reported a clean start yet.";
  return "Kiln and Private Magic Chests are loaded locally. Open Chest Access in the world to check the connection.";
 }
 static string Live(string root){
  try{
   var games=Process.GetProcessesByName("enshrouded");
   if(games.Length==0)return "Start the game and press F8 near a Magic Chest.";
   foreach(var game in games){
    if(!String.Equals(Path.GetFullPath(game.MainModule.FileName),At(root,"enshrouded.exe"),StringComparison.OrdinalIgnoreCase))continue;
    var since=game.StartTime.ToUniversalTime();
    return Evidence(Recent(root,"kiln/state/mods.json",since,1048576),Recent(root,"kiln/logs/mods.txt",since,131072),game.Id);
   }
   return "Your game is running from a different folder. Check the path.";
  }catch{return "Could not check the current session. See kiln\\logs\\mods.txt.";}
 }
 static void Closed(){
  if(Process.GetProcessesByName("enshrouded").Length!=0) throw new IOException("Close Enshrouded before making changes.");
 }
 static void CopySafe(string source,string destination){
  Directory.CreateDirectory(Path.GetDirectoryName(destination));
  File.Copy(source,destination,false);
  if(Hash(destination)!=Hash(source))throw new IOException("Could not verify the backup.");
 }
 static void Prune(string root,IEnumerable<string> paths){
  foreach(string rel in paths){
   string d=Path.GetDirectoryName(At(root,rel));
   while(d!=null && d.Length>root.Length && d.StartsWith(root,StringComparison.OrdinalIgnoreCase)){
    try {if(!Directory.Exists(d)||Directory.EnumerateFileSystemEntries(d).Any())break;Directory.Delete(d,false);}
    catch{break;}
    d=Path.GetDirectoryName(d);
   }
  }
 }
 public static readonly bool Small=Assembly.GetExecutingAssembly().GetManifestResourceInfo("restore")!=null;
 const string ModFolder="kiln/mods/ashborne/";
 static Dictionary<string,string> ListFiles(string manifest) {
  return manifest.Split(new[]{'\n'},StringSplitOptions.RemoveEmptyEntries)
    .ToDictionary(line=>line.Substring(65).TrimEnd(),line=>line.Substring(0,64),StringComparer.OrdinalIgnoreCase);
 }
 public static string Primary(string raw){
  try{
   var root=Folder(raw);
   var receipt=At(root,Receipt);
   if(File.Exists(receipt)){
    if(File.ReadAllText(receipt)==Index("checksums"))return "Play";
    return "Update & Play";
   }
  }catch{}
  return Small?"Update & Play":"Install & Play";
 }
 public static string Run(string raw,string mode,Action<int,string> progress){
  string root=Folder(raw);
  bool remove=mode=="uninstall",check=mode=="verify",restore=mode=="restore";
  if((remove&&Small)||(restore&&!Small)||!new[]{"install","play","verify","restore","uninstall"}.Contains(mode))
    throw new IOException("That action is unavailable in this edition.");
  if(!check) Closed();
  progress(3,"Checking your game…");
  if(!remove && Hash(At(root,"enshrouded.exe"))!=Current)
    throw new IOException("This release requires Steam build 27410447. Your game file differs. No files have been changed.");
  string receipt=At(root,Receipt), modern=Index("checksums"), legacy=Index("original"), first=Index("revision1"),second=Index("revision2"),third=Index("revision3"),fourth=Index("revision4");
  bool owned=File.Exists(receipt);
  string installed=owned?File.ReadAllText(receipt):"";
  if(owned && installed!=modern && installed!=legacy && installed!=first && installed!=second && installed!=third && installed!=fourth)
    throw new IOException("Unknown installation record. No files have been changed.");
  if(!owned && (Small||remove||check))
    throw new IOException("The original Windows installation was not found here. Check the folder or use Private Magic Chests Setup.");
  if(restore && installed!=modern)throw new IOException("No update to undo.");
  if(check && installed!=modern)throw new IOException("A previous client is installed. Choose Update & Play.");
  if(remove && installed!=modern)throw new IOException("Use the matching installer to remove the previous client.");
  var previous=remove ? new List<string>() : Legacy(root);
  if((check||Small) && previous.Count!=0) throw new IOException("An older client is active. Use the full Private Magic Chests installer.");
  if(!remove && !owned && Directory.Exists(At(root,"kiln")) && (File.Exists(At(root,"kiln/kiln-core.dll"))||File.Exists(At(root,"kiln/kiln.json"))))
    throw new IOException("A separate Kiln installation was found. Use the standalone mod files for Kiln 33.8.");
  if(!remove && Directory.Exists(At(root,"kiln/plugins")) && Directory.EnumerateFiles(At(root,"kiln/plugins"),"*.dll").Any())
    throw new IOException("Separate Kiln plug-ins detected. Use a clean game folder or the standalone mod files.");
  string target=restore?fourth:modern;
  var before=ListFiles(installed);
  var after=ListFiles(target);
  var delta=new List<string>();
  var drop=new List<string>();
  var paths=before.Keys.Union(after.Keys,StringComparer.OrdinalIgnoreCase).ToList();
  if(Small)paths=paths.Where(p=>p=="PMC-Update.exe" || p.StartsWith(ModFolder,StringComparison.Ordinal)).ToList();
  if(Small){
   foreach(string loader in new[]{"dinput8.dll","kiln/kiln-core.dll","kiln/host/Kiln.Ui.dll"}){
    string file=At(root,loader);
    if(!File.Exists(file) || Hash(file)!=after[loader])throw new IOException("Kiln 33.8 needs attention. Check "+loader+" with Private Magic Chests Setup.");
   }
  }
  int k=0;
  foreach(string rel in paths){
   string p=At(root,rel);
   if(Directory.Exists(p))throw new IOException("A folder is in the way. Check "+rel);
   bool exists=File.Exists(p);
   string oldHash,newHash;
   bool known=before.TryGetValue(rel,out oldHash);
   bool want=after.TryGetValue(rel,out newHash)&&!remove;
   if(exists){
    if(!known)throw new IOException("A file from another installation was left untouched. Check "+rel);
    if(Hash(p)!=oldHash)throw new IOException("Modified file left untouched. Check "+rel);
    if(!want || oldHash!=newHash)drop.Add(rel);
   }
   if(want && (!exists || oldHash!=newHash))delta.Add(rel);
   if(++k%12==0)progress(5+k*20/paths.Count,"Verifying files…");
  }
  if(check){
   if(delta.Count>0)throw new IOException("Missing files. Run setup again to repair your installation.");
   return (Small?"Private Magic Chests and the core loader files are verified. ":"All "+paths.Count+" files are verified. ")+Live(root);
  }
  if(delta.Count==0 && installed==target && previous.Count==0 && !remove)return "Already up to date.";
  bool replace=target!=installed;
  if(owned && (replace||remove))drop.Add(Receipt);
  drop.AddRange(previous);
  string work=At(root,".hearthward-"+Guid.NewGuid().ToString("N"));
  string stage=Path.Combine(work,"new"),stash=Path.Combine(work,"old");
  string backup=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Ashborne","V3-backup",DateTime.Now.ToString("yyyyMMdd-HHmmss")+"-"+Guid.NewGuid().ToString("N").Substring(0,6));
  var moved=new List<string>();
  var created=new List<string>();
  bool clean=true;
  Directory.CreateDirectory(work);
  try{
   var add=new List<string>();
   if(!remove){
    progress(26,"Preparing game files…");
    using(var stream=Resource(restore?"restore":"client"))
    using(var zip=new ZipArchive(stream,ZipArchiveMode.Read,false)){
     k=0;
     foreach(string rel in delta){
      string dst=At(stage,rel);
      Directory.CreateDirectory(Path.GetDirectoryName(dst));
      var ent=zip.GetEntry(rel);if(ent==null)throw new IOException("Incomplete archive.");
      using(var src=ent.Open())using(var file=File.Open(dst,FileMode.CreateNew,FileAccess.Write))src.CopyTo(file);
      if(Hash(dst)!=after[rel])throw new IOException("Verification failed for "+rel);
      add.Add(rel);
      if(++k%8==0)progress(26+k*50/delta.Count,"Preparing the mod…");
     }
    }
    if(replace){Directory.CreateDirectory(stage);File.WriteAllText(At(stage,Receipt),target);add.Add(Receipt);}
    foreach(var rel in previous)CopySafe(At(root,rel),At(backup,rel));
   }
   Closed();
   progress(82,remove?"Removing the mod…":restore?"Restoring the original client…":"Finishing setup…");
   foreach(string rel in drop) {
    string original=At(root,rel),saved=At(stash,rel);
    Directory.CreateDirectory(Path.GetDirectoryName(saved));
    File.Move(original,saved);moved.Add(rel);
    if(rel==Receipt?File.ReadAllText(saved)!=installed:before.ContainsKey(rel)&&Hash(saved)!=before[rel])
      throw new IOException("A file changed during setup. Try again after closing the game.");
   }
   k=0;
   foreach(string rel in add){
    string dest=At(root,rel);Directory.CreateDirectory(Path.GetDirectoryName(dest));
    File.Move(At(stage,rel),dest);created.Add(rel);
    if(++k%30==0)progress(83+k*16/add.Count,"Installing files…");
   }
   if(!remove && (File.ReadAllText(receipt)!=target||!File.Exists(At(root,"dinput8.dll"))||
       after.Any(row=>(row.Key=="PMC-Update.exe" || row.Key.StartsWith(ModFolder,StringComparison.Ordinal)) && Hash(At(root,row.Key))!=row.Value)))
      throw new IOException("Final verification failed.");
   Prune(root,moved);
   if(remove)return "Mod and loader removed. Your saves and logs are untouched.";
   if(restore)return "The previous client has been restored.";
   return previous.Count==0 ? "Your mod is ready. Press F8 near a Magic Chest or Quick Stack Station." : "Your mod is ready. V3 was saved in %LOCALAPPDATA%\\Ashborne\\V3-backup.";
  }catch(Exception e){
   try {
    foreach(var rel in created.AsEnumerable().Reverse())File.Delete(At(root,rel));
    foreach(var rel in moved.AsEnumerable().Reverse()){
     string targetPath=At(root,rel);Directory.CreateDirectory(Path.GetDirectoryName(targetPath));File.Move(At(stash,rel),targetPath);
    }
    Prune(root,created);
   }catch{clean=false;throw new IOException("Restore incomplete. Keep "+work+" and leave the game closed. "+e.Message);}
   throw;
  }finally{if(clean)try{Directory.Delete(work,true);}catch{}}
 }
}
