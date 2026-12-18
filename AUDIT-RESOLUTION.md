# R5.1 audit response

Review candidate based on R5 commit 5f7fd51c0f8ea9bcb4dcb16092b0108f7c17942b. Finding numbers refer to the R4 logic audit of 7d28e16. No live multiplayer certification. The highest priority checks remain open for the host.

| ID | Change in this branch | Remaining validation |
| --- | --- | --- |
| 1 | [Safety](src/Safety.cs) and [guards](src/ChestMod.cs) quarantine recognized new props, check active handles and revisions, gate interaction, loot, upgrade, transfer and both slot owners. Reconcile each pre-tick before READY. | Entity join is a post-creation notification. Verify the first worker step, break protection and save attachment timing during reload. A missing attachment indistinguishable from a public chest cannot be recovered by this mod. |
| 2 | Rebuild desired links every pre-tick and recheck at cancellable player craft events. Require the current base and permission. Enable fills and building only with Kiln support. | Partial mitigation. Kiln accepts linked stock across bases. No atomic base/revision callback at worker payment. Test leaving the base in the same step, station fills and hammer payments. A strict guarantee needs engine or Kiln support. |
| 3 | [Interaction](src/Interaction.cs) cancels offered station use before processing, removes the post-event second transfer and relies on registry exclusion of all five Magic Chest types from base stock. Verify area deposits are off. | No-offer events have no managed pre-cancel here. Use Stack Now when no interaction is offered. Verify native destinations, ordinary non-mod storage and duplicate counts. |
| 4 | Require items.transfer, live availability, supported and installed hooks as well as gameplay protection. Subscribe to transfer events to activate hooks. | Hook installation does not certify every native handler. Inspect Kiln logs and simulate missing capability. |
| 5 | Reserve the user, station and chest until a submitted task settles. Reject conflicting policy changes. Revalidate each queued destination, stop subsequent moves on logout and check UI deadlines before waiting. | Accepted Kiln transactions can finish after logout. No rollback is promised. A permanently unresolved task keeps its reservation even after timeout. Reconcile inventories before a controlled restart. |
| 6 | [Server](src/Server.cs) distinguishes a completed policy write followed by refresh failure. Drop links on fault. | Exercise storage errors, rollback and lost network replies. Saved means accepted by the world API, pending normal disk save. |
| 7 | Compare a server-side snapshot of sorted Kiln inventory slots even when slot counts match. | Swap items or gear without changing occupied slot count and verify reconfirmation. No atomic compare-and-set with the native inventory. |
| 8 | [Station](src/Stations.cs) requires an observed exit and re-entry. Toggling on never starts a move. | Verify login, reload, toggle and two adjacent stations. |
| 9 | Completion responses use a toast after navigation or closing. | Check late responses, lost connections and ordering. |
| 10 | Session labels distinguish identically named guests across online and offline rows without sending Steam IDs. | Check with identical display names. Session numbers reset on restart. |

## Policy and integration tests

- Use two distinct Steam accounts on a disposable base. Record backpack, machine and chest counts before and after each attempt. Swap roles, reconnect and restart. Test at startup and after unloading and reloading the base.
- Public access requires inventory permission. On a private chest, Open includes manual movement and Move All. Native refill requires Open and Stack. A Stack-only guest uses the mod menu. Test backpack, equipment and action bar transfers in both directions. No unauthorized move or consumption is acceptable.
- Give only Craft, then revoke while crafting. Try an adjacent base, no base, station +1 and +10, construction, manual crafting and a recipe whose ingredients exist only in the private chest. Craft includes supported fills and building. Other optional Kiln sources remain off.
- Mix public and private chests at 4 m and at the station radius. Public stations select public chests. Private stations select only the owner's private chests. Verify Auto Stack at 3.5 m out and 2.5 m in. Interrupt a batch by disconnecting and changing rights.
- Disable transfer support in an isolated fixture. Expect no READY state. During degraded operation player crafting can be blocked. Profile tick times at normal and large base sizes because reconciliation runs more frequently.

## Automated scope

Run [review.sh](review.sh) on the specified SDK. Policy tests cover pure rules, stability tests use Kiln value types and in-memory state, update tests use local fixtures. These tests do not simulate the game worker, live server hooks, installer execution or two simultaneous clients. No server or client process is stopped by the review script.

[Kiln crafting contract](https://github.com/frostdev-ops/kiln/blob/v0.2.0-dev.33.8/managed/services/Kiln.Blocks/World/Stations/CraftingSources.cs) · [Native protection](https://github.com/frostdev-ops/kiln/blob/v0.2.0-dev.33.8/docs/kiln/services/gameplay.md)

Local review run with SDK 10.0.100 passed 838 policy checks, 28 stability checks and 28 update checks. The release build reported zero warnings and zero errors.
