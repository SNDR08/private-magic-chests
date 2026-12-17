<p align="center"><img src="docs/icon.png" width="92" alt="Private Magic Chests shield"></p>

<h1 align="center">Private Magic Chests (No More Communism)</h1>

<p align="center"><strong>Share a Flame Altar. Keep your own stash.</strong><br>
Choose who can open each Magic Chest, craft with its materials or add to its stacks in Enshrouded.</p>

<p align="center"><b>R5 · Automatic updates · Development preview</b><br>
<a href="updater/README.md">Updater and build guide</a> · <a href="server/install-amp.py">AMP script</a> · <a href="tests/UpdateTests.cs">Update tests</a> · <a href="SHA256SUMS">Preview checksums</a></p>

> [!WARNING]
> This branch is for review and isolated testing. The [public R4 downloads](https://github.com/SNDR08/private-magic-chests/releases/tag/r4) are unchanged. [R4 source and guides](https://github.com/SNDR08/private-magic-chests/tree/7d28e16ecc1f6dbb0f95e94783f451e8452ba653) remain available at the original commit.

## Downloads

Use the R5 preview packages supplied by the maintainer on a **copy** of your server. GitHub’s Code ZIP contains source files only. R5 targets Steam client **27410447**, dedicated server **27410843** and Kiln **0.2.0-dev.33.8**.

| Package | Use |
| --- | --- |
| R5 Update | One-time manual upgrade from managed R4. Close the game first. The updater also offers a return to R4. |
| R5 Setup | First install for Windows x64. Includes Kiln and the update helper. |
| R5 Server | Manual host upgrade. Follow START-HIER.txt and keep a full backup. |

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
