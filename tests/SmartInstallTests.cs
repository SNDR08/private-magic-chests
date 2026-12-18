using System.IO.Compression;
using System.Security.Cryptography;
using PMC;

string output = Path.GetFullPath(args[0]);
string root = Directory.CreateTempSubdirectory("pmc-smart-").FullName;
string F(string path) => Path.Combine(root,path);
string O(string path) => Path.Combine(output,path);
void Write(string name,string data) {
    Directory.CreateDirectory(Path.GetDirectoryName(F(name)));
    File.WriteAllText(F(name),data);
}
int passed=0;
void Check(bool ok,string label) {
    if (!ok) throw new Exception(label);
    Console.WriteLine("OK "+label);
    passed++;
}
string Run(string action="install") => Install.Run(root,action,(_,_)=>{});
void Ready(){
    UpdateCore.Preflight(root,6,File.ReadAllText(O("runtime")),UpdateCore.Hash(File.ReadAllBytes(O("PMC-Update.exe"))));
}
string Snapshot() => string.Join("\n",Directory.GetFiles(root,"*",SearchOption.AllDirectories)
    .OrderBy(x=>x).Select(x=>x+Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(x)))));
void Block(string msg) {
    var before=Snapshot();
    try { Run(); } catch(IOException) { Check(Snapshot()==before,msg); return; }
    throw new Exception("Unexpected install: "+msg);
}
const string mod="kiln/mods/ashborne/", other="kiln/mods/other/other.dll";
try {
    Write("enshrouded.exe","fixture");
    Write("winhttp.dll","foreign"); Block("other loader preserved"); File.Delete(F("winhttp.dll"));
    Write("dinput8.dll","foreign"); Block("unknown dinput8 preserved"); File.Delete(F("dinput8.dll"));
    if(Install.Small){
        Block("compact installer rejects unmanaged folder");
        ZipFile.ExtractToDirectory(O("client.bin"),root);
    }else{
        Run(); Ready(); Check(File.Exists(F(".pmc-installed-kiln")),"new install owns loader");
        Run("uninstall"); Check(!File.Exists(F("dinput8.dll")),"remove unshared bundled loader");
        Run(); Write(other,"independent"); Run("uninstall");
        Check(File.Exists(F("dinput8.dll")) && File.ReadAllText(F(other))=="independent","other mod added later keeps loader");
        Write("kiln/plugins/helper.dll","plugin");
        Write("kiln/kiln.json","{\"clr\":false}"); Block("disabled managed runtime");
        Write("kiln/kiln.json","{\"clr\":true,\"log_level\":\"debug\"}");
        var saved=File.ReadAllBytes(F("kiln/kiln-core.dll"));
        Write("kiln/kiln-core.dll","other"); Block("incompatible Kiln core");
        File.WriteAllBytes(F("kiln/kiln-core.dll"),saved);
        Write("kiln/mods/other/kiln.mod.json","{\"id\":\"ashborne\"}"); Block("duplicate mod");
        Write("kiln/mods/other/kiln.mod.json","{\"id\":\"other\"}");
        Write(mod+"Ashborne.dll","custom"); Block("custom mod preserved"); File.Delete(F(mod+"Ashborne.dll"));
        Write("PMC-Update.exe","custom"); Block("unrecognized helper preserved"); File.Delete(F("PMC-Update.exe"));
        var original=Snapshot();
        Run(); Ready(); Run("verify"); Check(!File.Exists(F(".pmc-installed-kiln")),"existing Kiln stays independent");
        var installed=Snapshot(); Run(); Check(Snapshot()==installed,"repeat install unchanged");
        Write(mod+"extra.ini","custom"); Block("extra mod files preserved"); File.Delete(F(mod+"extra.ini"));
        Run("uninstall"); Check(Snapshot()==original,"all existing files match after uninstall");
        ZipFile.ExtractToDirectory(O("previous.bin"),root);
        Run(); Ready(); Check(File.ReadAllText(F(other))=="independent","standalone R4 upgraded");
        Run("uninstall"); Check(Snapshot()==original,"standalone upgrade keeps shared Kiln");
    }
    ZipFile.ExtractToDirectory(O("previous.bin"),root,true);
    File.Delete(F("PMC-Update.exe"));
    File.Copy(O("R4-files.sha256"),F(".ashborne-v4.sha256"),true);
    Write(other,"independent");
    Run(); Ready(); Check(File.ReadAllText(F(other))=="independent","managed R4 upgrade");
    if(Install.Small){
        Run("restore");
        Check(!File.Exists(F("PMC-Update.exe")) && File.ReadAllText(F(other))=="independent","rollback to R4");
        Run(); Ready();
    }else{
        Run("uninstall");Check(File.Exists(F("dinput8.dll")),"legacy ownership kept conservative");
    }
    Console.WriteLine($"{passed} checks passed");
} finally { Directory.Delete(root,true); }
