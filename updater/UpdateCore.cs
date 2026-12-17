using System;
using System.IO;
using System.IO.Compression;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Security.Cryptography;
using System.Text.RegularExpressions;

namespace PMC {
    // Shared by the Windows helper and the cross-platform tests. No network or process control.
    internal static class UpdateCore {
        internal const string Mod = "kiln/mods/ashborne", Receipt = ".ashborne-v4.sha256";
        internal const string Helper = "PMC-Update.exe";
        internal const int Limit = 4 * 1024 * 1024;
        static readonly string[] Names = { "Ashborne.dll", "kiln.mod.json", "mod-icon.png" };

        internal static void Require(bool ok, string error) {
            if (!ok) throw new InvalidDataException(error);
        }
        internal static string Hash(byte[] bytes) {
            using (var h = SHA256.Create())
                return BitConverter.ToString(h.ComputeHash(bytes)).Replace("-", "").ToLowerInvariant();
        }
        internal static string PathIn(string root, string fixedName) {
            string path = root;
            foreach (var part in new[] { "" }.Concat(fixedName.Split('/'))) {
                path = Path.Combine(path, part);
                Require((File.GetAttributes(path) & FileAttributes.ReparsePoint) == 0, "Linked paths are unsupported.");
            }
            return path;
        }
        internal static byte[] Read(Stream source, int max) {
            using (var dst = new MemoryStream()) {
                var block = new byte[16384];
                int n;
                while ((n = source.Read(block, 0, block.Length)) > 0) {
                    Require(dst.Length + n <= max, "Package exceeds size limit.");
                    dst.Write(block, 0, n);
                }
                return dst.ToArray();
            }
        }
        internal static byte[] FileBytes(string root, string path) {
            using (var f = File.OpenRead(PathIn(root, path))) return Read(f, Limit);
        }
        [DataContract]
        sealed class Manifest {
            [DataMember] public string id = "";
            [DataMember] public string version = "";
            [DataMember] public string entryAssembly = "";
            [DataMember] public string side = "";
            [DataMember] public string clients = "";
        }
        static int Revision(Dictionary<string,byte[]> files) {
            using (var ms = new MemoryStream(files["kiln.mod.json"])) {
                var m = (Manifest)new DataContractJsonSerializer(typeof(Manifest)).ReadObject(ms);
                Require(m != null && m.id == "ashborne" && m.entryAssembly == "Ashborne.dll" &&
                    m.clients == "mod" && m.side == "both", "Wrong mod or edition.");
                var match = Regex.Match(m.version, @"\A0\.([1-9][0-9]{0,3})\.0-alpha\.1\z");
                Require(match.Success, "Unrecognized release number.");
                return int.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture);
            }
        }
        internal static string Identity(Dictionary<string,byte[]> files) {
            // Kiln kdh1, ordinal UTF-8 order for our three fixed ASCII names.
            var rows = new StringBuilder();
            foreach (var name in Names)
                rows.Append(name).Append('\0').Append(files[name].Length.ToString(CultureInfo.InvariantCulture))
                    .Append('\0').Append(Hash(files[name])).Append('\n');
            return "kdh1:" + Hash(Encoding.UTF8.GetBytes(rows.ToString()));
        }
        internal static byte[] SigningInput(string helperHash, byte[] package) {
            return Encoding.ASCII.GetBytes("PMC-Mod-v1\n" + helperHash + "\n" + Hash(package) + "\n");
        }
        internal static Dictionary<string,byte[]> Verify(byte[] package, byte[] signature, RSA publicKey,
                string helperHash, int target, string expected) {
            Require(package.Length <= Limit && signature.Length == 384 &&
                publicKey.VerifyData(SigningInput(helperHash, package), signature, HashAlgorithmName.SHA256,
                    RSASignaturePadding.Pkcs1), "Signature check failed. No files changed.");
            var files = new Dictionary<string,byte[]>();
            using (var zip = new ZipArchive(new MemoryStream(package), ZipArchiveMode.Read)) {
                Require(zip.Entries.Count == Names.Length, "Unexpected package layout.");
                foreach (string name in Names) {
                    var entry = zip.GetEntry(Mod + "/" + name);
                    Require(entry != null && entry.Length > 0 && entry.Length <= Limit, "Incomplete mod package.");
                    using (var stream = entry.Open()) files.Add(name, Read(stream, Limit));
                }
            }
            Require(Revision(files) == target && Identity(files) == expected, "The signed release differs from the server.");
            return files;
        }
        static Dictionary<string,byte[]> Installed(string root) {
            string dir = PathIn(root, Mod);
            Require(Directory.GetFileSystemEntries(dir).Length == Names.Length, "Custom files in the mod folder. Update manually.");
            return Names.ToDictionary(n => n, n => FileBytes(root, Mod + "/" + n));
        }
        static string Rows(Dictionary<string,byte[]> files) {
            return string.Concat(Names.Select(n => Hash(files[n]) + " " + Mod + "/" + n + "\n"));
        }
        internal static string Preflight(string root, int target, string runtimeRows, string helperHash) {
            var files = Installed(root);
            int current = Revision(files);
            Require(current >= 5 && target > current && target <= 9999, "No supported upgrade for this installation.");
            string prefix = runtimeRows + helperHash + " " + Helper + "\n";
            Require(Hash(FileBytes(root, Helper)) == helperHash &&
                FileBytes(root, Receipt).SequenceEqual(Encoding.UTF8.GetBytes(prefix + Rows(files))),
                "Unknown installation or modified files. Use the matching Windows setup.");
            return prefix;
        }
        internal static string Apply(string root, int target, string runtimeRows, string helperHash,
            Dictionary<string,byte[]> files, Action ensureClosed) {
            ensureClosed();
            string prefix = Preflight(root, target, runtimeRows, helperHash);
            Require(Revision(files) == target, "Wrong release.");
            var receipt = PathIn(root, Receipt);
            var active = PathIn(root, Mod);
            string backup = Path.Combine(root, ".pmc-backup-" + Guid.NewGuid().ToString("N"));
            string stage = Path.Combine(backup, "new"), old = Path.Combine(backup, "ashborne");
            string oldRecord = Path.Combine(backup, Receipt), next = Path.Combine(backup, "next");
            var expected = Encoding.UTF8.GetBytes(prefix + Rows(files));
            Directory.CreateDirectory(stage);
            foreach (string name in Names) File.WriteAllBytes(Path.Combine(stage, name), files[name]);
            File.WriteAllBytes(next, expected);
            bool moved = false, activated = false, replaced = false;
            try {
                ensureClosed();
                Preflight(root, target, runtimeRows, helperHash);
                Directory.Move(active, old);
                moved = true;
                Directory.Move(stage, active);
                activated = true;
                File.Replace(next, receipt, oldRecord);
                replaced = true;
                ensureClosed();
                Require(Identity(Installed(root)) == Identity(files) &&
                    FileBytes(root, Receipt).SequenceEqual(expected), "Post-install verification failed.");
                return backup;
            } catch {
                try {
                    if (replaced) File.Replace(oldRecord, receipt, null);
                    if (activated) Directory.Move(active, stage);
                    if (moved) Directory.Move(old, active);
                } catch {
                    throw new IOException("Automatic recovery failed. Keep the game closed. Recovery folder: " + backup);
                }
                throw;
            }
        }
    }
}
