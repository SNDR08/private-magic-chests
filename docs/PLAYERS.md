[Private Magic Chests](../README.md) / R4 / Players

# Playing with friends

Ask your host to install R4 first. You need Steam for Windows x64, client build `27410447` and Kiln `0.2.0-dev.33.8`. Enshwick is unnecessary.

## Install on Windows

1. Close Enshrouded. Back up your saves, mods and settings. If you have other mods, read [Existing mods](#existing-mods) first.
2. [Download the right package](../README.md#downloads), [check its hash](../REVIEW.md#verify-a-download) and extract the ZIP. Leave Windows security protections enabled.
3. For a first installation, run `Private-Magic-Chests-Setup.exe`. Check the game folder, then choose **Install & Play**. Use **Change** to select the location of `enshrouded.exe` if needed. For a managed Ashborne V4 or Hearthward R1–R3 installation, use `Private-Magic-Chests-Update.exe` and **Update & Play**.
4. Join the R4 server. Press **F8** next to a Magic Chest. A chest number and permissions confirm a server response.

<p align="center"><img src="setup.png" width="560" alt="R4 installer preview showing the detected Steam folder and Install &amp; Play"></p>

## Existing mods

- A separate loader may already use `dinput8.dll`. Keep it intact. If setup reports a conflict or changed files, stop and check with your host. Installer checks cannot establish compatibility with every mod.
- For a **manually managed** installation of the exact Kiln version above, extract the [server package](../README.md#downloads) outside the game folder. Back up any existing `kiln/mods/ashborne` outside the game. Extract **only** the inner `Mod-only.zip` beside `enshrouded.exe`. The same three mod files run on both sides. Do not mix this method with managed setup.
- Test other storage, crafting and inventory mods on a copy first. Keep a single copy of `ashborne`.

## Manage chests

The menu prioritizes the object you used in the last ten seconds. **Find Nearest** selects the closest object. Cycle to another with **Next**. After renaming a chest in the game, choose **Refresh**. Players without Open access cannot see its custom name here.

Use **Make Private** on each chest. You need building and inventory rights. **Confirm Private** keeps existing contents in place. Any eligible builder can claim a filled public chest, so agree on shared supplies with your group first.

Choose a player and toggle **Open**, **Craft** or **Stack** separately. Wait for the server to confirm each change. Refresh after someone joins. **Revoke Access** also works for saved offline players. Before upgrading or dismantling a chest, choose **Share Chest** and confirm **Make Public**. This clears individual permissions.

## Quick Stack Stations

| Setting | Eligible destinations in this base |
| --- | --- |
| Public station | Public Magic Chests only |
| Private station | The station owner's private Magic Chests only. Guest permissions do not extend this route. |

The **4 m** limit is for opening the menu. Small stations reach **16 m** and large stations reach **24 m** from the station. A matching stack with free space must already exist. Try leaving one piece of wood in the chest and carrying two more. Use the station normally or choose **Stack Now**. Check your backpack if a transfer gets interrupted.

For **Auto Stack**, claim the station and enable the option. Within **2.5 m** this triggers a deposit immediately. Walk at least **3.5 m** away and return within **2.5 m** to trigger another. Release the station before dismantling it. Releasing disables Auto Stack and preserves chest permissions.

## Troubleshooting and removal

- **No menu** — Press **Insert** to check Kiln and your key binding. Try **More options → Verify files** for a managed installation.
- **No reply** — Ask the host to [check server readiness](SERVER.md#check-the-logs) and confirm both sides use R4.
- **Remove a managed install** — Close the game and use **More options → Uninstall** in the full setup. This also removes the bundled loader. Check whether any other mods rely on it first.
- **Undo a client update** — The updater can restore Hearthward R3 on your PC. Coordinate this with the host. It does not roll back the server.
