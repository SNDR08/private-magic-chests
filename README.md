# Private Magic Chests (No More Communism)

**R5.1 · 0.5.1-alpha.1 · Server administrator review**

This branch is for source review and disposable multiplayer tests. Keep valuable worlds on hold. Read the [audit findings and test plan](AUDIT-RESOLUTION.md) before testing.

## Build and verify

Use .NET SDK 10.0.100 and [Kiln 0.2.0-dev.33.8](https://github.com/frostdev-ops/kiln/releases/tag/v0.2.0-dev.33.8). Extract the release asset `Kiln.Api.0.2.0-dev.33.8.nupkg` into a separate directory. Its SHA-256 is `c227c846b51408f488c785e4976826a83edde94bb0b2d28c3494c5415432f3c3`.

From the repository root, use Bash on Linux with sha256sum available.

```bash
export KilnApiRoot=/absolute/path/to/extracted/api
bash review.sh
(cd src/bin/Release/net10.0 && sha256sum -c ../../../../SHA256SUMS)
```

The hashes describe the three files from the review build. If a local build differs, review the SDK, compiler inputs and differences before testing.

## Isolated test deployment

Use a disposable dedicated server build 27410843 and two Windows Steam clients build 27410447, all with the specified Kiln version. Stop the test instances and back up the entire world, attached mod data and existing mod directory outside the game. Use separate manually managed Kiln installations. Copy only Ashborne.dll, kiln.mod.json and mod-icon.png from the release output to kiln/mods/ashborne/ on all three systems. Keep one copy per installation.

The network channel requires 5.1 on both sides. Existing access.v4 and station.v1 keys are retained. The inherited setup, AMP scripts, update helper, signing instructions and older documentation target previous packages. Do not use them to install this preview. It has no signed automatic upgrade path. No new keys or credentials are required.

Stop if the server does not report R5.1 READY, if the hook log warns about unprotected deposits or if any item count differs. To roll back, stop the test instances and restore matching world, mod data and client/server binaries together.

[Player controls](docs/PLAYERS.md) · [R5 baseline](https://github.com/SNDR08/private-magic-chests/tree/r5-auto-updates)
