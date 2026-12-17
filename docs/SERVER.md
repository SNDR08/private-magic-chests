[Private Magic Chests](../README.md) / R4 / Dedicated server

# Server installation

**Target** · Steam dedicated server `27410843` · Kiln `0.2.0-dev.33.8` · R4 on every [Windows client](PLAYERS.md)

[Download the server package](https://github.com/SNDR08/private-magic-chests/releases/download/r4/Private-Magic-Chests-R4-Server.zip) and [verify it](../REVIEW.md). Extract the outer ZIP outside the active game directory. Choose **one** route below. The package also contains Dutch instructions in `START-HIER.txt`.

Schedule downtime for the target instance. Start on a copy. Back up the entire world, server configuration, mod folders, `kiln/data` and Wine settings together. Keep backups private and outside the game folder. Confirm you can restore them.

## File manager or Windows

1. Have everyone disconnect and stop the target game server. Open the directory containing `enshrouded_server.exe`. In AMP this is often `enshrouded/2278520`.
2. **Clean server** — Extract the inner `Server.zip` here. Check that `dinput8.dll` and `kiln/` sit directly beside the executable.
3. **Existing matching Kiln** — Instead of step 2, move any old `kiln/mods/ashborne` outside the game folder. Extract only `Mod-only.zip` in the same game root. Preserve `kiln/data`. Never overwrite another loader or combine two loaders.
4. **Linux with Wine only** — Include `dinput8=n,b` in `WINEDLLOVERRIDES`. Preserve existing overrides and separate entries with a semicolon. In AMP, stop the entire target instance and back up `GenericModule.kvp` before editing `App.EnvironmentVariables`. Ask the host if this setting is managed for you.
5. Start the server and [check the logs](#check-the-logs).

## Linux AMP with shell access

Use Python 3.8+ as the AMP account without sudo. Run these commands from the extracted release directory, with both inner archives intact. Substitute the instance name under `~/.ampdata/instances`.

Run a read-only preflight first.

```sh
python3 install-amp.py "INSTANCE_NAME"
```

If it reports conflicts, review the [script](../server/install-amp.py) and the existing setup. Do not remove unrelated mods to force installation. The script expects the default save path.

After a successful check, **stop the entire target AMP instance yourself**, including its game server. Only then run the installation.

```sh
python3 install-amp.py "INSTANCE_NAME" --install
```

The installer backs up selected data under `~/PMC-backups`, stages files and updates this instance's Wine configuration if needed. Review the [scope and limitations](../REVIEW.md#processes-and-files). Start the instance and game through AMP.

## Check the logs

- `kiln/logs/mods.txt` should show `ashborne`, `[loaded]` and `faults 0`.
- Look for `Private Magic Chests (No More Communism) r4` in `kiln/logs/kiln.log`, then `stock=5/5`, `saved=True` and `READY`. A dedicated server normally reports `F8=False`.
- Missing logs, faults or **safe idle** mean you should pause testing. Check the game build, folder layout and Wine configuration before trusting permissions.

## Two-player check

Use two Steam accounts, inexpensive materials and a disposable copy of your world.

- [ ] A claims two named chests. B cannot open either. Leave a third chest public.
- [ ] A grants B **Open**, **Craft** and **Stack** one at a time on the first chest. Test each action and revoke it. Confirm the second chest stays private.
- [ ] Seed matching stacks. Check that a public station fills only the public chest. After A claims the station, verify that B cannot use it and only A's private chests receive items.
- [ ] Test Auto Stack, compare item counts and reconnect. Verify names, ownership and permissions after a restart. Swap roles and repeat.
- [ ] Check the host's other services, resource use and logs before rollout.

## Rollback

Stop the target instance. Save the current world and Kiln data together. Move newly installed files aside and restore the matching pre-install backup, including Wine settings. For a mod-only change, restore the previous mod folder. Check the logs and inventory after restart. An old world backup can undo later progress. Chest restrictions require the mod to be active.
