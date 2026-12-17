using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Diagnostics;
using System.Net;
using System.Net.Http;
using System.Security.Cryptography;
using System.Threading;
using System.Windows.Forms;
using System.Globalization;
using System.Text.RegularExpressions;
using static PMC.UpdateCore;

namespace PMC {
    static class Windows {
        const string Title = "Private Magic Chests";
        const string GameHash = "189a2b130a91ebcd87a5735c48e54ec6f6e29f8c91db6d49c3fece672add8478";
        static string Resource(string name) {
            using (var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(name))
            using (var reader = new StreamReader(stream)) return reader.ReadToEnd();
        }

        static byte[] Fetch(string asset, int max) {
            Uri url = new Uri("https://github.com/SNDR08/private-magic-chests/releases/download/" + asset);
            using (var handler = new HttpClientHandler { AllowAutoRedirect=false, UseCookies=false })
            using (var client = new HttpClient(handler) { Timeout=TimeSpan.FromSeconds(30), MaxResponseContentBufferSize=max }) {
                client.DefaultRequestHeaders.UserAgent.ParseAdd("PrivateMagicChests/5");
                for (int i=0; i<3; i++) {
                    using (var reply = client.GetAsync(url).GetAwaiter().GetResult()) {
                        if (reply.StatusCode == HttpStatusCode.OK)
                            return reply.Content.ReadAsByteArrayAsync().GetAwaiter().GetResult();
                        var next = reply.Headers.Location;
                        Require((int)reply.StatusCode >= 300 && (int)reply.StatusCode < 400 &&
                            next != null && next.IsAbsoluteUri && next.Scheme == "https" && next.IsDefaultPort &&
                            next.UserInfo == "" && (next.Host == "github.com" ||
                            next.Host == "release-assets.githubusercontent.com" || next.Host == "objects.githubusercontent.com"),
                            "Release unavailable. Ask your host to check the published version.");
                        url = next;
                    }
                }
            }
            throw new IOException("Too many redirects.");
        }
        static void Closed() {
            Require(Process.GetProcessesByName("enshrouded").Length == 0,
                "Enshrouded is still running. Close it before updating.");
        }
        static void CheckGame(string root, string runtime) {
            Require(!File.Exists(Path.Combine(root,"enshrouded_server.exe")), "Client only.");
            using (var stream = File.OpenRead(PathIn(root, "enshrouded.exe")))
            using (var sha = SHA256.Create())
                Require(BitConverter.ToString(sha.ComputeHash(stream)).Replace("-","").ToLowerInvariant()==GameHash,
                        "Game build changed. Install a matching setup.");
            foreach (var name in new[] {"dinput8.dll","kiln/kiln-core.dll","kiln/host/Kiln.Ui.dll"}) {
                using (var stream = File.OpenRead(PathIn(root,name)))
                using (var sha = SHA256.Create()) {
                    string row = BitConverter.ToString(sha.ComputeHash(stream)).Replace("-","").ToLowerInvariant()+" "+name;
                    Require(runtime.Split('\n').Contains(row), "Kiln files differ. Check the installed version.");
                }
            }
        }
        static void Run(string[] args) {
            Require(args.Length==3 && Regex.IsMatch(args[1],@"\A[1-9][0-9]{0,3}\z") &&
                Regex.IsMatch(args[2],@"\Akdh1:[0-9a-f]{64}\z"), "Start this helper from the in-game update prompt.");
            int pid = int.Parse(args[0],CultureInfo.InvariantCulture), target = int.Parse(args[1],CultureInfo.InvariantCulture);
            string root = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
            string runtime = Resource("runtime"), self = Hash(FileBytes(root, Helper));
            using (var game = Process.GetProcessById(pid))
            using (var rsa = RSA.Create()) {
                Require(string.Equals(game.MainModule.FileName,PathIn(root,"enshrouded.exe"),StringComparison.OrdinalIgnoreCase),
                    "The running client is in a different folder.");
                CheckGame(root, runtime);
                Preflight(root, target, runtime, self);
                rsa.ImportParameters(new RSAParameters { Modulus=Convert.FromBase64String(Resource("modulus")),
                    Exponent=new byte[] {1,0,1} });
                string asset = "r"+args[1]+"/PMC-R"+args[1]+"-Mod.zip";
                var data = Fetch(asset,Limit);
                var signature = Fetch(asset+".sig",8192);
                var files = Verify(data,signature,rsa,self,target,args[2]);
                // A user may cancel the normal close request. Never kill a process.
                if (!game.HasExited) {
                    if (!game.CloseMainWindow())
                        MessageBox.Show("The update is verified. Please exit Enshrouded normally to continue.",Title);
                    Require(game.WaitForExit(120000),"The game stayed open. Update cancelled.");
                }
                Closed();
                CheckGame(root, runtime);
                Apply(root,target,runtime,self,files,Closed);
            }
            try { Process.Start(new ProcessStartInfo("steam://rungameid/1203620"){UseShellExecute=true}); }
            catch { MessageBox.Show("Update installed. Open Enshrouded in Steam.",Title); }
        }
        [STAThread]
        static void Main(string[] args) {
            using (var single = new Mutex(false,@"Local\PrivateMagicChests.Update")) {
                try {
                    bool entered;
                    try { entered = single.WaitOne(0); } catch (AbandonedMutexException) { entered=true; }
                    if (!entered) return;
                    try { Run(args); } finally { single.ReleaseMutex(); }
                } catch (Exception e) {
                    var detail = e is InvalidDataException || e.Message.StartsWith("Automatic recovery failed.")
                        ? e.Message : "Check the connection, game files and write access, then try again.";
                    MessageBox.Show("Update stopped. "+detail,Title,MessageBoxButtons.OK,MessageBoxIcon.Warning);
                }
            }
        }
    }
}
