using Ashborne;
using Kiln;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using static PMC.UpdateCore;

int count = 0;
void Check(bool ok, string why) {
    if (!ok) throw new Exception(why);
    Console.WriteLine("OK " + why);
    count++;
}
void Reject(Action a, string why) {
    try { a(); } catch(IOException) { Check(true,why); return; }
    catch(InvalidDataException) { Check(true,why); return; }
    throw new Exception("Unexpected acceptance: " + why);
}
byte[] Bytes(string s) => Encoding.UTF8.GetBytes(s);
Dictionary<string,byte[]> ModFiles(int revision) => new() {
    ["Ashborne.dll"] = Bytes("test fixture "+revision),
    ["kiln.mod.json"] = Bytes("{\"id\":\"ashborne\",\"side\":\"both\",\"entryAssembly\":\"Ashborne.dll\",\"clients\":\"mod\",\"version\":\"0."+revision+".0-alpha.1\"}"),
    ["mod-icon.png"] = Bytes("test icon")
};
byte[] Pack(Dictionary<string,byte[]> contents) {
    using var memory = new MemoryStream();
    using(var z = new ZipArchive(memory,ZipArchiveMode.Create,true)) {
        foreach(var f in contents) {
            using var item = z.CreateEntry(PMC.UpdateCore.Mod+"/"+f.Key).Open();
            item.Write(f.Value);
        }
    }
    return memory.ToArray();
}
var first = ModFiles(5);
var next = ModFiles(6);
string identity = Identity(next);
const string installed = "0.5.0-alpha.1", kiln = "0.2.0-dev.33.8";
var entry = new NetRequiredMod("ashborne","0.6.0-alpha.1",identity);
var advert = new NetServerAdvert("test",null,kiln,null,[entry],1,false,false);
Check(ChestMod.GetOffer(advert,"0.5.1-alpha.1",kiln)==null,"manual review build never launches R5 updater");
ChestMod.Offer Offer(NetServerAdvert ad) => ChestMod.GetOffer(ad,installed,kiln);
Check(Offer(advert) is {Target:6, CanUpdate:true},"newer server");
Check(Offer(advert with {Required=[entry with {Version=installed}]})==null,"same release");
Check(Offer(advert with {Required=[entry with {Version="0.4.0-alpha.1"}]})==null,"older server");
Check(Offer(advert with {Required=[entry with {Version="../r7"}]})==null,"invalid version");
Check(Offer(advert with {Required=[entry with {Id="other"}]})==null,"other mod");
Check(Offer(advert with {Required=[entry,entry]})==null,"ambiguous release");
Check(Offer(advert with {Pending=true})==null && Offer(advert with {Truncated=true})==null,"incomplete handshake");
Check(!Offer(advert with {Kiln="different"}).CanUpdate,"different Kiln");
Check(!Offer(advert with {Required=[entry with {Hash="bad"}]}).CanUpdate,"missing hash");

string root = Directory.CreateTempSubdirectory("pmc-tests-").FullName;
try {
    using var rsa = RSA.Create(3072);
    string helperHash = Hash(Bytes("helper"));
    byte[] Sign(byte[] b) => rsa.SignData(SigningInput(helperHash,b), HashAlgorithmName.SHA256,RSASignaturePadding.Pkcs1);
    var package = Pack(next);
    var signature = Sign(package);
    var verified = Verify(package,signature,rsa,helperHash,6,identity);
    Check(Identity(verified)==identity,"signed update");
    Reject(()=>Verify(package,signature,rsa,helperHash,7,identity),"wrong target");
    Reject(()=>Verify(package,signature,rsa,helperHash,6,Identity(first)),"wrong server hash");
    Reject(()=>Verify(package,signature,rsa,"another helper",6,identity),"wrong updater");
    Reject(()=>Verify(package,[..signature.Skip(1)],rsa,helperHash,6,identity),"short signature");
    Reject(()=>Verify([..package,(byte)1],signature,rsa,helperHash,6,identity),"tampered download");
    var extra = Pack(new(next) { ["../other"]=Bytes("blocked") });
    Reject(()=>Verify(extra,Sign(extra),rsa,helperHash,6,identity),"unexpected path");
    var folder = Path.Combine(root,PMC.UpdateCore.Mod);
    Directory.CreateDirectory(folder);
    foreach(var item in first) File.WriteAllBytes(Path.Combine(folder,item.Key),item.Value);
    Check(DirHash.Compute(folder)==Identity(first),"Kiln kdh1 agreement");
    var record = Path.Combine(root,Receipt);
    void Save(string rel,string content) => File.WriteAllText(Path.Combine(root,rel),content);
    Save(Helper,"helper");
    Save("kiln/mods/other.dll","unchanged");
    string receipt = helperHash+" "+Helper+"\n"+string.Concat(first.Select(f=>Hash(f.Value)+" "+PMC.UpdateCore.Mod+"/"+f.Key+"\n"));
    Reject(()=>Apply(root,6,"",helperHash,verified,()=>{}),"unmanaged install");
    Save(Receipt,receipt);
    Reject(()=>Preflight(root,5,"",helperHash),"downgrade or replay");
    Save(PMC.UpdateCore.Mod+"/other","mine");
    Reject(()=>Preflight(root,6,"",helperHash),"custom file");
    File.Delete(Path.Combine(folder,"other"));
    Save(Receipt,"modified");
    Reject(()=>Preflight(root,6,"",helperHash),"corrupt receipt");
    Save(Receipt,receipt);
    Reject(()=>Apply(root,6,"",helperHash,verified,()=>throw new IOException()),"game still running");
    int step=0;
    Reject(()=>Apply(root,6,"",helperHash,verified,()=>{ if(++step==3)throw new IOException(); }),"failure after activation");
    Check(step==3 && DirHash.Compute(folder)==Identity(first) && File.ReadAllText(record)==receipt,"rollback restores files and receipt");
    var backup = Apply(root,6,"",helperHash,verified,()=>{});
    Check(DirHash.Compute(folder)==identity && File.ReadAllText(record).Contains(Hash(next["Ashborne.dll"])),"applied upgrade");
    Check(DirHash.Compute(Path.Combine(backup,"ashborne"))==Identity(first),"backup retained");
    Check(File.ReadAllText(Path.Combine(root,"kiln/mods/other.dll"))=="unchanged","unrelated mod untouched");
} finally { Directory.Delete(root,true); }
Console.WriteLine($"{count} update checks passed");

if (args.Length==1) {
    var d = args[0];
    using var pinned = RSA.Create();
    pinned.ImportFromPem(File.ReadAllText("updater/release-01.pub"));
    byte[] ReadAsset(string name) => File.ReadAllBytes(Path.Combine(d,name));
    var pkg = ReadAsset("PMC-R5-Mod.zip");
    var sig = ReadAsset("PMC-R5-Mod.zip.sig");
    var live = new Dictionary<string,byte[]>();
    foreach (string file in first.Keys) live.Add(file,ReadAsset("mod/"+file));
    var checkedFiles = Verify(pkg,sig,pinned,Hash(ReadAsset(Helper)),5,Identity(live));
    Check(Identity(checkedFiles)==Identity(live),"R5 detached signature, helper binding and package identity");
}
