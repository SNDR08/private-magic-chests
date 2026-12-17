#pragma warning disable KILNX033
using Kiln;
using System.Diagnostics;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.RegularExpressions;

namespace Ashborne;

public sealed partial class ChestMod
{
    UiWindow? updateWindow;
    volatile Offer? pendingUpdate;
    string updateError = "";
    internal sealed record Offer(int Current, int Target, string Hash, bool CanUpdate);

    // Only the active handshake can offer a release. Never read old server history or a server URL.
    internal static Offer? GetOffer(NetServerAdvert? advert, string installed, string kiln)
    {
        if (advert is not { Present: true, Truncated: false, Pending: false }) return null;
        var entries = advert.Required.Where(m => m.Kind == "kiln" && m.Id == "ashborne").Take(2).ToArray();
        if (entries.Length != 1) return null;
        var entry = entries[0];
        static int Revision(string value)
        {
            var match = Regex.Match(value, @"\A0\.([1-9][0-9]{0,3})\.0-alpha\.1\z");
            return match.Success ? int.Parse(match.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture) : 0;
        }
        int current = Revision(installed), target = Revision(entry.Version);
        if (current < 5 || target <= current) return null;
        bool compatible = advert.Kiln == kiln && Regex.IsMatch(entry.Hash, @"\Akdh1:[0-9a-f]{64}\z");
        return new(current, target, entry.Hash, compatible);
    }

    void OnWelcome(NetPeer peer) => CheckRelease();
    void OnRefusal(string reason, IReadOnlyList<string> detail) => CheckRelease();

    void ListenForUpdates()
    {
        updateWindow = Ui.Window("Private Magic Chests", DrawUpdate, new UiWindowOptions {
            Style=UiStyle.Game, StartOpen=false, Interactive=true, Width=620, Height=370,
            PlacementId="ashborne.update", Position=(.5f,.5f), FirstUsePivot=(.5f,.5f),
            Backdrop=true, TitleMark=UiTitleMark.OwnerIcon
        });
        Network.Rejected += OnRefusal;
        Network.ServerReady += OnWelcome;
    }

    void CheckRelease()
    {
        var offer = GetOffer(Network.ServerAdvert, Version, Game.KilnVersion);
        updateError = "";
        pendingUpdate = offer;
        if (offer != null) CloseMenu();
        updateWindow!.Open = offer != null;
    }

    void DrawUpdate(UiDraw u)
    {
        var offer = pendingUpdate;
        if (offer == null || u.KeyPressed(UiKey.Escape, claim:true)) { updateWindow!.Open=false; return; }
        Section(u, "Mod update available");
        Note(u, $"Installed   R{offer.Current}      /      Server requires   R{offer.Target}", Sea);
        if (!offer.CanUpdate || updateError.Length != 0)
        {
            Note(u, updateError.Length != 0 ? updateError : "Check the server's Kiln version and install the matching setup manually.", Gold);
            if (u.Button("Close")) updateWindow!.Open=false;
            return;
        }
        u.TextWrapped("Download the signed update from GitHub? Enshrouded will close after verification and restart through Steam. Save your progress first.");
        var action = Buttons(u, false,
            new Command("Update & Restart", "update", UiButtonKind.Primary, "Install this server's version."),
            new Command("Later", "later", UiButtonKind.Secondary, "Leave your game unchanged."));
        if (action == null || pendingUpdate != offer) return;
        if (action == "update")
        {
            try { StartUpdater(offer); }
            catch (Exception) {
                updateError = "Use the official Windows setup to install or repair the updater. Manual installs must be updated by hand.";
                return;
            }
        }
        updateWindow!.Open=false;
    }

    static void StartUpdater(Offer offer)
    {
        if (!OperatingSystem.IsWindows() || Environment.ProcessPath is not string game ||
            !string.Equals(Path.GetFileName(game), "enshrouded.exe", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException();
        string root = Path.GetDirectoryName(game)!;
        string tool = Path.Combine(root, "PMC-Update.exe");
        string? trusted = typeof(ChestMod).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
            .SingleOrDefault(a => a.Key == "UpdaterSHA256")?.Value;
        if (trusted?.Length != 64 || !File.Exists(Path.Combine(root,".ashborne-v4.sha256")) ||
            (File.GetAttributes(tool) & FileAttributes.ReparsePoint) != 0) throw new IOException();
        using var locked = File.Open(tool, FileMode.Open, FileAccess.Read, FileShare.Read);
        if (Convert.ToHexStringLower(SHA256.HashData(locked)) != trusted) throw new IOException();
        using var child = Process.Start(new ProcessStartInfo(tool) {
            WorkingDirectory=root, UseShellExecute=false,
            ArgumentList={ Environment.ProcessId.ToString(), offer.Target.ToString(), offer.Hash }
        }) ?? throw new IOException();
    }
}
