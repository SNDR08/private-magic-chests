[Private Magic Chests](README.md) / R4 / Source review

# Review before deploying

R4 is a multiplayer alpha. Review the [mod](src), [AMP installer](server/install-amp.py) and [third-party runtime](https://github.com/frostdev-ops/kiln/releases/tag/v0.2.0-dev.33.8) independently. This is a maintainer review. No independent audit or live two-player certification is claimed.

## Processes and files

| Component | What the code does |
| --- | --- |
| [Linux AMP installer](server/install-amp.py) | Reads files and hashes in preflight mode. With `--install`, checks for matching running processes, backs up selected data, stages files inside the selected game folder and updates that instance's Wine override when required. |
| [Server mod](src/ChestMod.cs) | Runs inside the game through Kiln. Subscribes to game events, handles inventory actions and replaces default crafting stock for five Magic Chest types with player-specific crafting sources. |
| [Permissions](src/Server.cs) and [stations](src/Stations.cs) | Use the Kiln channel `ashborne:main` (protocol 4), player identity, proximity checks and persistent entity data. Owner and guest identifiers are sensitive. Protect saved data and logs. |
| [Windows setup](setup) | Checks whether the game is running. The play action asks Steam to launch Enshrouded. These executables belong on player PCs only. |

The AMP script's `stopped()` reads Linux `/proc` metadata for processes owned by the current account, checks names and working directories, and aborts on a match in the target instance. It cannot detect every process layout. Stop the target instance manually. The script contains no process termination, service restart or shell execution command. No process termination call was found in the R4 C# mod source.

The script writes backups under `~/PMC-backups` and installs to the selected instance's `enshrouded/2278520`. It can replace `GenericModule.kvp` to update `WINEDLLOVERRIDES`. It stages changes and attempts rollback on exceptions. Keep an independent backup for unexpected failures. The mod also changes inventory and world data through Kiln during play.

**Limits** — The loader runs in the game process with the host account's permissions. A fault or resource pressure can still disrupt gameplay or affect other workloads. Use a dedicated, unprivileged account, isolate the test instance and [verify it with two players](docs/SERVER.md#two-player-check). Never run the installer as root.

## Verify a download

Compare the ZIP's SHA-256 with [SHA256SUMS](SHA256SUMS) and the digest on the [R4 release](https://github.com/SNDR08/private-magic-chests/releases/tag/r4). In PowerShell, run the following in the download folder.

```powershell
Get-FileHash .\Private-Magic-Chests-R4-*.zip -Algorithm SHA256
```

On Linux, place the ZIP and SHA256SUMS in the same folder and run `sha256sum --ignore-missing -c SHA256SUMS`. Stop if any result differs. Matching hashes establish file identity only.

## Inspect the server package offline

Review [verify.py](server/verify.py) first. Use a checkout of **main** and Python 3.8+. From the repository root, supply the original outer archive. No installation, extraction, network access or game execution is required by the verifier.

```sh
python3 server/verify.py /path/to/Private-Magic-Chests-R4-Server.zip
```

The check compares the AMP script, manifest and 641 files in the inner server ZIP, including the same three files as the mod-only ZIP. It also checks the icon and mod metadata against the repository. Add `--kiln /path/to/kiln-runtime-0.2.0-dev.33.8.zip` to compare all 638 bundled third-party files with the [upstream release](https://github.com/frostdev-ops/kiln/releases/tag/v0.2.0-dev.33.8). Those files matched upstream during packaging review. That comparison does not audit Kiln's behavior.

The published `Ashborne.dll` has SHA-256 `52eba1973e4b6bc2585383b25cb2f3730dbb48eeac8cadfcc6ff8684b0f58dec`. Add `--dll /path/to/Ashborne.dll` to compare your own build. No independent byte-for-byte rebuild has been confirmed. Different compiler versions and build paths can change the result. Investigate differences before deployment.

## Build and test

The policy tests require only the .NET 10 SDK. The R4 test run recorded 838 checks. These cover rules in isolation.

```sh
dotnet run --project tests/PolicyTests.csproj -c Release
```

To compile the shared client and server mod, provide the matching Kiln 0.2.0-dev.33.8 API tree containing `lib/net10.0/Kiln.Api.dll` and `kiln/lib/Kiln.*.dll`. Review [the project references](src/Ashborne.csproj) before building.

```sh
dotnet build src/Ashborne.csproj -c Release -p:KilnApiRoot=/absolute/path/to/api -o out
```

For a controlled test, use only `Ashborne.dll`, `kiln.mod.json` and `mod-icon.png` from the output in `kiln/mods/ashborne` on both sides. Keep the same build across the group. Never mix manual and managed installs.

The [Windows packaging scripts](setup) show how the installers were built. Packaging needs the original runtime, legacy upgrade manifests, the original Hearthward R3 rollback DLL, Mono and .NET Framework 4.8 reference assemblies. Historical binaries are excluded from this source tree. They are unnecessary for building the mod or reviewing the server installer.

The original `r4` tag predates this source publication. Use the main branch to review R4. Only use the [release assets](https://github.com/SNDR08/private-magic-chests/releases/tag/r4) for a normal install.
