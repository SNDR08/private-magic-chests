[Private Magic Chests](../README.md) / R5 preview

# Server-selected updates

R5 is the first client that can display the prompt. The R4 to R5 transition is manual. A managed R5 client and an R5 server should connect quietly. An R5 client needs a **newer** compatible host and matching signed release assets to test the full automatic path. The current public R4 release does not provide that test.

## Player experience

1. On a Kiln welcome or refusal, [UpdatePrompt.cs](../src/UpdatePrompt.cs) checks the current server's required mods. It does not read the user's connection history. The host needs to advertise requirements. Missing, ambiguous or incomplete advertisements do not trigger downloads.
2. A newer release with the expected version format shows **Mod update available**. **Later** or **Esc** dismisses the prompt. **Update & Restart** starts the local helper after checking its pinned SHA-256. Save progress before accepting.
3. [Windows.cs](Windows.cs) checks the client, helper, loader and installation record. It contacts only the fixed GitHub repository and allowed GitHub asset hosts. The request names the release. It sends no player ID, server name, token or server address. The download hosts can see normal request metadata such as the player's IP address.
4. [UpdateCore.cs](UpdateCore.cs) verifies an RSA-3072/SHA-256 signature bound to the exact helper, then checks the three allowed entries, target revision and the server's Kiln directory hash. A host cannot choose a download URL or authorize its own package.
5. The helper asks the matching Enshrouded process to close normally. Approve any in-game exit dialog. A timeout cancels the update. The helper never forcibly terminates the game. It swaps only the mod folder and updates its managed receipt, then requests a Steam restart. Join the server again manually.

A backup folder named `.pmc-backup-<random id>` in the game root holds the previous mod and receipt. Handled installation exceptions trigger rollback. A power loss, forced exit or later game crash may require manual recovery. Close the game and move the current mod and receipt aside before restoring the matching pair from a known-good backup. Never restore just one of the two.

**Manual Kiln installs, different loaders and changed game builds require manual review.** The helper does not upgrade Kiln, game binaries, other mods or a dedicated server. The updater does not run at Windows startup. Windows executables do not carry an Authenticode signature. The detached signature covers the mod update delivered to the installed helper.

## Build the R5 preview

Use Linux with .NET SDK 10.0.100, the .NET Framework 4.8 reference assemblies, OpenSSL, Python 3.9+ and the pinned [Kiln 33.8 runtime](https://github.com/frostdev-ops/kiln/releases/tag/v0.2.0-dev.33.8). Set NET48 to the directory containing mscorlib.dll. Populate either the API layout from the R4 guide or use the references from this runtime.

```sh
export NET48=/path/to/build/.NETFramework/v4.8
export KilnApiRoot="$PWD/../api"
mkdir -p "$KilnApiRoot/kiln/lib" "$KilnApiRoot/lib/net10.0"
unzip -jo /path/to/kiln-runtime-0.2.0-dev.33.8.zip 'kiln/host/Kiln.*.dll' -d "$KilnApiRoot/kiln/lib"
mv "$KilnApiRoot/kiln/lib/Kiln.Api.dll" "$KilnApiRoot/lib/net10.0/"
dotnet run --project tests/PolicyTests.csproj -c Release
dotnet run --project tests/UpdateTests.csproj -c Release
bash setup/build.sh /path/to/kiln-runtime-0.2.0-dev.33.8.zip /path/to/Private-Magic-Chests-R4-Server.zip out
```

The script verifies the two input archives, builds the helper first, then embeds its hash in the mod. Use the same mod build on both sides. A direct dotnet build without UpdaterSHA256 intentionally disables helper launch. The R5 AMP script and manifest are generated from the pinned R4 server archive. The copies in [server](../server) match the private preview. A rebuild with different tool versions may change binary hashes.

## Release procedure for compatible successors

- Branch from the tested baseline. Assign a unique revision N. Use version `0.N.0-alpha.1` in the mod, project and manifest. Keep the same game, Kiln, protocol and helper for this update channel. Preserve the helper SHA-256 from the installed baseline when building the mod. Changes to the helper require a separately reviewed bootstrap installer.
- Review changes and run both test suites. Prepare a ZIP containing exactly `kiln/mods/ashborne/Ashborne.dll`, `kiln/mods/ashborne/kiln.mod.json` and `kiln/mods/ashborne/mod-icon.png`. Use the same bytes on the server. Keep each file and the ZIP within 4 MiB.
- On the trusted signing machine, independently verify both hashes. The ASCII signing input is three LF-terminated lines consisting of `PMC-Mod-v1`, lowercase SHA-256 of the installed helper and lowercase SHA-256 of the ZIP. Sign it using RSA PKCS#1 v1.5 with SHA-256. Keep signing keys outside the repository, game folders and build artifacts. The public verification key is [release-01.pub](release-01.pub).
- Verify the detached signature locally. For R5, copy the detached signature into the output directory and run `dotnet run --project tests/UpdateTests.csproj -c Release -- out` to include the real-package check. Never sign a synthetic test version with the release key.
- After review, tag the exact approved commit as `rN`. Attach `PMC-RN-Mod.zip` and `PMC-RN-Mod.zip.sig` to that GitHub release. Replace N with the decimal revision everywhere. Never overwrite an earlier release. Publish assets before the host switches versions. The updater never follows the latest release.
- Test on a cloned server with two Windows clients. Verify welcome and refusal flows, dismissal, exit cancellation, restart, other mods, saved rights, inventory counts and offline recovery. A changed Kiln version, lack of an advertisement, corrupt download or missing release must leave the existing installation intact.

## Verification so far

838 policy checks and 27 update checks passed offline, including Kiln hash agreement, altered downloads, mismatched versions, custom files, replay and rollback after activation. The preview signature was verified separately. A temporary .NET fixture used the actual R4 payload with a dummy game executable and a fixture-specific build check to exercise upgrade, restore and upgrade again. The shipping build check was retained. Windows UI, live Kiln events, the GitHub download of a future release and the Steam restart still require end-to-end testing.
