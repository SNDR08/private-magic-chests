<p align="center"><img src="docs/icon.png" width="92" alt="Private Magic Chests shield"></p>

<h1 align="center">Private Magic Chests (No More Communism)</h1>

<p align="center"><strong>Share a Flame Altar. Keep your own stash.</strong><br>
Choose who can open each Magic Chest, craft with its materials or add to its stacks in Enshrouded.</p>

<p align="center"><b>R5 · Smart Setup and automatic updates · Development preview</b><br>
<a href="updater/README.md">Updater and build guide</a> · <a href="server/install-amp.py">AMP script</a> · <a href="tests/UpdateTests.cs">Update tests</a> · <a href="SHA256SUMS">Preview checksums</a></p>

> [!WARNING]
> This branch is for review and isolated testing. The [public R4 downloads](https://github.com/SNDR08/private-magic-chests/releases/tag/r4) are unchanged. [R4 source and guides](https://github.com/SNDR08/private-magic-chests/tree/7d28e16ecc1f6dbb0f95e94783f451e8452ba653) remain available at the original commit.

## Downloads

Use the R5 preview packages supplied by the maintainer on a **copy** of your server. GitHub’s Code ZIP contains source files only. R5 targets Steam client **27410447**, dedicated server **27410843** and Kiln **0.2.0-dev.33.8**.

| Package | Use |
| --- | --- |
| R5 Smart Update | Optional small download for managed R4 only. Close the game first. The updater also offers a return to R4. |
| **R5 Smart Setup** | **Recommended for every player.** Detects a clean Steam folder, an existing matching Kiln installation or a previous managed client. |
| R5 Server | Manual host upgrade. Follow START-HIER.txt and keep a full backup. |

## Smart Setup for Windows

Close Enshrouded, back up your mods and settings, then extract **Private-Magic-Chests-R5-Smart-Setup.zip**. Run the setup inside it and choose **Install & Play** or **Update & Play**. Run **More options → Verify files** after installation if needed.

| Detected installation | What Setup does |
| --- | --- |
| Clean folder | Installs the bundled Kiln runtime, mod and update helper. |
| Existing Kiln 0.2.0-dev.33.8 | Checks the runtime files against the expected hashes. Preserves the existing loader, other mods, plug-ins and settings. Adds the mod, update helper and receipt. A custom kiln.json must have CLR enabled. |
| Official standalone R4 or R5 mod on matching Kiln | Recognizes the three original mod files and brings them under setup management. Removing the managed mod will remove those files. |
| Recognized managed installation | Checks existing files and updates only the mod and helper on compatible Kiln. |
| Conflicting loader, changed binaries or unknown files inside this mod | Stops before installing. Check the message with your mod manager or host. |

The full setup removes Kiln only when it recorded a clean installation, the runtime still matches and it detects no other dependent mods or plug-ins. Older installations without that record keep Kiln. Always use this Smart Setup to remove a shared installation. The original R5 preview installer lacks these safeguards.

Detection does not establish gameplay compatibility with every mod. Test storage and crafting mods together on a copy of the world. The server package and existing automatic update helper are unchanged.

Run `bash tests/smart-install.sh out` after building the preview for 23 extra checks against isolated temporary folders. The tests use the real installation payload and substitute only the game executable hash in a temporary test copy. Windows UI and actual mod combinations still need testing.

## Update & Restart

On joining a server that requires a newer compatible release, the client can offer **Update & Restart** or **Later**. Only approved signed mod files for that server version are eligible. No automatic server changes. Read the [update and recovery guide](updater/README.md) before testing.

R5 on both sides should show no prompt. The GitHub download and game restart still need a real test with a later compatible release. Windows programs are unsigned. This preview preserves R4 chest policies and save keys.

## Chest Access

Stand within **4 m** of a Magic Chest in your base and press **F8**. Check the name, choose **Make Private**, then select a friend under **Player Access**. Press **Esc** to cancel or close.

| Chest permissions | Private Quick Stack Station |
| :---: | :---: |
| ![Chest Access showing Open, Craft and Stack permissions for a named chest](docs/chest-access.png) | ![Private station with Auto Stack enabled and three eligible chests](docs/quick-stack.png) |

*R4 interface previews rendered offline. Fonts and backgrounds may differ in game.*

- **Open** lets a player take items and move them by hand.
- **Craft** lets a player use materials in recipes at the same base.
- **Stack** lets a player deposit matching items without taking any.

Claim several chests and set permissions separately. A **public station** fills public Magic Chests only. A **private station** fills its owner's private Magic Chests only, even when guests have access. [See station ranges and Auto Stack](docs/PLAYERS.md#quick-stack-stations).

## Review

[Shared mod source](src) · [Windows setup](setup) · [Update helper](updater) · [AMP installer](server/install-amp.py) · [Tests](tests)

The inherited [R4 review](REVIEW.md) and [player and server guides](docs) describe the R4 baseline. Use the [R5 guide](updater/README.md) for updated behavior. Keep saves, backups and complete logs private when reporting issues.

An independent community mod for Enshrouded, built with [Kiln](https://github.com/frostdev-ops/kiln).
