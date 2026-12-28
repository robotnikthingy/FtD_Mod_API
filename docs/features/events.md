# Events

Reference: [every event](../api/events.md#all-events), with its side, thread and event object.

Spigot-style events: subscribe to `Events.<Area>.<Event>` instead of writing Harmony patches.

```csharp
// Cancellable "...ing" events run before the game acts.
Events.Blocks.Placing.Subscribe("MyMod", e =>
{
    if (e.ItemName == "Rubber Block") e.Cancel();
});

// "...ed" events report what happened.
Events.Constructs.Spawned.Subscribe("MyMod", e => log.Info($"{e.Name} spawned"));
Events.Blocks.Destroyed.Subscribe("MyMod", e => kills++, EventPriority.Monitor);
Events.Ticks.EverySecond.Subscribe("MyMod", e => UpdateHud());
```

- **Pre and post:** "...ing" events (`Placing`, `Scrapping`, `Defeating`, ...) are raised before the game acts and can be
  cancelled with `e.Cancel()`; no matching "...ed" event follows. "...ed" events are raised after, or just before an
  object goes away while it can still be read (`Despawned`, `Removed`).
- **Priorities:** `EventPriority.Lowest` (-200), `Low`, `Normal` (0), `High`, `Highest` (200), `Monitor` (1000). Lower
  runs first, so `Highest` has the final say. `Monitor` handlers only watch: a cancel there is ignored.
- **Cancelled events:** by default a handler is skipped for an event an earlier handler cancelled. Pass
  `ignoreCancelled: false` to see them (the opposite of Spigot's default).
- **Side:** every event says where it is raised (`channel.Side`): **Host** (host or single player), **All** (every machine;
  clients spawn their own copies of craft and blocks), or **Local** (the local player's machine). Cancellable events
  are host-only, so a client can't veto the host.
- **Threads:** events run on the main thread (`channel.Thread == EventThread.Main`), except `Weapons.Firing` and
  `Projectiles.ShieldHit`, which must be answered immediately and run on whatever thread the game is on, usually a worker thread, and possibly several at the same time (`EventThread.Any`): keep
  those handlers fast, thread-safe, and away from Unity objects. Events whose game code runs on a worker thread but that
  can't be cancelled (`Weapons.Fired`) are queued to the main thread and arrive at most a frame later.
- **Cost:** the patch behind an event is applied the first time any mod subscribes, so unused events cost nothing and
  can't break on a game update. `FtdModApi_status.txt` lists every event, its side, its handler count and whether it
  is active.
- **Game objects:** events expose the game's objects (`MainConstruct`, `Block`, `Force`, ...) plus stable shortcuts
  (`Name`, `ItemName`, `Team`, ...). Prefer the shortcuts; the game's own members can change between versions.
- Don't keep event objects after your handler returns (tick events reuse one object).
- `Constructs.Despawned` gives a `Reason`: `Wiped` (destroyed, scrapped), `OutOfPlay` (back to the strategic map),
  `Deleted` (the force was deleted, e.g. "destroy all vehicles") or `DeadBlueprint` (campaign craft kept as a dead
  blueprint). `Pulled` is only raised for real out-of-play moves.
- `BuildMode.Entered` is raised once the game has picked the craft to build on (a moment after the key press), and
  not at all if there was nothing to build on.
- Handlers are fault-isolated like modifiers: one that throws 5 times is switched off.

| Area | Events |
|---|---|
| `Events.Constructs` | `Spawned`, `Despawned`, `Playing`/`Played`, `Pulling`/`Pulled`, `Scrapping`/`Scrapped`, `Defeating`, `TeamChanging`/`TeamChanged`, `SubconstructAdded`, `SubconstructRemoved` |
| `Events.Blocks` | `Placing`/`Placed`, `Removing`/`Removed`, `Destroyed`, `Repaired` |
| `Events.Weapons` | `Firing` (cancellable, any thread), `Fired` |
| `Events.Aps` | `ShellFired` |
| `Events.Cram` | `ShellFired`, `ProjectileReleased`, `Packed` |
| `Events.Missiles` | `Launched`, `Reloaded`, `Detonated` |
| `Events.Projectiles` | `Hit`, `Detonated`, `Damaged`, `ShieldHit` (any thread, can change the reflection) |
| `Events.Session` | `ModeChanging`, `ModeChanged`, `Saving`, `Saved`, `SaveFailed`, `Loaded`, `Paused`, `Unpaused`, `TimeScaleChanged`, `GameFinished`, `Quitting` |
| `Events.Players` | `Added`, `Removed`, `AvatarSpawned`, `AvatarDied`, `SeatEntering` (cancellable), `SeatEntered`, `SeatLeft`, `PrefabPlacing` (cancellable), `PrefabPlaced`, `ChatSending` (cancellable, editable), `ChatReceived` |
| `Events.Resources` | `Gaining` (cancellable, editable, any thread), `Gained`, `Dumping` (cancellable, editable, any thread), `Dumped`, `Harvested` (per craft per second), `Transferred` |
| `Events.Campaign` | `FleetCreated`, `FleetRemoved`, `FleetOrdered`, `FleetWaypointReached`, `TerritoryChanging` (cancellable, new owner settable), `TerritoryChanged`, `FactionEliminated`, `RelationsChanged`, `BattlePreparing`, `BattleStarted`, `BattleEnded`, `BattleCancelled`, `BlockadeStarted`, `BlockadeEnded`, `OffscreenBattleStarted`, `OffscreenBattleEnded`, `OffscreenForceKilled`, `DesignBuilding` (cancellable), `DesignBuilt`, `PlayerBuilding` (cancellable), `PlayerBuilt`, `VictoryAssessing` (result settable) |
| `Events.Ai` | `TargetSpotted`, `TargetLost`, `PrimaryTargetChanged`, `MovementChanged`, `FiringChanged`, `RoutineChanged` |
| `Events.Detection` | `ContactMade`, `IncomingProjectile` |
| `Events.Hacking` | `Latching` (cancellable), `Latched`, `Progressed` (once a second), `Broken`, `Capturing` (cancellable, editable), `Captured` |
| `Events.Walkers` | `FootPlanted`, `FootLifted`, `LostBalance`, `RegainedBalance` |
| `Events.Lua` | `ScriptError`, `Logged` |
| `Events.Input` | `KeyPressed`, `KeyReleased` (mod keybinds) |
| `Events.Ui` | `WindowOpening` (cancellable), `WindowOpened`, `WindowClosed`, `BlockInteracting` (cancellable), `BlockInteracted` |
| `Events.Ticks` | `Frame`, `PhysicsStep`, `EveryQuarterSecond`, `EveryHalfSecond`, `EverySecond`, `EveryTwoSeconds`, `EveryFourSeconds`, `EveryFiveSeconds`, `EveryMinute` |
| `Events.BuildMode` | `Entered`, `Exited` |

## Mod save data

Each mod can keep one string (JSON, CSV, anything) per campaign or adventure save:

```csharp
Events.Session.Saving.Subscribe("MyMod", e => e.Write("MyMod", JsonConvert.SerializeObject(state)));
Events.Session.Loaded.Subscribe("MyMod", e => state = Parse(e.Read("MyMod")));
```

It is written to `FtdModApi.moddata.json` in the save's folder when the game saves, read back before that save's world
loads (so `ModSaveData.Get` works while its craft spawn), and cleared when the game changes mode. When a save fails, the slot
keeps its old save and its old mod data, and `SaveFailed` is raised instead of `Saved`. The previous version of the file is kept
beside it as `FtdModApi.moddata.json_backup`. The game's own
`GamePlugin.OnSave` is never called by FtD, so this is the way to store per-save data.
