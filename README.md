<p align="center"><img src="docs/icon.png" width="92" alt="Private Magic Chests shield"></p>

<h1 align="center">Private Magic Chests (No More Communism)</h1>

<p align="center"><strong>Share a Flame Altar. Keep your own stash.</strong><br>
Choose who can open each Magic Chest, craft with its materials or add to its stacks in Enshrouded.</p>

<p align="center"><a href="https://github.com/SNDR08/private-magic-chests/releases/tag/r4"><b>R4 · Multiplayer alpha</b></a> &nbsp; · &nbsp; <a href="docs/PLAYERS.md">Player guide</a> &nbsp; · &nbsp; <a href="docs/SERVER.md">Server guide</a> &nbsp; · &nbsp; <a href="REVIEW.md">Review the code</a></p>

## Downloads

Use **R4 on the dedicated server and every player's PC**. Choose one package per installation.

| Download | Who needs it? |
| --- | --- |
| [**Windows setup** · 91.4 MiB](https://github.com/SNDR08/private-magic-chests/releases/download/r4/Private-Magic-Chests-R4-Setup.zip) | New players on Steam for Windows x64. Includes Kiln. |
| [**Client update** · 407 KiB](https://github.com/SNDR08/private-magic-chests/releases/download/r4/Private-Magic-Chests-R4-Update.zip) | Players who used the Ashborne V4 or Hearthward R1–R3 installer. |
| [**Dedicated server** · 91.2 MiB](https://github.com/SNDR08/private-magic-chests/releases/download/r4/Private-Magic-Chests-R4-Server.zip) | Server admins using Windows or AMP with Wine. Includes a mod-only option. |

**Already running other mods?** [Check your loader first](docs/PLAYERS.md#existing-mods). The installers are unsigned. [Verify the downloads](REVIEW.md#verify-a-download) before running them. GitHub’s **Code → Download ZIP** gives you the repository files. Use the links above to install.

> [!IMPORTANT]
> R4 targets Steam client **27410447**, dedicated server **27410843** and [Kiln 0.2.0-dev.33.8](https://github.com/frostdev-ops/kiln/releases/tag/v0.2.0-dev.33.8). Back up your world and [test with two players](docs/SERVER.md#two-player-check) before trusting it with valuable items. Live multiplayer validation is still pending.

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

## For server admins and reviewers

[Mod source](src) · [AMP installer](server/install-amp.py) · [Windows setup source](setup) · [Policy tests](tests) · [Checksums](SHA256SUMS) · [Build and review notes](REVIEW.md)

R4 introduces the current name and Windows setup design. It retains Hearthward R3's game rules, saved permissions and internal mod ID `ashborne`. The original [R4 release](https://github.com/SNDR08/private-magic-chests/releases/tag/r4) predates the source upload. Use **main** to inspect the code.

## Feedback

[Report a bug](https://github.com/SNDR08/private-magic-chests/issues/new) with your game builds, Kiln version, other mods, steps to reproduce and what happened. Remove player IDs, server addresses and secrets. Keep saves, backups and full server logs private.

An independent community mod for Enshrouded, built with [Kiln](https://github.com/frostdev-ops/kiln). Kiln and its dependencies retain their own licenses and notices.
