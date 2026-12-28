<!-- Written by RunApiDocs.ps1 from the XML comments in FtdModApi/. Edit the comments, not this file. -->

# Events

Every event, and the object each one gives your handler.

[All pages](README.md)

## All events

Subscribe with `Events.<Area>.<Event>.Subscribe("MyMod", e => ...)`.

- **Side** says which machines raise it: `Host`, `All`, or `Local` (the player who did it).
- **Thread** `Any` means your handler can run on a worker thread, several at once. `Main` is always the main thread.
- **Cancel** `yes` means `e.Cancel()` stops the action.

### Events.Ai

AI mainframes: targets spotted and lost, the primary target changing, and the mainframe's movement mode, firing mode, behaviour and manoeuvre being changed. A craft with several mainframes raises these once per mainframe.

| Event | Gives you | Side | Thread | Cancel | When |
|---|---|---|---|---|---|
| `TargetSpotted` | [`AiTargetEvent`](events.md#aitargetevent) | Host | Main |  | An AI mainframe started tracking a new target (a craft, or a missile when it targets missiles). Only targets the mainframe would attack count, so not wrecks it ignores. Raised the first time it sees it, and again after `Ai.TargetLost` if it is seen again. Host. |
| `TargetLost` | [`AiTargetEvent`](events.md#aitargetevent) | Host | Main |  | An AI mainframe dropped a target: destroyed (`AiTargetEvent.Destroyed`, raised at once), no longer attackable (a wreck, or captured), or out of sight (the game keeps its track for about 14 seconds after the last sensor reading). The last two are raised 2 seconds later, and not at all if the mainframe picks it up again in that time. Not raised when the mainframe itself is destroyed or removed (its targets are simply dropped), so watch `Constructs.Despawned` too if you keep a list. Host. |
| `PrimaryTargetChanged` | [`AiPrimaryTargetEvent`](events.md#aiprimarytargetevent) | Host | Main |  | An AI mainframe picked a different primary target (or lost its last one). Host. |
| `MovementChanged` | [`AiMovementChangedEvent`](events.md#aimovementchangedevent) | All | Main |  | A mainframe's movement mode changed (Off, Manual/patrol, Automatic, Fleet): from its menu, the map, fleet orders, breadboards or the game. Checked once a frame while the craft is in play; the settings a craft spawns with are not reported. All machines. |
| `FiringChanged` | [`AiFiringChangedEvent`](events.md#aifiringchangedevent) | All | Main |  | A mainframe's firing mode changed (On/Off). Same rules as `Ai.MovementChanged`. All machines. |
| `RoutineChanged` | [`AiRoutineChangedEvent`](events.md#airoutinechangedevent) | All | Main |  | A mainframe's selected behaviour or manoeuvre changed: another one was picked, the selected one was deleted (`AiRoutineChangedEvent.NewName` is null), or one was added and selected. Same rules as `Ai.MovementChanged`. All machines. |

### Events.Aps

Advanced cannon (APS) events.

| Event | Gives you | Side | Thread | Cancel | When |
|---|---|---|---|---|---|
| `ShellFired` | [`ApsShellFiredEvent`](events.md#apsshellfiredevent) | Host | Main |  | An APS gun fired a shell; the projectile now exists. Main thread. Host. |

### Events.Blocks

Blocks placed, removed, destroyed and repaired.

| Event | Gives you | Side | Thread | Cancel | When |
|---|---|---|---|---|---|
| `Placing` | [`BlockPlacingEvent`](events.md#blockplacingevent) | Host | Main | yes | A player (or a game action on their behalf: mirror, fill, replace, armour refit, the gait driver's "Add legs") is about to place a block, turret, spin block or saved sub-object. Raised before the game's own checks, so the game can still refuse it (doesn't fit, can't afford). With the build mirror on, each mirrored copy is an event of its own; `BlockPlacingEvent.Construct` can then be the turret on the other side. For a replacement or refit it is raised before anything is removed, so cancelling keeps the old block. Not raised for blocks that undo puts back. In multiplayer the host can't tell a prefab another player pastes from an undo, so its blocks aren't asked about either; use `Content.PreventPaste` to keep blocks out of prefabs. Cancellable. Host. |
| `Placed` | [`BlockPlacedEvent`](events.md#blockplacedevent) | All | Main |  | A new block was placed on a craft (player building, prefab, tutorial). Not raised for blocks created while a craft spawns from its blueprint: use `Constructs.Spawned` for those. All machines. |
| `Removing` | [`BlockRemovingEvent`](events.md#blockremovingevent) | Host | Main | yes | A player is about to remove a block (or a whole turret). Erasing an area or refitting armour raises it once per block; cancelling keeps that block. Cancellable. Host. |
| `Removed` | [`BlockRemovedEvent`](events.md#blockremovedevent) | All | Main |  | A block is being removed from a craft's design: by a player, by separation into debris, or by other game code. Raised just before, while the block can still be read. All machines. |
| `Destroyed` | [`BlockDestroyedEvent`](events.md#blockdestroyedevent) | Host | Main |  | A block's health reached zero from damage and it was destroyed (it stays in the design for repair). Host. |
| `Repaired` | [`BlockRepairedEvent`](events.md#blockrepairedevent) | All | Main |  | A destroyed block was repaired back to life (repair bots, tentacles, the repair tool, instant repair). All machines. |

### Events.BuildMode

The local player entering and leaving build mode.

| Event | Gives you | Side | Thread | Cancel | When |
|---|---|---|---|---|---|
| `Entered` | [`BuildModeEvent`](events.md#buildmodeevent) | Local | Main |  | The local player entered build mode (raised once the craft being built on is known). Local. |
| `Exited` | [`BuildModeEvent`](events.md#buildmodeevent) | Local | Main |  | The local player left build mode. Local. |

### Events.Campaign

The campaign: fleets, territory, diplomacy, battles (yours and AI-vs-AI), blockades, and AI shipyards. These only happen in campaign games (and some in adventure).

| Event | Gives you | Side | Thread | Cancel | When |
|---|---|---|---|---|---|
| `FleetCreated` | [`FleetEvent`](events.md#fleetevent) | All | Main |  | A fleet was created (new, split off, built by the AI, or loaded with a save). All machines. |
| `FleetRemoved` | [`FleetEvent`](events.md#fleetevent) | All | Main |  | A fleet is being removed (emptied, merged, destroyed). Raised while it can still be read. All machines. |
| `TerritoryChanging` | [`TerritoryChangingEvent`](events.md#territorychangingevent) | Host | Main | yes | A map square is about to change owner (captured, made neutral because it was cut off from its faction's HQ, or its faction was eliminated). `SetNewOwner` gives it to another faction; cancelling keeps the current owner. A cancelled capture resets that square's capture countdown (the fleet has to capture it again); a cancelled cut-off or elimination change is tried again at the next 5-second check while the reason remains. Host. |
| `TerritoryChanged` | [`TerritoryChangedEvent`](events.md#territorychangedevent) | All | Main |  | A map square changed owner. All machines. |
| `FactionEliminated` | [`FactionEliminatedEvent`](events.md#factioneliminatedevent) | Host | Main |  | A faction lost its last HQ and is being eliminated: its squares are about to become neutral and its fleets deleted. Host. |
| `RelationsChanged` | [`RelationsChangedEvent`](events.md#relationschangedevent) | All | Main |  | The relationship between two factions changed (-100..100; below 0 is war, above 50 allied). Changes from diplomacy, bribes, insults, friendly fire and land grabs, including the knock-on changes to other factions' opinions. Flags say when this started or ended a war or an alliance. All machines. |
| `BattlePreparing` | [`BattlePreparingEvent`](events.md#battlepreparingevent) | All | Main |  | A battle's setup phase began (all craft taken out of play; forces are being chosen). All machines. |
| `BattleStarted` | [`BattleStartedEvent`](events.md#battlestartedevent) | All | Main |  | A battle began (setup finished). All machines. |
| `BattleEnded` | [`BattleEndedEvent`](events.md#battleendedevent) | All | Main |  | A battle ended (merits awarded, retreats and resets applied). All machines. |
| `BattleCancelled` | [`BattleCancelledEvent`](events.md#battlecancelledevent) | All | Main |  | A battle was cancelled during setup. All machines. |
| `BlockadeStarted` | [`BlockadeEvent`](events.md#blockadeevent) | All | Main |  | A fleet became blockaded: an enemy fleet came close enough to stop it (checked every 5 seconds on the map; not reported during a battle's setup phase). All machines. |
| `BlockadeEnded` | [`BlockadeEvent`](events.md#blockadeevent) | All | Main |  | A fleet is no longer blockaded (the enemy left or was destroyed). All machines. |
| `OffscreenBattleStarted` | [`OffscreenBattleEvent`](events.md#offscreenbattleevent) | Host | Main |  | Two AI fleets started fighting off screen (simulated, not in play). Host. |
| `OffscreenBattleEnded` | [`OffscreenBattleEvent`](events.md#offscreenbattleevent) | Host | Main |  | An off-screen battle ended; `Fleets` are the fleets still in it (the winners). Host. |
| `OffscreenForceKilled` | [`OffscreenForceKilledEvent`](events.md#offscreenforcekilledevent) | Host | Main |  | A craft was destroyed in an off-screen battle (its materials are left as a dump). Host. |
| `DesignBuilding` | [`DesignBuildingEvent`](events.md#designbuildingevent) | Host | Main | yes | An AI faction is about to build a design: at one of its shipyards, or where it will stand for outposts and defence platforms (`DesignBuildingEvent.BuiltOnSite`). Cancelling stops this build; the AI may choose it again later. `Campaign.DesignBuilt` does not always follow. The player's own builds are not reported here: see `Campaign.PlayerBuilding`. Host. |
| `DesignBuilt` | [`DesignBuiltEvent`](events.md#designbuiltevent) | Host | Main |  | An AI faction built a design: `Fleet` is the new fleet. Host. |
| `FleetOrdered` | [`FleetOrderedEvent`](events.md#fleetorderedevent) | All | Main |  | A fleet was given a move order on the map: to a position, or to follow another fleet. From the player, the AI factions (`FleetOrderedEvent.ByAi`), or restored when a save loads. The "stay here" order every new fleet starts with is not reported. All machines. |
| `FleetWaypointReached` | [`FleetWaypointEvent`](events.md#fleetwaypointevent) | Host | Main |  | A fleet moving on the map reached one of its waypoints (and moves on to the next, if it has one). The "stay here" order every new fleet starts with is not reported. Host. |
| `PlayerBuilding` | [`PlayerBuildingEvent`](events.md#playerbuildingevent) | Host | Main | yes | A player picked a design in the map's Build window and is about to place it beside one of their craft (it arrives as a dead blueprint that is then repaired). Cancel to refuse, and set `PlayerBuildingEvent.Reason` to tell the player why. The AI's builds raise `Campaign.DesignBuilding` instead. Host. |
| `PlayerBuilt` | [`PlayerBuiltEvent`](events.md#playerbuiltevent) | All | Main |  | A player placed a design from the map's Build window. All machines. |
| `VictoryAssessing` | [`VictoryAssessingEvent`](events.md#victoryassessingevent) | Host | Main | yes | The game just checked whether anyone has won or lost (every 4 seconds, in any scenario that can end). `VictoryAssessingEvent.Result` is what it found, or null to play on. Call `VictoryAssessingEvent.EndGame` for a victory rule of your own, or cancel to play on (it is asked again 4 seconds later). Keep your rule's state with `ModSaveData`. Host. |

### Events.Constructs

Craft (construct) lifecycle: spawned, removed, in/out of play, scrapped, defeated, captured, turrets.

| Event | Gives you | Side | Thread | Cancel | When |
|---|---|---|---|---|---|
| `Spawned` | [`ConstructSpawnedEvent`](events.md#constructspawnedevent) | All | Main |  | A craft appeared in the world: spawned in the designer, put into play in a campaign, spawned from a blueprint or prefab, split off by a separator, or a drone. Raised once it is fully set up. All machines. |
| `Despawned` | [`ConstructDespawnedEvent`](events.md#constructdespawnedevent) | All | Main |  | A craft is being removed from the world (wiped, destroyed after scrapping, or taken out of play). Raised just before removal, while the craft can still be read. All machines. |
| `Playing` | [`ConstructPlayingEvent`](events.md#constructplayingevent) | Host | Main | yes | A campaign force is about to be put into play (spawned as a real craft). Cancellable. Host. |
| `Played` | [`ConstructPlayedEvent`](events.md#constructplayedevent) | All | Main |  | A campaign force was put into play; `Construct` is the new craft. All machines. |
| `Pulling` | [`ConstructPullingEvent`](events.md#constructpullingevent) | Host | Main | yes | A craft is about to be taken out of play (back to the strategic map). Cancellable. Host. |
| `Pulled` | [`ConstructPulledEvent`](events.md#constructpulledevent) | All | Main |  | A craft is being taken out of play; raised just before it is converted back to a blueprint. Not raised when the force is being deleted or turned into a dead blueprint (see `Constructs.Despawned`'s reason). All machines. |
| `Scrapping` | [`ConstructScrappingEvent`](events.md#constructscrappingevent) | Host | Main | yes | A craft is about to be scrapped (for any reason, including auto-scrap). Cancellable. Host. |
| `Scrapped` | [`ConstructScrappedEvent`](events.md#constructscrappedevent) | All | Main |  | A craft started scrapping. All machines. |
| `Defeating` | [`ConstructDefeatingEvent`](events.md#constructdefeatingevent) | Host | Main | yes | The game's clean-up rules decided a craft is defeated (AI dead, sunk, too damaged, out of control, ...) and its countdown ran out; it is about to be scrapped. Not raised while the craft is being hacked (the game waits). Cancellable: cancelling resets the countdown. Host. |
| `TeamChanging` | [`ConstructTeamChangingEvent`](events.md#constructteamchangingevent) | Host | Main | yes | A force is about to change team: boarded, hacked (`ConstructTeamChangingEvent.IsHack`) or handed over. Cancelling a hack ends it and the craft keeps its materials. Cancellable. Host. |
| `TeamChanged` | [`ConstructTeamChangedEvent`](events.md#constructteamchangedevent) | All | Main |  | A force changed team. All machines. |
| `SubconstructAdded` | [`SubconstructAddedEvent`](events.md#subconstructaddedevent) | All | Main |  | A turret, spin block, ball joint, piston or other subconstruct was added: placed by a player (`IsNewPlacement`) or created while a craft spawns from its blueprint. All machines. |
| `SubconstructRemoved` | [`SubconstructRemovedEvent`](events.md#subconstructremovedevent) | All | Main |  | A subconstruct is being removed (removed by a player, or its craft is removed). Raised just before. All machines. |

### Events.Cram

CRAM cannon events.

| Event | Gives you | Side | Thread | Cancel | When |
|---|---|---|---|---|---|
| `ShellFired` | [`CramShellFiredEvent`](events.md#cramshellfiredevent) | Host | Main |  | A CRAM cannon fired. Raised once per shot, also when the shot is many projectiles (shotgun barrel, bomb chute): see `CramShellFiredEvent.Projectiles`, and `Cram.ProjectileReleased` for bomblets that leave the chute later. Main thread. Host. |
| `ProjectileReleased` | [`CramProjectileEvent`](events.md#cramprojectileevent) | Host | Main |  | One projectile left a CRAM cannon: the shell, or each shotgun projectile and bomblet (up to 32 per shot, bomblets over several seconds if the player set a release interval). Main thread. Host. |
| `Packed` | [`CramPackedEvent`](events.md#crampackedevent) | Host | Main |  | A CRAM cannon finished packing a full shell (it can fire at full strength now). Main thread. Host. |

### Events.Detection

A craft's sensors: first contact with another craft (needs an AI mainframe, which runs the sensors), and incoming missiles and shells (missile warner blocks work without a mainframe; other detection blocks need one).

| Event | Gives you | Side | Thread | Cancel | When |
|---|---|---|---|---|---|
| `ContactMade` | [`ContactEvent`](events.md#contactevent) | Host | Main |  | A craft's sensors detected another craft for the first time (this craft had no track on it yet). Raised once per pair of craft until the target is destroyed. Includes friendly craft its sensors pick up. If a game screen (fleet or sensor UI) created the track first, no event is raised for that pair. Needs an AI mainframe on the craft, and is not raised when automatic detection accuracy is set to 100%, because the game then skips the sensors. Not raised again when a craft changes side (captured or hacked). Host. |
| `IncomingProjectile` | [`IncomingProjectileEvent`](events.md#incomingprojectileevent) | Host | Main |  | A craft's missile warners or detection blocks spotted an incoming missile, CRAM shell or APS shell (the first sighting; the same projectile is reported again only if it is spotted afresh at least 5 seconds after the last report). Host. |

### Events.Hacking

Hacking cables (game 4.4.4): a medium missile with a Hacking cable head latches onto an enemy craft and captures it if the cable holds long enough. To change how strong or fast hacking is, see `HackingApi`.

| Event | Gives you | Side | Thread | Cancel | When |
|---|---|---|---|---|---|
| `Latching` | [`HackLatchingEvent`](events.md#hacklatchingevent) | Host | Main | yes | A hacking cable hit an enemy craft and is about to latch on. Cancel to make the craft immune. In multiplayer the other players can still see the refused cable attached for a while; it does nothing. Host. |
| `Latched` | [`HackLatchedEvent`](events.md#hacklatchedevent) | Host | Main |  | A hacking cable latched onto a craft; the hack starts. Host. |
| `Progressed` | [`HackProgressEvent`](events.md#hackprogressevent) | Host | Main |  | A hack in progress, once a second for each: how far it is, how strong both sides are, whether it is held up. Host. |
| `Broken` | [`HackBrokenEvent`](events.md#hackbrokenevent) | Host | Main |  | A hack ended without a capture: the cable snapped, the launcher or a craft was destroyed, or a side changed. Not raised when the game changes mode (hacks are dropped; they aren't saved either). Host. |
| `Capturing` | [`HackCapturingEvent`](events.md#hackcapturingevent) | Host | Main | yes | A hack reached 100% and the craft is about to be captured. Change `HackCapturingEvent.MaterialKept`, or cancel to end the hack with the craft staying as it is. `Constructs.TeamChanging` follows. Host. |
| `Captured` | [`HackCapturedEvent`](events.md#hackcapturedevent) | Host | Main |  | A craft was captured by hacking. Host. |

### Events.Input

Mod keybinds (see `KeyBinds`).

| Event | Gives you | Side | Thread | Cancel | When |
|---|---|---|---|---|---|
| `KeyPressed` | [`KeyBindEvent`](events.md#keybindevent) | Local | Main |  | A mod keybind was pressed (exactly its modifiers held; not while typing unless the bind allows it). Local. |
| `KeyReleased` | [`KeyBindEvent`](events.md#keybindevent) | Local | Main |  | A mod keybind that was reported as pressed was released. Local. |

### Events.Lua

Lua boxes: script errors and log lines (reported on the host, where Update runs). Mod functions: see `LuaFunctions`.

| Event | Gives you | Side | Thread | Cancel | When |
|---|---|---|---|---|---|
| `ScriptError` | [`LuaErrorEvent`](events.md#luaerrorevent) | Host | Main |  | A Lua box's script stopped with an error: while loading the code (a syntax error) or while running Update (a runtime error, including errors from mod Lua functions). Host. |
| `Logged` | [`LuaLogEvent`](events.md#lualogevent) | Host | Main |  | A Lua script wrote a log line (`I:Log`) or a HUD message (`I:LogToHud`). Host. |

### Events.Missiles

Missile events: launched, reloaded, detonated.

| Event | Gives you | Side | Thread | Cancel | When |
|---|---|---|---|---|---|
| `Launched` | [`MissileLaunchedEvent`](events.md#missilelaunchedevent) | All | Main |  | A missile, torpedo or bomb left its launcher (including MIRV warheads). Main thread. All machines. |
| `Reloaded` | [`MissileReloadedEvent`](events.md#missilereloadedevent) | All | Main |  | A missile launcher tube loaded a new missile (ammo was paid). Main thread. Host (and clients when synced). |
| `Detonated` | [`MissileDetonatedEvent`](events.md#missiledetonatedevent) | Host | Main |  | A missile is detonating (impact, proximity or altitude fuse, shot down, out of flight time, interceptor, script). Raised just before the explosion, while the missile can still be read. `IsArmed` is false for a dud that won't explode. Main thread. Host. |

### Events.Players

Players and their characters: added/removed, spawned/died, seats, prefabs, chat.

| Event | Gives you | Side | Thread | Cancel | When |
|---|---|---|---|---|---|
| `Added` | [`PlayerEvent`](events.md#playerevent) | All | Main |  | A player joined the game (including the local player when a game starts). All machines. |
| `Removed` | [`PlayerEvent`](events.md#playerevent) | All | Main |  | A player is leaving the game (disconnect, or the game ending). Raised before removal. All machines. |
| `AvatarSpawned` | [`PlayerEvent`](events.md#playerevent) | Host | Main |  | A player's character (avatar) spawned or respawned. Host. |
| `AvatarDied` | [`AvatarDiedEvent`](events.md#avatardiedevent) | Host | Main |  | A player's character died, or was removed by the player (the avatar spawn/remove key, or going to the map with auto-spawn off): `AvatarDiedEvent.Killed` tells which. Host. |
| `SeatEntering` | [`SeatEnteringEvent`](events.md#seatenteringevent) | Host | Main | yes | A player is about to sit in a seat (cockpit, chair) on a craft. Cancellable. Host. |
| `SeatEntered` | [`SeatEvent`](events.md#seatevent) | Host | Main |  | A player sat in a seat. Host. |
| `SeatLeft` | [`SeatEvent`](events.md#seatevent) | Host | Main |  | A player is leaving a seat (raised before, while the seat is still known). Host. |
| `PrefabPlacing` | [`PrefabPlacingEvent`](events.md#prefabplacingevent) | Local | Main | yes | The local player is about to place a prefab. Cancellable. Local. |
| `PrefabPlaced` | [`PrefabPlacedEvent`](events.md#prefabplacedevent) | All | Main |  | A prefab was placed on a construct. All machines. |
| `ChatSending` | [`ChatSendingEvent`](events.md#chatsendingevent) | All | Main | yes | A chat message is about to be sent (by the local player, or relayed by the host for a client). Change `Message` or cancel it. Multiplayer only (single player has no chat). Raised on the sending machine and again on the host when it relays a client's message. |
| `ChatReceived` | [`ChatReceivedEvent`](events.md#chatreceivedevent) | All | Main |  | A chat message was added to this machine's chat log. Multiplayer only. All machines. |

### Events.Projectiles

Shells, bullets and missiles in flight: hits, detonations, damage to the munition itself, shields. The game runs projectile maths on worker threads; these events are queued to the main thread (they arrive within a frame), except `Projectiles.ShieldHit`, which runs on the worker thread so it can change the outcome. They can be very frequent in big battles: keep handlers cheap.

| Event | Gives you | Side | Thread | Cancel | When |
|---|---|---|---|---|---|
| `Hit` | [`ProjectileHitEvent`](events.md#projectilehitevent) | Host | Main |  | An APS, CRAM or simple-weapon projectile, or a fragment from one, hit something (a block, a shell, a missile, a player, a balloon). One event per thing hit along its path, with health before and after (so `IsKill` tells you about the killing blow). Fragments use their parent shell's `ProjectileId`. Hits that do no damage (e.g. setting off ERA, or damage turned off) still appear with `DamageDone` 0. Very frequent: in big battles fragments make thousands per second. Queued to the main thread. Host. |
| `Detonated` | [`ProjectileDetonatedEvent`](events.md#projectiledetonatedevent) | Host | Main |  | An APS, CRAM or simple-weapon shell detonated or released its payload (fuse, impact, ground hit, shot down, ...). Missiles have their own `Missiles.Detonated`. Queued to the main thread. Host. |
| `Damaged` | [`ProjectileDamagedEvent`](events.md#projectiledamagedevent) | Host | Main |  | A munition in flight (missile, APS or CRAM shell) took damage from CIWS, flak, LAMS or another munition. `Destroyed` is true when this damage destroys it. Queued to the main thread. Host. |
| `ShieldHit` | [`ShieldHitEvent`](events.md#shieldhitevent) | Host | Any |  | A projectile hit a shield. The game has rolled whether it is reflected; set `Reflects` to change that. Runs on any thread (the projectile worker thread): fast, thread-safe handlers only. Host. |

### Events.Resources

Materials and energy moving around: salvage and dump pickups, resource dumps, harvesting in resource zones, and supply-group transfers between craft.

| Event | Gives you | Side | Thread | Cancel | When |
|---|---|---|---|---|---|
| `Gaining` | [`ResourcesGainingEvent`](events.md#resourcesgainingevent) | Host | Any | yes | A craft or faction store is about to receive materials (and energy): salvage from destroying blocks, or a resource dump being picked up. `Material` and `Energy` can be changed; cancelling gives nothing. For a dump pickup the dump has already been emptied by then, so cancelling or lowering the amount destroys those resources. Amounts are before the campaign's salvage multiplier. Host; can run on a worker thread. |
| `Gained` | [`ResourcesGainedEvent`](events.md#resourcesgainedevent) | Host | Main |  | A craft or faction store received materials (and energy) from salvage or a dump pickup: the amounts actually added after the multiplier and storage limits (worked out from the store's stock, so approximate if another thread changes the same store at that moment). Host. |
| `Dumping` | [`DumpingEvent`](events.md#dumpingevent) | Host | Any | yes | Materials are about to be left in the world as a resource dump (a craft scrapped or killed, overflow from salvage, an AI dump order, refunds). `Material` and `Energy` can be changed; cancelling makes no dump, so the resources are lost. Host; can run on a worker thread. |
| `Dumped` | [`DumpedEvent`](events.md#dumpedevent) | All | Main |  | Materials were added to a resource dump: a new one, or an existing dump of the same team within 100 m. All machines. |
| `Harvested` | [`HarvestedEvent`](events.md#harvestedevent) | Host | Main |  | Materials a craft's gatherers took from a resource zone, added up over about a second (one event per craft per second while it harvests). Only craft in play: out-of-play fleets harvest through the campaign simulation and are not reported. Host. |
| `Transferred` | [`TransferredEvent`](events.md#transferredevent) | Host | Main |  | Supply groups moved materials and energy between craft and stores (about once a second). One event per run with every member whose stock changed. Host. |

### Events.Session

The game session: mode changes, saving and loading (with mod save data), pause, speed, victory, quit.

| Event | Gives you | Side | Thread | Cancel | When |
|---|---|---|---|---|---|
| `ModeChanging` | [`ModeChangeEvent`](events.md#modechangeevent) | Local | Main |  | The game is about to change mode (designer, campaign, adventure, story, multiplayer, back to the main menu, loading a save). Raised before the old mode's craft are cleared, so they can still be read. Local. |
| `ModeChanged` | [`ModeChangeEvent`](events.md#modechangeevent) | Local | Main |  | The game finished changing mode: the new mode's world and craft are set up and the player's character is placed (on a multiplayer client it can appear a little later). Raised just before the loading screen lifts. A save that could not be loaded still raises this, and the game then goes back to the main menu. Local. |
| `Saving` | [`GameSavingEvent`](events.md#gamesavingevent) | Host | Main |  | A campaign or adventure game is about to be saved. Store your mod's data for this save with `e.Write("MyMod", text)` or `ModSaveData.Set`; it is written next to the save. The save can still fail (then `Session.SaveFailed` follows instead of `Session.Saved`, and the slot keeps its old save). Host. |
| `Saved` | [`GameSavedEvent`](events.md#gamesavedevent) | Host | Main |  | The game was saved (including mod save data). Host. |
| `SaveFailed` | [`GameSaveFailedEvent`](events.md#gamesavefailedevent) | Host | Main |  | The game could not save (`GameSaveFailedEvent.Problem` says why). The save already in that slot, and its mod save data, are left as they were. Host. |
| `Loaded` | [`GameLoadedEvent`](events.md#gameloadedevent) | Host | Main |  | A saved campaign or adventure game was loaded and its world is set up (raised before the player is placed in it). Read your mod's data with `e.Read("MyMod")` or `ModSaveData.Get`. Host. |
| `Paused` | [`GameSpeedEvent`](events.md#gamespeedevent) | Local | Main |  | The game was paused (pause key, or a menu that pauses). In practice single player only: multiplayer can't pause. Also: leaving a paused game for another mode raises `Session.Unpaused` as the new mode starts. The game's "Step forward" key moves a paused game on by one frame without raising `Session.Unpaused`. Local. |
| `Unpaused` | [`GameSpeedEvent`](events.md#gamespeedevent) | Local | Main |  | The game was unpaused. Local. |
| `TimeScaleChanged` | [`GameSpeedEvent`](events.md#gamespeedevent) | All | Main |  | The game speed changed while running (slow motion, the game slowing itself under load). Changes smaller than 0.05 are not reported (the game smooths speed changes over many frames). All machines. |
| `GameFinished` | [`GameFinishedEvent`](events.md#gamefinishedevent) | All | Main |  | A scenario was won or lost (victory conditions met). All machines. |
| `Quitting` | [`GameQuittingEvent`](events.md#gamequittingevent) | Local | Main |  | The game is quitting to the desktop. Local. |

### Events.Ticks

Timed ticks on the main thread, named by their real interval (the game's own names are misleading).

| Event | Gives you | Side | Thread | Cancel | When |
|---|---|---|---|---|---|
| `Frame` | [`TickEvent`](events.md#tickevent) | All | Main |  | Every frame (game update). Keep handlers very cheap. |
| `PhysicsStep` | [`TickEvent`](events.md#tickevent) | All | Main |  | Every physics step (fixed update). Keep handlers very cheap. |
| `EveryQuarterSecond` | [`TickEvent`](events.md#tickevent) | All | Main |  | Four times a second (game time). |
| `EveryHalfSecond` | [`TickEvent`](events.md#tickevent) | All | Main |  | Twice a second (game time). |
| `EverySecond` | [`TickEvent`](events.md#tickevent) | All | Main |  | Once a second (game time). |
| `EveryTwoSeconds` | [`TickEvent`](events.md#tickevent) | All | Main |  | Every 2 seconds (the game calls this one "Half_Second"). |
| `EveryFourSeconds` | [`TickEvent`](events.md#tickevent) | All | Main |  | Every 4 seconds (the game calls this one "Fifteen_Minute"). |
| `EveryFiveSeconds` | [`TickEvent`](events.md#tickevent) | All | Main |  | Every 5 seconds (the game calls this one "Twelve_Minute"; campaign AI and capture checks run on it). |
| `EveryMinute` | [`TickEvent`](events.md#tickevent) | All | Main |  | Once a minute (game time). |

### Events.Ui

The game's windows (block menus, the map, build menus, settings...) opening and closing, and the local player interacting with a block (Q). All local: they happen on the machine of the player who opened them.

| Event | Gives you | Side | Thread | Cancel | When |
|---|---|---|---|---|---|
| `WindowOpening` | [`WindowOpeningEvent`](events.md#windowopeningevent) | Local | Main | yes | A window is about to open (also when an open window is opened again: the game closes and re-adds it). Cancelling keeps it closed; use with care, the game may expect some windows to open, and a toggle button still believes it opened. Raised even when the game then decides not to open it. Focus may not be set yet. A window switching to another subject (same window, new block) raises nothing. Local. |
| `WindowOpened` | [`WindowEvent`](events.md#windowevent) | Local | Main |  | A window opened (is now on screen). When a window opens others along with it (the map's AI button opens one AI window per mainframe, up to four, and each can open a routine editor), the first window is reported first. Local. |
| `WindowClosed` | [`WindowEvent`](events.md#windowevent) | Local | Main |  | A window closed (closed by the player, replaced by another, or its subject went away). Local. |
| `BlockInteracting` | [`BlockInteractingEvent`](events.md#blockinteractingevent) | Local | Main | yes | The local player is about to interact with a block (Q on it, usually opening its menu). Cancelling stops the interaction. Local. |
| `BlockInteracted` | [`BlockInteractedEvent`](events.md#blockinteractedevent) | Local | Main |  | The local player interacted with a block. Local. |

### Events.Walkers

Walkers (game 4.4.4): legs with clampy feet, usually driven by a gait driver. To change how much power legs need, see `WalkerApi`.

| Event | Gives you | Side | Thread | Cancel | When |
|---|---|---|---|---|---|
| `FootPlanted` | [`FootPlantedEvent`](events.md#footplantedevent) | All | Main |  | A clampy foot took hold of the ground (or of another craft): a walker's step, or any other clampy foot closing. `Walkers.FootPlanted` and `Walkers.FootLifted` always take turns for a foot. A foot that lets go and takes hold again within the same moment counts as staying down, and a new step within 0.2 s of the last is left out (read `Foot.IsClamped` for the state right now). Main thread. Don't change block settings in a handler: they are saved with the design. All machines. |
| `FootLifted` | [`FootLiftedEvent`](events.md#footliftedevent) | All | Main |  | A clampy foot that was holding on let go: a walker lifting its foot, the ground falling away, or the clamp switched off. Not raised when the foot is destroyed or removed, or its craft goes away. Main thread. All machines. |
| `LostBalance` | [`WalkerBalanceEvent`](events.md#walkerbalanceevent) | All | Main |  | A craft standing on clampy feet can no longer hold itself up: its weight is further outside its feet than a 15 degree lean can correct, so it is falling over. Raised once it has lasted 0.3 s. It ends with `Walkers.RegainedBalance` when its weight is over its feet again. Main thread. All machines. |
| `RegainedBalance` | [`WalkerBalanceEvent`](events.md#walkerbalanceevent) | All | Main |  | A craft that had lost its balance stands over its feet again (for 0.3 s). Main thread. All machines. |

### Events.Weapons

Every weapon type: about to fire (cancellable) and fired.

| Event | Gives you | Side | Thread | Cancel | When |
|---|---|---|---|---|---|
| `Firing` | [`WeaponFiringEvent`](events.md#weaponfiringevent) | Host | Any | yes | A weapon passed the game's readiness checks (aimed, reloaded, fail-safe) and is about to fire. Covers APS, CRAM, missile launchers, lasers, particle cannons, plasma, flamers and simple weapons, whether fired by AI, the player, Lua or a breadboard. Cancel to hold fire this time. Host. Runs on any thread (usually an AI worker thread): keep handlers fast and thread-safe. |
| `Fired` | [`WeaponFiredEvent`](events.md#weaponfiredevent) | Host | Main |  | A weapon fired (at least one shot, missile or beam left it). Delivered on the main thread, at most a frame later. Host. For the projectile itself use the weapon family's own event (`Aps.ShellFired`, ...). |

## Types on this page

- [`EventPriority`](#eventpriority)
- [`Events`](#events)
- [`ModSaveData`](#modsavedata)
- [`AiFiringChangedEvent`](#aifiringchangedevent)
- [`AiMovementChangedEvent`](#aimovementchangedevent)
- [`AiNodeEventBase`](#ainodeeventbase)
- [`AiPrimaryTargetEvent`](#aiprimarytargetevent)
- [`AiRoutineChangedEvent`](#airoutinechangedevent)
- [`AiTargetEvent`](#aitargetevent)
- [`ApsShellFiredEvent`](#apsshellfiredevent)
- [`AvatarDiedEvent`](#avatardiedevent)
- [`BattleCancelledEvent`](#battlecancelledevent)
- [`BattleEndedEvent`](#battleendedevent)
- [`BattlePreparingEvent`](#battlepreparingevent)
- [`BattleStartedEvent`](#battlestartedevent)
- [`BlockadeEvent`](#blockadeevent)
- [`BlockDestroyedEvent`](#blockdestroyedevent)
- [`BlockEventBase`](#blockeventbase)
- [`BlockInteractedEvent`](#blockinteractedevent)
- [`BlockInteractingEvent`](#blockinteractingevent)
- [`BlockPlacedEvent`](#blockplacedevent)
- [`BlockPlacingEvent`](#blockplacingevent)
- [`BlockRemovedEvent`](#blockremovedevent)
- [`BlockRemovingEvent`](#blockremovingevent)
- [`BlockRepairedEvent`](#blockrepairedevent)
- [`BuildModeEvent`](#buildmodeevent)
- [`CancellableConstructEventBase`](#cancellableconstructeventbase)
- [`CancellableEvent`](#cancellableevent)
- [`ChatReceivedEvent`](#chatreceivedevent)
- [`ChatSendingEvent`](#chatsendingevent)
- [`ConstructDefeatingEvent`](#constructdefeatingevent)
- [`ConstructDespawnedEvent`](#constructdespawnedevent)
- [`ConstructEventBase`](#constructeventbase)
- [`ConstructPlayedEvent`](#constructplayedevent)
- [`ConstructPlayingEvent`](#constructplayingevent)
- [`ConstructPulledEvent`](#constructpulledevent)
- [`ConstructPullingEvent`](#constructpullingevent)
- [`ConstructScrappedEvent`](#constructscrappedevent)
- [`ConstructScrappingEvent`](#constructscrappingevent)
- [`ConstructSpawnedEvent`](#constructspawnedevent)
- [`ConstructTeamChangedEvent`](#constructteamchangedevent)
- [`ConstructTeamChangingEvent`](#constructteamchangingevent)
- [`ContactEvent`](#contactevent)
- [`CramPackedEvent`](#crampackedevent)
- [`CramProjectileEvent`](#cramprojectileevent)
- [`CramShellFiredEvent`](#cramshellfiredevent)
- [`DefeatCause`](#defeatcause)
- [`DesignBuildingEvent`](#designbuildingevent)
- [`DesignBuiltEvent`](#designbuiltevent)
- [`DespawnReason`](#despawnreason)
- [`DetonationCause`](#detonationcause)
- [`DetonationReason`](#detonationreason)
- [`DumpedEvent`](#dumpedevent)
- [`DumpingEvent`](#dumpingevent)
- [`EventChannel<TEvent>`](#eventchanneltevent)
- [`EventSide`](#eventside)
- [`EventThread`](#eventthread)
- [`FactionEliminatedEvent`](#factioneliminatedevent)
- [`FleetEvent`](#fleetevent)
- [`FleetOrderedEvent`](#fleetorderedevent)
- [`FleetWaypointEvent`](#fleetwaypointevent)
- [`FootLiftedEvent`](#footliftedevent)
- [`FootPlantedEvent`](#footplantedevent)
- [`GameEvent`](#gameevent)
- [`GameFinishedEvent`](#gamefinishedevent)
- [`GameLoadedEvent`](#gameloadedevent)
- [`GameModeKind`](#gamemodekind)
- [`GameQuittingEvent`](#gamequittingevent)
- [`GameSavedEvent`](#gamesavedevent)
- [`GameSaveFailedEvent`](#gamesavefailedevent)
- [`GameSavingEvent`](#gamesavingevent)
- [`GameSpeedEvent`](#gamespeedevent)
- [`HackBreakReason`](#hackbreakreason)
- [`HackBrokenEvent`](#hackbrokenevent)
- [`HackCapturedEvent`](#hackcapturedevent)
- [`HackCapturingEvent`](#hackcapturingevent)
- [`HackEventBase`](#hackeventbase)
- [`HackLatchedEvent`](#hacklatchedevent)
- [`HackLatchingEvent`](#hacklatchingevent)
- [`HackProgressEvent`](#hackprogressevent)
- [`HarvestedEvent`](#harvestedevent)
- [`ICancellable`](#icancellable)
- [`IncomingProjectileEvent`](#incomingprojectileevent)
- [`KeyBindEvent`](#keybindevent)
- [`LuaErrorEvent`](#luaerrorevent)
- [`LuaLogEvent`](#lualogevent)
- [`MissileDetonatedEvent`](#missiledetonatedevent)
- [`MissileLaunchedEvent`](#missilelaunchedevent)
- [`MissileReloadedEvent`](#missilereloadedevent)
- [`ModeChangeEvent`](#modechangeevent)
- [`OffscreenBattleEvent`](#offscreenbattleevent)
- [`OffscreenForceKilledEvent`](#offscreenforcekilledevent)
- [`PlacingKind`](#placingkind)
- [`PlayerBuildingEvent`](#playerbuildingevent)
- [`PlayerBuiltEvent`](#playerbuiltevent)
- [`PlayerEvent`](#playerevent)
- [`PrefabPlacedEvent`](#prefabplacedevent)
- [`PrefabPlacingEvent`](#prefabplacingevent)
- [`ProjectileDamagedEvent`](#projectiledamagedevent)
- [`ProjectileDetonatedEvent`](#projectiledetonatedevent)
- [`ProjectileHitEvent`](#projectilehitevent)
- [`ProjectileKind`](#projectilekind)
- [`RelationsChangedEvent`](#relationschangedevent)
- [`RequestSource`](#requestsource)
- [`ResourceGainSource`](#resourcegainsource)
- [`ResourcesGainedEvent`](#resourcesgainedevent)
- [`ResourcesGainingEvent`](#resourcesgainingevent)
- [`ScrapKind`](#scrapkind)
- [`SeatEnteringEvent`](#seatenteringevent)
- [`SeatEvent`](#seatevent)
- [`ShieldHitEvent`](#shieldhitevent)
- [`SubconstructAddedEvent`](#subconstructaddedevent)
- [`SubconstructRemovedEvent`](#subconstructremovedevent)
- [`SupplyTransfer`](#supplytransfer)
- [`TerritoryChangeCause`](#territorychangecause)
- [`TerritoryChangedEvent`](#territorychangedevent)
- [`TerritoryChangingEvent`](#territorychangingevent)
- [`TerritoryEventBase`](#territoryeventbase)
- [`TickEvent`](#tickevent)
- [`TransferredEvent`](#transferredevent)
- [`VictoryAssessingEvent`](#victoryassessingevent)
- [`WalkerBalanceEvent`](#walkerbalanceevent)
- [`WeaponEventBase`](#weaponeventbase)
- [`WeaponFiredEvent`](#weaponfiredevent)
- [`WeaponFiringEvent`](#weaponfiringevent)
- [`WeaponKind`](#weaponkind)
- [`WindowEvent`](#windowevent)
- [`WindowOpeningEvent`](#windowopeningevent)

## EventPriority

```csharp
public static class EventPriority
```

Handler priorities for game events, in the order handlers run (lowest first), like Spigot's EventPriority. A later handler can undo an earlier one's change, so `EventPriority.Highest` has the final say and `EventPriority.Monitor` only watches the result. Any int works; these are conventions.

**Fields**

- `const int Lowest = -200`
- `const int Low = -100`
- `const int Normal = 0`
- `const int High = 100`
- `const int Highest = 200`
- `const int Monitor = 1000`  
  Runs last and must not change anything: cancelling at this priority is ignored (with a warning). Use it to log or react to the final outcome.

## Events

```csharp
public static class Events
```

Every game event the API offers, grouped by area: `Constructs`, `Blocks`, `Weapons`, `Projectiles`, `Session`, `Players`, `Resources`, `Campaign`, `Ai`, `Detection`, `Hacking`, `Walkers`, `Lua`, `Input`, `Ui`, `Ticks`, `BuildMode`. Subscribe with `Events.Blocks.Placed.Subscribe("MyMod", e => ...)`.

"...ing" events (BlockPlacing, ConstructScrapping) are raised before the game acts and can be cancelled. "...ed" events are raised after it acted (or just before an object goes away, while it is still readable).

Every event says which machines raise it (`EventChannel.Side`): Host, All or Local. Events run on the main thread unless `EventChannel.Thread` says `EventThread.Any` (`Weapons.Firing` and `Projectiles.ShieldHit`).

Do not keep event objects after the handler returns: some are reused.

The game patch behind an event is applied the first time a mod subscribes; FtdModApi_status.txt lists every event, its handlers and whether it is active.

## ModSaveData

```csharp
public static class ModSaveData
```

Per-save data for mods. Each mod stores one string (JSON, CSV, anything) per save, written to `FtdModApi.moddata.json` in the save's folder when the game saves, and read back when that save is loaded. Cleared when the game changes mode, so a new game starts empty. Before a save's data is replaced or removed, the old file is kept beside it as `FtdModApi.moddata.json_backup`.

```csharp
Events.Session.Saving.Subscribe("MyMod", e => e.Write("MyMod", JsonConvert.SerializeObject(myState)));
Events.Session.Loaded.Subscribe("MyMod", e => myState = Parse(e.Read("MyMod")));
```

**Fields**

- `const string FileName = "FtdModApi.moddata.json"`  
  The file name, in each save's folder.
- `const string BackupFileName = "FtdModApi.moddata.json_backup"`  
  The previous version of the file, kept in case a save replaced data it should not have.

**Properties**

- `static IReadOnlyList<string> Mods { get; }`  
  Mods that have data in the current game.

**Methods**

- `static void Set(string modId, string data)`  
  Stores data for the current game (written at the next save). Null removes it.
- `static string Get(string modId)`  
  The data stored for the current game (from the loaded save or set since), or null.

## AiFiringChangedEvent

```csharp
public sealed class AiFiringChangedEvent : AiNodeEventBase
```

A mainframe's firing mode changed.

Given by `Events.Ai.FiringChanged`.

**Properties**

- `FiringType OldMode { get; }`
- `FiringType NewMode { get; }`

Also has everything from [`AiNodeEventBase`](events.md#ainodeeventbase).

## AiMovementChangedEvent

```csharp
public sealed class AiMovementChangedEvent : AiNodeEventBase
```

A mainframe's movement mode changed.

Given by `Events.Ai.MovementChanged`.

**Properties**

- `MovementType OldMode { get; }`
- `MovementType NewMode { get; }`

Also has everything from [`AiNodeEventBase`](events.md#ainodeeventbase).

## AiNodeEventBase

```csharp
public abstract class AiNodeEventBase : GameEvent
```

Shared members of AI mainframe events.

**Properties**

- `AiNode Node { get; }`  
  The AI mainframe's node. Game object (it is replaced when the craft relinks).
- `MainConstruct Construct { get; }`  
  The craft the mainframe is on.
- `string Name { get; }`
- `string MainframeName { get; }`  
  The mainframe's name (as set in its menu).

Also has everything from [`GameEvent`](events.md#gameevent).

## AiPrimaryTargetEvent

```csharp
public sealed class AiPrimaryTargetEvent : AiNodeEventBase
```

An AI mainframe changed its primary target.

Given by `Events.Ai.PrimaryTargetChanged`.

**Properties**

- `I_Targetable OldTarget { get; }`  
  The previous primary target (null if there was none). Game object.
- `I_Targetable NewTarget { get; }`  
  The new primary target (null if it has none now). Game object.
- `string OldTargetName { get; }`
- `string NewTargetName { get; }`

Also has everything from [`AiNodeEventBase`](events.md#ainodeeventbase).

## AiRoutineChangedEvent

```csharp
public sealed class AiRoutineChangedEvent : AiNodeEventBase
```

A mainframe's selected behaviour or manoeuvre changed.

Given by `Events.Ai.RoutineChanged`.

**Properties**

- `AiRoutineType Kind { get; }`  
  Behaviour or Manoeuvre.
- `uint OldId { get; }`  
  The routine's id in the mainframe (uint.MaxValue means none).
- `uint NewId { get; }`
- `string OldName { get; }`  
  The routine's name (as shown in the mainframe menu), or null.
- `string NewName { get; }`

Also has everything from [`AiNodeEventBase`](events.md#ainodeeventbase).

## AiTargetEvent

```csharp
public sealed class AiTargetEvent : AiNodeEventBase
```

An AI mainframe started or stopped tracking a target.

Given by `Events.Ai.TargetSpotted`, `Events.Ai.TargetLost`.

**Properties**

- `I_Targetable Target { get; }`  
  The target: a craft (`AiTargetEvent.TargetConstruct`) or a projectile. Game object.
- `MainConstruct TargetConstruct { get; }`  
  The target craft, or null when the target is a missile or other projectile.
- `string TargetName { get; }`
- `Vector3 Position { get; }`  
  Where it was seen (game world). Zero for TargetLost.
- `bool Destroyed { get; }`  
  TargetLost only: the target no longer exists (destroyed or removed).

Also has everything from [`AiNodeEventBase`](events.md#ainodeeventbase).

## ApsShellFiredEvent

```csharp
public sealed class ApsShellFiredEvent : WeaponEventBase
```

Given by `Events.Aps.ShellFired`.

**Properties**

- `AdvCannonFiringPiece Gun { get; }`  
  The APS firing piece.
- `ShellModel Shell { get; }`  
  The shell design that was fired (its stats include every mod's changes).
- `IProjectileFollow Projectile { get; }`  
  The projectile in flight (may be null if the game didn't create one).
- `IDamageLogger Gunner { get; }`
- `float RailDraw { get; }`  
  Railgun energy used for this shot.
- `float Diameter { get; }`  
  Shell diameter in metres.

Also has everything from [`WeaponEventBase`](events.md#weaponeventbase).

## AvatarDiedEvent

```csharp
public sealed class AvatarDiedEvent : PlayerEvent
```

A player's character died or was removed.

Given by `Events.Players.AvatarDied`.

**Properties**

- `bool Killed { get; }`  
  True when it was killed by damage; false when the player removed it (spawn/remove key, map view).

Also has everything from [`PlayerEvent`](events.md#playerevent).

## BattleCancelledEvent

```csharp
public sealed class BattleCancelledEvent : GameEvent
```

A battle was cancelled during setup.

Given by `Events.Campaign.BattleCancelled`.

**Properties**

- `ObjectId StartedBy { get; }`
- `string StartedByName { get; }`

Also has everything from [`GameEvent`](events.md#gameevent).

## BattleEndedEvent

```csharp
public sealed class BattleEndedEvent : GameEvent
```

A battle ended.

Given by `Events.Campaign.BattleEnded`.

**Properties**

- `EndBattleInfo Info { get; }`  
  The game's end-of-battle info (retreats, resets, merits). Game object.
- `bool EndedEarly { get; }`  
  True when the player ended it early (retreat) instead of it finishing.
- `ObjectId StartedBy { get; }`
- `string StartedByName { get; }`
- `MeritsCalculation Merits { get; }`  
  The merits calculation (force sizes at start and end). Game object.
- `float Duration { get; }`  
  How long the battle lasted, in game seconds.
- `int RetreatCount { get; }`  
  Fleets that had to retreat.

Also has everything from [`GameEvent`](events.md#gameevent).

## BattlePreparingEvent

```csharp
public sealed class BattlePreparingEvent : GameEvent
```

A battle's setup phase began.

Given by `Events.Campaign.BattlePreparing`.

**Properties**

- `ObjectId StartedBy { get; }`  
  The faction that started the fight.
- `string StartedByName { get; }`
- `Vector3 Position { get; }`  
  Where (game world position).

Also has everything from [`GameEvent`](events.md#gameevent).

## BattleStartedEvent

```csharp
public sealed class BattleStartedEvent : GameEvent
```

A battle began.

Given by `Events.Campaign.BattleStarted`.

**Properties**

- `ObjectId StartedBy { get; }`
- `string StartedByName { get; }`

Also has everything from [`GameEvent`](events.md#gameevent).

## BlockadeEvent

```csharp
public sealed class BlockadeEvent : GameEvent
```

A fleet became blockaded or stopped being blockaded.

Given by `Events.Campaign.BlockadeStarted`, `Events.Campaign.BlockadeEnded`.

**Properties**

- `Fleet Fleet { get; }`  
  The blockaded fleet. Game object.
- `string Name { get; }`
- `ObjectId Faction { get; }`
- `Fleet By { get; }`  
  The enemy fleet blockading it (for an ended blockade, the last one; it may have been destroyed). Game object.
- `string ByName { get; }`  
  The blockader's name (remembered from when the blockade started, in case it has since been destroyed).
- `ObjectId ByFaction { get; }`
- `bool Started { get; }`  
  True for BlockadeStarted, false for BlockadeEnded.

Also has everything from [`GameEvent`](events.md#gameevent).

## BlockDestroyedEvent

```csharp
public sealed class BlockDestroyedEvent : BlockEventBase
```

Given by `Events.Blocks.Destroyed`.

**Properties**

- `IDamageDescription Damage { get; }`  
  The damage that destroyed it.
- `IDamageLogger Gunner { get; }`  
  Who did it (for kill credit). May be null.

Also has everything from [`BlockEventBase`](events.md#blockeventbase).

## BlockEventBase

```csharp
public abstract class BlockEventBase : GameEvent
```

Common properties of events about one block.

**Constructors**

- `protected BlockEventBase(Block block, AllConstruct construct)`

**Properties**

- `Block Block { get; }`  
  The block. Game object: its members can change between game versions.
- `AllConstruct Construct { get; }`  
  The construct the block is on: the craft, or a turret/spin block subconstruct.
- `MainConstruct MainConstruct { get; }`  
  The craft (the main construct), even when the block is on a turret.
- `ItemDefinition Item { get; }`
- `string ItemName { get; }`  
  The block type's name, e.g. "Metal Block".
- `Guid ItemGuid { get; }`
- `Vector3i LocalPosition { get; }`  
  Position on `BlockEventBase.Construct`, in blocks.

Also has everything from [`GameEvent`](events.md#gameevent).

## BlockInteractedEvent

```csharp
public sealed class BlockInteractedEvent : GameEvent
```

The local player interacted with a block.

Given by `Events.Ui.BlockInteracted`.

**Properties**

- `Block Block { get; }`
- `string ItemName { get; }`
- `AllConstruct Construct { get; }`

Also has everything from [`GameEvent`](events.md#gameevent).

## BlockInteractingEvent

```csharp
public sealed class BlockInteractingEvent : CancellableEvent
```

The local player is about to interact with a block. Cancellable.

Given by `Events.Ui.BlockInteracting`.

**Properties**

- `Block Block { get; }`  
  The block. Game object.
- `string ItemName { get; }`
- `AllConstruct Construct { get; }`  
  The craft (or turret) it is on.

Also has everything from [`CancellableEvent`](events.md#cancellableevent).

## BlockPlacedEvent

```csharp
public sealed class BlockPlacedEvent : BlockEventBase
```

Given by `Events.Blocks.Placed`.

**Properties**

- `bool IsPrefab { get; }`  
  True when the block came from a prefab.

Also has everything from [`BlockEventBase`](events.md#blockeventbase).

## BlockPlacingEvent

```csharp
public sealed class BlockPlacingEvent : CancellableEvent
```

Given by `Events.Blocks.Placing`.

**Properties**

- `AllConstruct Construct { get; }`  
  The construct being built on: the craft, or a turret/spin block subconstruct.
- `MainConstruct MainConstruct { get; }`
- `Guid ItemGuid { get; }`
- `ItemDefinition Item { get; }`  
  The block type being placed (looked up on first use).
- `string ItemName { get; }`
- `Vector3i LocalPosition { get; }`
- `Quaternion LocalRotation { get; }`
- `ObjectId Team { get; }`  
  The team of the player placing it.
- `PlaceOptions Options { get; }`  
  The game's placement flags.
- `bool IsPrefab { get; }`  
  True when the block is part of a prefab being placed.
- `PlacingKind Kind { get; }`  
  A normal block, a replacement of an existing block, a turret/spin block or a saved sub-object.
- `Blueprint Subobject { get; }`  
  The whole sub-object being placed, for `PlacingKind.SavedSubobject`; otherwise null. Don't change it.

Also has everything from [`CancellableEvent`](events.md#cancellableevent).

## BlockRemovedEvent

```csharp
public sealed class BlockRemovedEvent : BlockEventBase
```

Given by `Events.Blocks.Removed`.

**Properties**

- `bool WasAlive { get; }`  
  False when the block was already destroyed (a dead block being cleared from the design).

Also has everything from [`BlockEventBase`](events.md#blockeventbase).

## BlockRemovingEvent

```csharp
public sealed class BlockRemovingEvent : CancellableEvent
```

Given by `Events.Blocks.Removing`.

**Properties**

- `AllConstruct Construct { get; }`
- `MainConstruct MainConstruct { get; }`
- `Block Block { get; }`  
  The block at the position (null when only a subconstruct is there).
- `SubConstruct Subconstruct { get; }`  
  Set when the removal takes away a whole turret or spin block with everything on it.
- `bool RemovesSubconstruct { get; }`
- `ItemDefinition Item { get; }`
- `string ItemName { get; }`
- `Vector3i LocalPosition { get; }`
- `ObjectId Team { get; }`

Also has everything from [`CancellableEvent`](events.md#cancellableevent).

## BlockRepairedEvent

```csharp
public sealed class BlockRepairedEvent : BlockEventBase
```

Given by `Events.Blocks.Repaired`.

Also has everything from [`BlockEventBase`](events.md#blockeventbase).

## BuildModeEvent

```csharp
public sealed class BuildModeEvent : GameEvent
```

The local player entered or left build mode.

Given by `Events.BuildMode.Entered`, `Events.BuildMode.Exited`.

**Properties**

- `bool Entered { get; }`  
  True when entering build mode, false when leaving.
- `AllConstruct Construct { get; }`  
  The construct being built on: the craft or a turret/spin block (null if the game has none).
- `MainConstruct MainConstruct { get; }`  
  The craft being built on, even when building on a turret.
- `string Name { get; }`

Also has everything from [`GameEvent`](events.md#gameevent).

## CancellableConstructEventBase

```csharp
public abstract class CancellableConstructEventBase : CancellableEvent
```

Common properties of cancellable events about one craft.

**Constructors**

- `protected CancellableConstructEventBase(MainConstruct construct)`

**Properties**

- `MainConstruct Construct { get; }`  
  The craft. Game object: its members can change between game versions.
- `string Name { get; }`
- `int UniqueId { get; }`
- `ObjectId Team { get; }`

Also has everything from [`CancellableEvent`](events.md#cancellableevent).

## CancellableEvent

```csharp
public abstract class CancellableEvent : GameEvent, ICancellable
```

Base class of events raised before the game acts. Call `CancellableEvent.Cancel` to stop the action. After a cancel, no matching "...ed" event is raised.

**Properties**

- `bool IsCancelled { get; set; }`

**Methods**

- `void Cancel()`  
  Stops the action. Same as setting `CancellableEvent.IsCancelled` to true.

Also has everything from [`GameEvent`](events.md#gameevent).

## ChatReceivedEvent

```csharp
public sealed class ChatReceivedEvent : GameEvent
```

Given by `Events.Players.ChatReceived`.

**Properties**

- `string Name { get; }`
- `string Message { get; }`
- `bool TeamOnly { get; }`
- `IConnectionData Sender { get; }`

Also has everything from [`GameEvent`](events.md#gameevent).

## ChatSendingEvent

```csharp
public sealed class ChatSendingEvent : CancellableEvent
```

Given by `Events.Players.ChatSending`.

**Properties**

- `string Name { get; }`  
  The sender's display name.
- `string Message { get; set; }`  
  The message text. Set it to change what is sent.
- `bool TeamOnly { get; }`  
  True for team chat.
- `IConnectionData Sender { get; }`  
  The sending player's connection (may be null).

Also has everything from [`CancellableEvent`](events.md#cancellableevent).

## ConstructDefeatingEvent

```csharp
public sealed class ConstructDefeatingEvent : CancellableConstructEventBase
```

Given by `Events.Constructs.Defeating`.

**Properties**

- `DefeatCause Cause { get; }`
- `bool IsPlayerTeam { get; }`  
  True for the player's own craft (in a campaign they become dead blueprints instead of being destroyed).

Also has everything from [`CancellableConstructEventBase`](events.md#cancellableconstructeventbase).

## ConstructDespawnedEvent

```csharp
public sealed class ConstructDespawnedEvent : ConstructEventBase
```

Given by `Events.Constructs.Despawned`.

**Properties**

- `DespawnReason Reason { get; }`

Also has everything from [`ConstructEventBase`](events.md#constructeventbase).

## ConstructEventBase

```csharp
public abstract class ConstructEventBase : GameEvent
```

Common properties of events about one craft.

**Constructors**

- `protected ConstructEventBase(MainConstruct construct)`

**Properties**

- `MainConstruct Construct { get; }`  
  The craft. Game object: its members can change between game versions.
- `string Name { get; }`
- `int UniqueId { get; }`  
  The craft's unique id in this game session.
- `ObjectId Team { get; }`

Also has everything from [`GameEvent`](events.md#gameevent).

## ConstructPlayedEvent

```csharp
public sealed class ConstructPlayedEvent : ConstructEventBase
```

Given by `Events.Constructs.Played`.

**Properties**

- `Force Force { get; }`

Also has everything from [`ConstructEventBase`](events.md#constructeventbase).

## ConstructPlayingEvent

```csharp
public sealed class ConstructPlayingEvent : CancellableEvent
```

Given by `Events.Constructs.Playing`.

**Properties**

- `Force Force { get; }`  
  The campaign force (out of play; there is no craft yet).
- `RequestSource Source { get; }`
- `string Name { get; }`
- `ObjectId Team { get; }`

Also has everything from [`CancellableEvent`](events.md#cancellableevent).

## ConstructPulledEvent

```csharp
public sealed class ConstructPulledEvent : ConstructEventBase
```

Given by `Events.Constructs.Pulled`.

**Properties**

- `Force Force { get; }`

Also has everything from [`ConstructEventBase`](events.md#constructeventbase).

## ConstructPullingEvent

```csharp
public sealed class ConstructPullingEvent : CancellableConstructEventBase
```

Given by `Events.Constructs.Pulling`.

**Properties**

- `Force Force { get; }`
- `RequestSource Source { get; }`

Also has everything from [`CancellableConstructEventBase`](events.md#cancellableconstructeventbase).

## ConstructScrappedEvent

```csharp
public sealed class ConstructScrappedEvent : ConstructEventBase
```

Given by `Events.Constructs.Scrapped`.

**Properties**

- `ScrapKind Kind { get; }`
- `bool DumpsResources { get; }`

Also has everything from [`ConstructEventBase`](events.md#constructeventbase).

## ConstructScrappingEvent

```csharp
public sealed class ConstructScrappingEvent : CancellableConstructEventBase
```

Given by `Events.Constructs.Scrapping`.

**Properties**

- `ScrapKind Kind { get; }`
- `bool DumpsResources { get; }`  
  True when the craft's materials are dumped as a pickup.

Also has everything from [`CancellableConstructEventBase`](events.md#cancellableconstructeventbase).

## ConstructSpawnedEvent

```csharp
public sealed class ConstructSpawnedEvent : ConstructEventBase
```

Given by `Events.Constructs.Spawned`.

Also has everything from [`ConstructEventBase`](events.md#constructeventbase).

## ConstructTeamChangedEvent

```csharp
public sealed class ConstructTeamChangedEvent : ConstructEventBase
```

Given by `Events.Constructs.TeamChanged`.

**Properties**

- `Force Force { get; }`  
  The force (its craft, `Construct`, is null when it is out of play).
- `ObjectId OldTeam { get; }`
- `ObjectId NewTeam { get; }`
- `bool Scuttle { get; }`

Also has everything from [`ConstructEventBase`](events.md#constructeventbase).

## ConstructTeamChangingEvent

```csharp
public sealed class ConstructTeamChangingEvent : CancellableConstructEventBase
```

Given by `Events.Constructs.TeamChanging`.

**Properties**

- `Force Force { get; }`
- `ObjectId OldTeam { get; }`
- `ObjectId NewTeam { get; }`
- `bool Scuttle { get; }`  
  True when a player boarded the craft.
- `bool IsHack { get; }`  
  True when the craft is being captured by a hacking cable. See `Hacking`.

Also has everything from [`CancellableConstructEventBase`](events.md#cancellableconstructeventbase).

## ContactEvent

```csharp
public sealed class ContactEvent : GameEvent
```

A craft first detected another craft.

Given by `Events.Detection.ContactMade`.

**Properties**

- `MainConstruct Detector { get; }`  
  The craft whose sensors made the detection. Game object.
- `MainConstruct Target { get; }`  
  The craft detected. Game object.
- `string DetectorName { get; }`
- `string TargetName { get; }`
- `DetectionType Sensor { get; }`  
  The kind of sensor that made the first detection.
- `bool IsOtherTeam { get; }`  
  True when the two craft are on different teams.

Also has everything from [`GameEvent`](events.md#gameevent).

## CramPackedEvent

```csharp
public sealed class CramPackedEvent : WeaponEventBase
```

Given by `Events.Cram.Packed`.

**Properties**

- `CannonFiringPiece Gun { get; }`
- `float PackTime { get; }`  
  Seconds of packing in the finished shell.

Also has everything from [`WeaponEventBase`](events.md#weaponeventbase).

## CramProjectileEvent

```csharp
public sealed class CramProjectileEvent : WeaponEventBase
```

One projectile left a CRAM cannon.

Given by `Events.Cram.ProjectileReleased`.

**Properties**

- `CannonFiringPiece Gun { get; }`  
  The CRAM firing piece.
- `PooledCramProjectile Projectile { get; }`  
  The projectile (pooled: it is reused once it is gone, so don't keep it). Game object.
- `RailwayGunShellStats Stats { get; }`  
  This projectile's own stats (its share of the shell). Shared by the whole shot: don't change it.
- `float Diameter { get; }`  
  This projectile's diameter in metres.
- `IDamageLogger Gunner { get; }`

Also has everything from [`WeaponEventBase`](events.md#weaponeventbase).

## CramShellFiredEvent

```csharp
public sealed class CramShellFiredEvent : WeaponEventBase
```

Given by `Events.Cram.ShellFired`.

**Properties**

- `CannonFiringPiece Gun { get; }`  
  The CRAM firing piece.
- `RailwayGunShellStats Shell { get; }`  
  The fired shell's stats (after every mod's changes). With a shotgun barrel or bomb chute this is the whole shell; each projectile carries a share of it.
- `IProjectileFollow Projectile { get; }`  
  The projectile in flight, or the one nearest the aim point when there are several.
- `IReadOnlyList<PooledCramProjectile> Projectiles { get; }`  
  Every projectile that left the gun with this shot (bomblets still in the chute come later).
- `IDamageLogger Gunner { get; }`

Also has everything from [`WeaponEventBase`](events.md#weaponeventbase).

## DefeatCause

```csharp
public enum DefeatCause
```

Which clean-up rule defeated a craft.

| Value | Number | Meaning |
|---|---|---|
| `Other` | 0 |  |
| `Sunk` | 1 |  |
| `TooDamaged` | 2 |  |
| `TooFewBlocks` | 3 |  |
| `DamagedInEnemyTerritory` | 4 |  |
| `AiDead` | 5 | No working AI (the craft is "not protected"). |
| `NoHeartstone` | 6 |  |
| `FleeingCombat` | 7 |  |
| `OutOfControl` | 8 |  |
| `TooHigh` | 9 | Above the allowed altitude. |
| `TooLow` | 10 | Below the allowed altitude. |

## DesignBuildingEvent

```csharp
public sealed class DesignBuildingEvent : CancellableEvent
```

An AI faction is about to build a design. Cancellable.

Given by `Events.Campaign.DesignBuilding`.

**Properties**

- `Fleet Builder { get; }`  
  The fleet with the shipyard (usually the faction HQ). Game object.
- `ObjectId Faction { get; }`
- `string FactionName { get; }`
- `WorldSpecificationFactionDesign Design { get; }`  
  The design to build. Game object; may be null.
- `string DesignName { get; }`
- `float Cost { get; }`  
  Material cost (including the materials it is built with).
- `bool IsDeadBlueprint { get; }`  
  True when the design is placed as a zero-health wreck ("dead blueprint") that the faction then repairs. Placing it costs nothing up front (no material check); `DesignBuildingEvent.Cost` is still the design's full cost.
- `bool BuiltOnSite { get; }`  
  True for outposts and defence platforms: built complete where they will stand, paid for by the HQ.

Also has everything from [`CancellableEvent`](events.md#cancellableevent).

## DesignBuiltEvent

```csharp
public sealed class DesignBuiltEvent : GameEvent
```

An AI faction built a design.

Given by `Events.Campaign.DesignBuilt`.

**Properties**

- `Fleet Builder { get; }`
- `ObjectId Faction { get; }`
- `string FactionName { get; }`
- `WorldSpecificationFactionDesign Design { get; }`
- `string DesignName { get; }`
- `float Cost { get; }`
- `bool IsDeadBlueprint { get; }`  
  True when it was placed as a zero-health wreck the faction repairs (see DesignBuildingEvent).
- `bool BuiltOnSite { get; }`  
  True for outposts and defence platforms: built complete where they will stand, paid for by the HQ.
- `Fleet Fleet { get; }`  
  The new fleet. Game object.

Also has everything from [`GameEvent`](events.md#gameevent).

## DespawnReason

```csharp
public enum DespawnReason
```

Why a craft is being removed from the world.

| Value | Number | Meaning |
|---|---|---|
| `Wiped` | 0 | Wiped or destroyed (including the end of scrapping). |
| `OutOfPlay` | 1 | Taken out of play back to the strategic map. |
| `Deleted` | 2 | The force was deleted (e.g. "destroy all vehicles" in the designer, or campaign clean-up). |
| `DeadBlueprint` | 3 | Campaign: the craft was turned into a dead blueprint (e.g. the player's defeated craft). |

## DetonationCause

```csharp
public enum DetonationCause
```

Why a missile detonated.

| Value | Number | Meaning |
|---|---|---|
| `Other` | 0 |  |
| `Impact` | 1 | Hit a craft or the ground/water. |
| `Fuse` | 2 | A proximity or altitude fuse triggered. |
| `ShotDown` | 3 | Destroyed by damage (CIWS, flak, LAMS, another missile). |
| `Expired` | 4 | Ran out of flight time. |
| `Interceptor` | 5 | An interceptor missile reached its target. |
| `Scripted` | 6 | Detonated by a missile breadboard or a Lua script. (Remote-guidance self-destructs report Other.) |

## DetonationReason

```csharp
public enum DetonationReason
```

Why a shell detonated.

| Value | Number | Meaning |
|---|---|---|
| `Other` | 0 |  |
| `Stopped` | 1 | Ran out of kinetic energy inside its target. |
| `PenetrationFuse` | 2 |  |
| `SoftHead` | 3 | Soft (HE, frag, ...) head burst on the first armour it met. |
| `DelayFuse` | 4 | Delay fuse: a set time after hitting the first surface. |
| `InertialFuse` | 5 | Inertial fuse: triggered by a sudden change of direction (e.g. a hit). |
| `AltitudeFuse` | 6 |  |
| `TimedFuse` | 7 |  |
| `GroundHit` | 8 | Hit the ground or water floor. |
| `ShotDown` | 9 | Destroyed by CIWS, flak or other interception. |
| `SquashHead` | 10 |  |
| `Era` | 11 | Set off by explosive reactive armour. |
| `TargetDistanceFuse` | 12 | CRAM "Distance from target" fuse: went off a set distance short of the target. |
| `ClusterSplit` | 13 | A CRAM cluster shell split into smaller shells, which detonate on their own later. |

## DumpedEvent

```csharp
public sealed class DumpedEvent : GameEvent
```

Materials were added to a resource dump.

Given by `Events.Resources.Dumped`.

**Properties**

- `WorldResourceDump Dump { get; }`  
  The dump. Game object.
- `Vector3d Position { get; }`
- `ObjectId Owner { get; }`
- `float Material { get; }`  
  Materials added.
- `float Energy { get; }`
- `bool IsNew { get; }`  
  True when a new dump was made, false when the materials joined a nearby dump of the same team.

Also has everything from [`GameEvent`](events.md#gameevent).

## DumpingEvent

```csharp
public sealed class DumpingEvent : CancellableEvent
```

A resource dump is about to be created. Change Material/Energy, or cancel.

Given by `Events.Resources.Dumping`.

**Properties**

- `Vector3d Position { get; }`  
  Where (universe coordinates).
- `ObjectId Owner { get; }`  
  The team the dump belongs to (its own team picks it up without the salvage multiplier).
- `float Material { get; set; }`
- `float Energy { get; set; }`

Also has everything from [`CancellableEvent`](events.md#cancellableevent).

## EventChannel\<TEvent>

```csharp
public sealed class EventChannel<TEvent> where TEvent : GameEvent
```

One kind of game event that mods can subscribe to, e.g. `Events.Blocks.Placed`. The game patch behind it is applied the first time any mod subscribes, so events nobody uses cost nothing.

```csharp
Events.Blocks.Placing.Subscribe("MyMod", e =>
{
    if (e.ItemName == "Lead Block") e.Cancel();
});
```

**Properties**

- `string Id { get; }`  
  Stable id, e.g. "Blocks.Placed".
- `EventSide Side { get; }`  
  Which machines raise this event in multiplayer.
- `EventThread Thread { get; }`  
  Which thread handlers run on (`EventThread.Main` unless the event's docs say otherwise).
- `string Description { get; }`
- `bool IsCancellable { get; }`  
  True for "...ing" events that handlers can cancel.
- `bool HasSubscribers { get; }`  
  True when at least one handler is subscribed.
- `int SubscriberCount { get; }`
- `bool IsAvailable { get; }`  
  False when the game code behind this event could not be found or patched in this game build (handlers are kept but never called). See FtdModApi_status.txt for the reason.

**Methods**

- `Registration Subscribe(string modId, Action<TEvent> handler, int priority = 0, bool ignoreCancelled = true, string name = null)`  
  Subscribes a handler.

  - `modId`: Your mod's id (logs, fault isolation, `EventChannel.UnsubscribeAll`).
  - `handler`: Called with the event. Keep it fast; some events happen often.
  - `priority`: When to run; see `EventPriority`. Lower runs first.
  - `ignoreCancelled`: When true (the default), the handler is skipped for events an earlier handler cancelled. Pass false to see cancelled events too (Spigot's default is the opposite).
  - `name`: Optional label for logs. Defaults to the handler's method name.
- `void UnsubscribeAll(string modId)`  
  Removes every handler a mod subscribed to this event.

## EventSide

```csharp
public enum EventSide
```

Which machines raise an event in multiplayer.

| Value | Number | Meaning |
|---|---|---|
| `Host` | 0 | Only the host (or the single-player game). Cancellable events are almost always host-only. |
| `All` | 1 | Every machine: the host and each client (for example, every client spawns its own copy of a craft). |
| `Local` | 2 | Only the machine of the player who did it (UI, build mode, input). |

## EventThread

```csharp
public enum EventThread
```

Which thread handlers run on.

| Value | Number | Meaning |
|---|---|---|
| `Main` | 0 | The game's main thread (safe to touch Unity objects and game state). |
| `Any` | 1 | Whatever thread the game is on, often one of its worker threads (AI weapon control, projectile maths). Used for cancellable events that must be answered immediately. Handlers must be fast and thread-safe, and must not touch Unity objects. |

## FactionEliminatedEvent

```csharp
public sealed class FactionEliminatedEvent : GameEvent
```

A faction is being eliminated.

Given by `Events.Campaign.FactionEliminated`.

**Properties**

- `InstanceFaction InstanceFaction { get; }`  
  The faction. Game object.
- `ObjectId Faction { get; }`
- `string FactionName { get; }`
- `int Territories { get; }`  
  Map squares it still held (they become neutral).
- `int Craft { get; }`  
  Craft it still had (they are deleted).

Also has everything from [`GameEvent`](events.md#gameevent).

## FleetEvent

```csharp
public sealed class FleetEvent : GameEvent
```

A fleet was created or is being removed.

Given by `Events.Campaign.FleetCreated`, `Events.Campaign.FleetRemoved`.

**Properties**

- `Fleet Fleet { get; }`  
  The fleet. Game object.
- `string Name { get; }`
- `ObjectId Faction { get; }`
- `string FactionName { get; }`

Also has everything from [`GameEvent`](events.md#gameevent).

## FleetOrderedEvent

```csharp
public sealed class FleetOrderedEvent : GameEvent
```

A fleet was given a move order.

Given by `Events.Campaign.FleetOrdered`.

**Properties**

- `Fleet Fleet { get; }`  
  The fleet ordered. Game object.
- `string Name { get; }`
- `ObjectId Faction { get; }`
- `Vector3d Destination { get; }`  
  Where to (universe coordinates); for a follow order, where the followed fleet was.
- `Fleet Follow { get; }`  
  The fleet to follow, or null for an order to a position. Game object.
- `string FollowName { get; }`
- `bool Queued { get; }`  
  True when added after its current orders; false when it replaces them.
- `bool ByAi { get; }`  
  True when an AI faction's strategic planner gave the order.
- `bool IsPlayerFleet { get; }`  
  True for a fleet of a player's faction.

Also has everything from [`GameEvent`](events.md#gameevent).

## FleetWaypointEvent

```csharp
public sealed class FleetWaypointEvent : GameEvent
```

A fleet reached a waypoint.

Given by `Events.Campaign.FleetWaypointReached`.

**Properties**

- `Fleet Fleet { get; }`  
  The fleet. Game object.
- `string Name { get; }`
- `ObjectId Faction { get; }`
- `bool HasMoreOrders { get; }`  
  True when it has another waypoint to go to; false when this was its last.
- `bool IsPlayerFleet { get; }`

Also has everything from [`GameEvent`](events.md#gameevent).

## FootLiftedEvent

```csharp
public sealed class FootLiftedEvent : GameEvent
```

A clampy foot let go.

Given by `Events.Walkers.FootLifted`.

**Properties**

- `ClampyFoot Foot { get; }`  
  The foot. Game object.
- `MainConstruct Construct { get; }`  
  The craft it belongs to. Game object.
- `string Name { get; }`
- `Vector3 Position { get; }`  
  Where it stood when it let go (world).
- `int Size { get; }`  
  Metres across (1 to 7).

Also has everything from [`GameEvent`](events.md#gameevent).

## FootPlantedEvent

```csharp
public sealed class FootPlantedEvent : GameEvent
```

A clampy foot took hold.

Given by `Events.Walkers.FootPlanted`.

**Properties**

- `ClampyFoot Foot { get; }`  
  The foot. Game object.
- `MainConstruct Construct { get; }`  
  The craft it belongs to. Game object.
- `string Name { get; }`
- `Vector3 Position { get; }`  
  Where it stands (world).
- `int Size { get; }`  
  Metres across (1 to 7).

Also has everything from [`GameEvent`](events.md#gameevent).

## GameEvent

```csharp
public abstract class GameEvent
```

Base class of every API game event.

**Properties**

- `static bool IsHost { get; }`  
  True on the host or in single player (false on a multiplayer client).

## GameFinishedEvent

```csharp
public sealed class GameFinishedEvent : GameEvent
```

Given by `Events.Session.GameFinished`.

**Properties**

- `ConditionHeader Result { get; }`  
  The game's result object. Game object.
- `bool PlayerWon { get; }`  
  True when the local player's faction won.
- `string OneLiner { get; }`  
  A one-line summary in the player's language, if the scenario has one.

Also has everything from [`GameEvent`](events.md#gameevent).

## GameLoadedEvent

```csharp
public sealed class GameLoadedEvent : GameEvent
```

Given by `Events.Session.Loaded`.

**Properties**

- `int Slot { get; }`
- `bool IsAdventure { get; }`

**Methods**

- `string Read(string modId)`  
  Your mod's data from this save, or null if it stored none. Same as `ModSaveData.Get`.

Also has everything from [`GameEvent`](events.md#gameevent).

## GameModeKind

```csharp
public enum GameModeKind
```

The kind of game mode a change leads to.

| Value | Number | Meaning |
|---|---|---|
| `Other` | 0 |  |
| `MainMenu` | 1 |  |
| `Designer` | 2 |  |
| `NewCampaign` | 3 | A new campaign. |
| `LoadSave` | 4 | Loading a saved campaign or adventure. |
| `Adventure` | 5 |  |
| `Story` | 6 |  |
| `Multiplayer` | 7 |  |
| `CustomBattle` | 8 |  |
| `Tutorial` | 9 |  |
| `WorldEditor` | 10 |  |

## GameQuittingEvent

```csharp
public sealed class GameQuittingEvent : GameEvent
```

Given by `Events.Session.Quitting`.

Also has everything from [`GameEvent`](events.md#gameevent).

## GameSavedEvent

```csharp
public sealed class GameSavedEvent : GameEvent
```

Given by `Events.Session.Saved`.

**Properties**

- `int Slot { get; }`
- `bool IsAutosave { get; }`
- `bool IsAdventure { get; }`
- `string SaveName { get; }`
- `string Folder { get; }`  
  The save's folder on disk (the mod save data file is in it).
- `bool ModDataWritten { get; }`  
  True when mod save data was written (false if no mod stored any, or writing failed).

Also has everything from [`GameEvent`](events.md#gameevent).

## GameSaveFailedEvent

```csharp
public sealed class GameSaveFailedEvent : GameEvent
```

The game refused or failed to save; the slot keeps the save it had.

Given by `Events.Session.SaveFailed`.

**Properties**

- `int Slot { get; }`
- `bool IsAdventure { get; }`
- `string SaveName { get; }`
- `string Problem { get; }`  
  The game's reason, in the player's language. May be empty.

Also has everything from [`GameEvent`](events.md#gameevent).

## GameSavingEvent

```csharp
public sealed class GameSavingEvent : GameEvent
```

Given by `Events.Session.Saving`.

**Properties**

- `int Slot { get; }`  
  The save slot.
- `bool IsAutosave { get; }`  
  True for campaign slot 29, which the game's developer shortcut uses. The game has no campaign autosave for players, and a player can pick slot 29 too, so don't rely on this.
- `bool IsAdventure { get; }`
- `string SaveName { get; }`

**Methods**

- `void Write(string modId, string data)`  
  Stores your mod's data in this save (replaces what you stored before). Same as `ModSaveData.Set`.

Also has everything from [`GameEvent`](events.md#gameevent).

## GameSpeedEvent

```csharp
public sealed class GameSpeedEvent : GameEvent
```

Given by `Events.Session.Paused`, `Events.Session.Unpaused`, `Events.Session.TimeScaleChanged`.

**Properties**

- `float OldTimeScale { get; }`  
  Unity time scale before (0 = paused, 1 = normal, below 1 = slow motion).
- `float NewTimeScale { get; }`

Also has everything from [`GameEvent`](events.md#gameevent).

## HackBreakReason

```csharp
public enum HackBreakReason
```

Why a hack ended without a capture.

| Value | Number | Meaning |
|---|---|---|
| `CableBroken` | 0 | The cable snapped (too long) or lost its grip. |
| `LauncherLost` | 1 | The launch pad or its missile controller was destroyed. |
| `AttackerGone` | 2 | The hacking craft was destroyed, scrapped or left play. |
| `TargetGone` | 3 | The target was destroyed, scrapped or left play. |
| `SideChanged` | 4 | One of the two changed sides. |

## HackBrokenEvent

```csharp
public sealed class HackBrokenEvent : HackEventBase
```

A hack ended without a capture.

Given by `Events.Hacking.Broken`.

**Properties**

- `HackBreakReason Reason { get; }`
- `float Progress { get; }`  
  How far it got, 0 to 1.

Also has everything from [`HackEventBase`](events.md#hackeventbase).

## HackCapturedEvent

```csharp
public sealed class HackCapturedEvent : HackEventBase
```

A craft was captured by hacking.

Given by `Events.Hacking.Captured`.

**Properties**

- `Force Force { get; }`  
  The captured force. Game object.
- `ObjectId OldTeam { get; }`
- `ObjectId NewTeam { get; }`

Also has everything from [`HackEventBase`](events.md#hackeventbase).

## HackCapturingEvent

```csharp
public sealed class HackCapturingEvent : CancellableEvent
```

A hack reached 100%. Cancellable.

Given by `Events.Hacking.Capturing`.

**Properties**

- `MainConstruct Attacker { get; }`  
  The craft whose missile carries the cable. Game object.
- `MainConstruct Target { get; }`  
  The craft about to be captured. Game object.
- `string AttackerName { get; }`
- `string TargetName { get; }`
- `Force Force { get; }`  
  The target's force. Game object.
- `ObjectId OldTeam { get; }`
- `ObjectId NewTeam { get; }`
- `float MaterialKept { get; set; }`  
  The share of its materials the craft still has after the capture, 0 to 1 (0.5 in the game). You can change it.

Also has everything from [`CancellableEvent`](events.md#cancellableevent).

## HackEventBase

```csharp
public abstract class HackEventBase : GameEvent
```

Common properties of the hacking events.

**Properties**

- `MainConstruct Attacker { get; }`  
  The craft whose missile carries the cable. Game object.
- `MainConstruct Target { get; }`  
  The craft being hacked. Game object.
- `Block LaunchPad { get; }`  
  The launch pad that fired the cable. Game object.
- `string AttackerName { get; }`
- `string TargetName { get; }`

Also has everything from [`GameEvent`](events.md#gameevent).

## HackLatchedEvent

```csharp
public sealed class HackLatchedEvent : HackEventBase
```

A hacking cable latched on.

Given by `Events.Hacking.Latched`.

Also has everything from [`HackEventBase`](events.md#hackeventbase).

## HackLatchingEvent

```csharp
public sealed class HackLatchingEvent : CancellableEvent
```

A hacking cable is about to latch on. Cancellable.

Given by `Events.Hacking.Latching`.

**Properties**

- `MainConstruct Attacker { get; }`  
  The craft whose missile carries the cable. Game object.
- `MainConstruct Target { get; }`  
  The craft it hit. Game object.
- `Block LaunchPad { get; }`  
  The launch pad that fired the cable. Game object.
- `string AttackerName { get; }`
- `string TargetName { get; }`

Also has everything from [`CancellableEvent`](events.md#cancellableevent).

## HackProgressEvent

```csharp
public sealed class HackProgressEvent : HackEventBase
```

A hack in progress.

Given by `Events.Hacking.Progressed`.

**Properties**

- `float Progress { get; }`  
  0 to 1; the craft is captured at 1.
- `float SecondsLeft { get; }`  
  Seconds until capture at the current strengths, if nothing holds the hack up.
- `float AttackStrength { get; }`  
  The attacker's hacking processing power.
- `float DefenceStrength { get; }`  
  The target's hacking defence processing power.
- `float TargetHealth { get; }`  
  Fraction of the target's blocks alive (0 to 1).
- `bool IsHeld { get; }`  
  True while the hack makes no progress.
- `bool TargetTooHealthy { get; }`  
  Held because the target is in too good a shape (above 80% in the game).
- `bool TooClose { get; }`  
  Held because the two craft are too close together (under 50 m in the game).

Also has everything from [`HackEventBase`](events.md#hackeventbase).

## HarvestedEvent

```csharp
public sealed class HarvestedEvent : GameEvent
```

Materials a craft harvested over the last second or so.

Given by `Events.Resources.Harvested`.

**Properties**

- `MainConstruct Construct { get; }`  
  The craft. Game object.
- `string Name { get; }`
- `ObjectId Team { get; }`
- `float Material { get; }`  
  Materials taken from the zone in this period.
- `float Seconds { get; }`  
  Length of the period in game seconds (about 1).
- `float PerSecond { get; }`  
  Materials per second.
- `MapResourceZone Zone { get; }`  
  The resource zone harvested. Game object.
- `string ZoneName { get; }`

Also has everything from [`GameEvent`](events.md#gameevent).

## ICancellable

```csharp
public interface ICancellable
```

An event that can be cancelled (Pre events, named "...ing": BlockPlacing, ConstructScrapping).

**Properties**

- `bool IsCancelled { get; set; }`  
  True when a handler cancelled the action. Handlers can also set it back to false.

## IncomingProjectileEvent

```csharp
public sealed class IncomingProjectileEvent : GameEvent
```

A craft spotted an incoming projectile.

Given by `Events.Detection.IncomingProjectile`.

**Properties**

- `MainConstruct Construct { get; }`  
  The craft that saw it. Game object.
- `string Name { get; }`
- `IProjectile Projectile { get; }`  
  The projectile (pooled: it is reused once it is gone, so don't keep it). Game object.
- `ProjectileKind Kind { get; }`
- `bool IsMissile { get; }`
- `Vector3 Position { get; }`  
  Where it was when spotted (game world).

Also has everything from [`GameEvent`](events.md#gameevent).

## KeyBindEvent

```csharp
public sealed class KeyBindEvent : GameEvent
```

A mod keybind was pressed or released.

Given by `Events.Input.KeyPressed`, `Events.Input.KeyReleased`.

**Properties**

- `KeyBind Bind { get; }`
- `KeyCombo Combo { get; }`  
  The combination that was used.
- `bool Pressed { get; }`  
  True for KeyPressed, false for KeyReleased.

Also has everything from [`GameEvent`](events.md#gameevent).

## LuaErrorEvent

```csharp
public sealed class LuaErrorEvent : GameEvent
```

A Lua box's script stopped with an error.

Given by `Events.Lua.ScriptError`.

**Properties**

- `LuaBox Box { get; }`  
  The Lua box. Game object.
- `MainConstruct Construct { get; }`  
  The craft it is on.
- `string Name { get; }`
- `string Message { get; }`  
  The error, as shown in the Lua box.
- `bool WhileLoading { get; }`  
  True for an error loading the code (syntax), false for one while it ran.

Also has everything from [`GameEvent`](events.md#gameevent).

## LuaLogEvent

```csharp
public sealed class LuaLogEvent : GameEvent
```

A Lua script logged a message.

Given by `Events.Lua.Logged`.

**Properties**

- `MainConstruct Construct { get; }`  
  The craft whose Lua box logged it.
- `string Name { get; }`
- `string Message { get; }`
- `bool ToHud { get; }`  
  True for I:LogToHud, false for I:Log.

Also has everything from [`GameEvent`](events.md#gameevent).

## MissileDetonatedEvent

```csharp
public sealed class MissileDetonatedEvent : GameEvent
```

Given by `Events.Missiles.Detonated`.

**Properties**

- `Missile Missile { get; }`
- `DetonationCause Cause { get; }`
- `AllConstruct Target { get; }`  
  The construct it hit or triggered on, if any.
- `Vector3 Position { get; }`  
  Where it detonated (world position).
- `bool IsArmed { get; }`  
  False when the warhead wasn't armed yet (or safety was on): the missile is removed without exploding.
- `LaunchpadAbstract Launcher { get; }`  
  The launcher it came from (may be null if that block is gone).

Also has everything from [`GameEvent`](events.md#gameevent).

## MissileLaunchedEvent

```csharp
public sealed class MissileLaunchedEvent : GameEvent
```

Given by `Events.Missiles.Launched`.

**Properties**

- `LaunchpadAbstract Launcher { get; }`  
  The launch pad (gantry, launcher block). Game object.
- `Missile Missile { get; }`
- `Missile MirvParent { get; }`  
  For a MIRV warhead, the missile it split from; otherwise null.
- `bool IsMirvWarhead { get; }`
- `IDamageLogger Gunner { get; }`
- `MainConstruct MainConstruct { get; }`

Also has everything from [`GameEvent`](events.md#gameevent).

## MissileReloadedEvent

```csharp
public sealed class MissileReloadedEvent : GameEvent
```

Given by `Events.Missiles.Reloaded`.

**Properties**

- `LaunchpadAbstract Launcher { get; }`
- `MainConstruct MainConstruct { get; }`

Also has everything from [`GameEvent`](events.md#gameevent).

## ModeChangeEvent

```csharp
public sealed class ModeChangeEvent : GameEvent
```

Given by `Events.Session.ModeChanging`, `Events.Session.ModeChanged`.

**Properties**

- `ModeChangeSequence Sequence { get; }`  
  The game's change-sequence object (its type says what is being loaded). May be null.
- `GameModeKind Mode { get; }`  
  What the change leads to.
- `string SequenceName { get; }`  
  The game's name for the change, e.g. "DesignerLoadRequest".

Also has everything from [`GameEvent`](events.md#gameevent).

## OffscreenBattleEvent

```csharp
public sealed class OffscreenBattleEvent : GameEvent
```

An AI-vs-AI battle started or ended.

Given by `Events.Campaign.OffscreenBattleStarted`, `Events.Campaign.OffscreenBattleEnded`.

**Properties**

- `IReadOnlyList<Fleet> Fleets { get; }`  
  Started: the attacker then the defender. Ended: the fleets still in the battle (the winners). Game objects.

Also has everything from [`GameEvent`](events.md#gameevent).

## OffscreenForceKilledEvent

```csharp
public sealed class OffscreenForceKilledEvent : GameEvent
```

A craft was destroyed in an AI-vs-AI battle.

Given by `Events.Campaign.OffscreenForceKilled`.

**Properties**

- `Force Force { get; }`  
  The craft (out of play). Game object.
- `string Name { get; }`
- `ObjectId Faction { get; }`
- `Force Killer { get; }`  
  The craft that destroyed it (its fleet usually takes the resources at once). May be null. Game object.
- `ObjectId KillerFaction { get; }`

Also has everything from [`GameEvent`](events.md#gameevent).

## PlacingKind

```csharp
public enum PlacingKind
```

What a `BlockPlacingEvent` is placing.

| Value | Number | Meaning |
|---|---|---|
| `Block` | 0 | A normal block. |
| `Replace` | 1 | Replacing the block already at the position, or refitting armour. Cancelling keeps the old block. |
| `Subconstruct` | 2 | A turret, spin block or other block that creates a subconstruct. |
| `SavedSubobject` | 3 | A saved sub-object with everything on it, or a leg from the gait driver's "Add legs". One event for the whole thing (`BlockPlacingEvent.Subobject`); its blocks don't raise events of their own. |

## PlayerBuildingEvent

```csharp
public sealed class PlayerBuildingEvent : CancellableEvent
```

A player is about to build a design from the map. Cancellable.

Given by `Events.Campaign.PlayerBuilding`.

**Properties**

- `string DesignName { get; }`
- `Blueprint Blueprint { get; }`  
  The design. Game object: don't change it.
- `FactionObjectId DesignId { get; }`  
  The faction design's id, when it is one (not valid for a design from the player's own files).
- `Force Beside { get; }`  
  The craft it is built beside; it joins that craft's fleet. Game object.
- `Fleet Fleet { get; }`
- `ObjectId Faction { get; }`
- `Vector3 PositionInFleet { get; }`  
  Where it goes, relative to the fleet.
- `float Cost { get; }`  
  Material cost of the whole design (worked out on first use).
- `string Reason { get; set; }`  
  Shown to the player when you cancel. Optional.

Also has everything from [`CancellableEvent`](events.md#cancellableevent).

## PlayerBuiltEvent

```csharp
public sealed class PlayerBuiltEvent : GameEvent
```

A player built a design from the map.

Given by `Events.Campaign.PlayerBuilt`.

**Properties**

- `Force Force { get; }`  
  The new craft: a dead blueprint for now. Game object.
- `string Name { get; }`
- `Force Beside { get; }`
- `Blueprint Blueprint { get; }`
- `Fleet Fleet { get; }`
- `ObjectId Faction { get; }`

Also has everything from [`GameEvent`](events.md#gameevent).

## PlayerEvent

```csharp
public class PlayerEvent : GameEvent
```

An event about one player.

Given by `Events.Players.Added`, `Events.Players.Removed`, `Events.Players.AvatarSpawned`.

**Properties**

- `PlayerSetupBase Player { get; }`  
  The game's player object (may be null if the game couldn't tell which player). Game object.
- `string Name { get; }`  
  The player's display name in multiplayer; "Local player" in single player.
- `bool IsLocal { get; }`  
  True for the player on this machine.
- `ObjectId Team { get; }`

Also has everything from [`GameEvent`](events.md#gameevent).

## PrefabPlacedEvent

```csharp
public sealed class PrefabPlacedEvent : GameEvent
```

Given by `Events.Players.PrefabPlaced`.

**Properties**

- `Blueprint Prefab { get; }`
- `string PrefabName { get; }`  
  The prefab's name, or null when it has none (a copied selection that was never saved as a prefab).
- `AllConstruct Construct { get; }`
- `Vector3i LocalPosition { get; }`
- `ObjectId Team { get; }`
- `int BlocksPlaced { get; }`  
  How many blocks the prefab placed, mirrored copies included.
- `int BlocksOnMirrorTwins { get; }`  
  How many of `PrefabPlacedEvent.BlocksPlaced` went onto the mirror twin of `PrefabPlacedEvent.Construct` (pasting on a turret, spin block or piston with the build mirror on also builds on the one on the other side).

Also has everything from [`GameEvent`](events.md#gameevent).

## PrefabPlacingEvent

```csharp
public sealed class PrefabPlacingEvent : CancellableEvent
```

Given by `Events.Players.PrefabPlacing`.

**Properties**

- `Blueprint Prefab { get; }`  
  The prefab's blueprint. Game object.
- `string PrefabName { get; }`  
  The prefab's name, or null when it has none (a copied selection that was never saved as a prefab).
- `AllConstruct Construct { get; }`  
  The construct it is being placed on.
- `Vector3i LocalPosition { get; }`
- `ObjectId Team { get; }`

Also has everything from [`CancellableEvent`](events.md#cancellableevent).

## ProjectileDamagedEvent

```csharp
public sealed class ProjectileDamagedEvent : GameEvent
```

Given by `Events.Projectiles.Damaged`.

**Properties**

- `Projectile Projectile { get; }`  
  The missile or shell (pooled shells may be reused by the time handlers run).
- `ProjectileKind Kind { get; }`
- `bool IsMissile { get; }`
- `float HealthBefore { get; }`
- `float HealthAfter { get; }`
- `bool Destroyed { get; }`  
  True when this damage destroys it (using the game's thresholds for missiles and shells).
- `IDamageLogger Attacker { get; }`  
  Who shot it (for interception credit). May be null.

Also has everything from [`GameEvent`](events.md#gameevent).

## ProjectileDetonatedEvent

```csharp
public sealed class ProjectileDetonatedEvent : GameEvent
```

Given by `Events.Projectiles.Detonated`.

**Properties**

- `Projectile Projectile { get; }`  
  The shell. Pooled: by the time handlers run it may already be reused for another shot, so read what you need here.
- `ProjectileKind Kind { get; }`
- `DetonationReason Reason { get; }`
- `AllConstruct Target { get; }`  
  The construct it detonated on or in, if any.
- `Block Block { get; }`  
  The block it detonated on, if the game passed one.
- `Vector3 Position { get; }`
- `IDamageLogger Gunner { get; }`

Also has everything from [`GameEvent`](events.md#gameevent).

## ProjectileHitEvent

```csharp
public sealed class ProjectileHitEvent : GameEvent
```

Given by `Events.Projectiles.Hit`.

**Properties**

- `IDamageable Target { get; }`  
  What was hit: a block, or a munition (missile or shell) when CIWS or flak hits it.
- `Block Block { get; }`  
  The block hit (null when the target isn't a block).
- `AllConstruct Construct { get; }`  
  The construct the target belongs to (null for munitions).
- `MainConstruct MainConstruct { get; }`
- `bool IsMunitionTarget { get; }`  
  True when the target is a missile or shell in flight.
- `float HealthBefore { get; }`
- `float HealthAfter { get; }`
- `float DamageDone { get; }`  
  Health the hit removed.
- `bool IsKill { get; }`  
  True when this hit destroyed the target (the killing blow), using the game's own death thresholds.
- `float KineticBefore { get; }`  
  The projectile's kinetic damage before and after the hit (what it has left to penetrate further).
- `float KineticAfter { get; }`
- `float ArmourPiercing { get; }`
- `IDamageLogger Gunner { get; }`
- `Vector3 Position { get; }`  
  Where it hit (world position).
- `int ProjectileId { get; }`  
  The projectile's id (the same for every hit by one shell).

Also has everything from [`GameEvent`](events.md#gameevent).

## ProjectileKind

```csharp
public enum ProjectileKind
```

What kind of munition a projectile is.

| Value | Number | Meaning |
|---|---|---|
| `Other` | 0 |  |
| `Aps` | 1 |  |
| `Cram` | 2 |  |
| `Simple` | 3 | Simple weapon shell or bullet. |
| `Missile` | 4 |  |

## RelationsChangedEvent

```csharp
public sealed class RelationsChangedEvent : GameEvent
```

Two factions' relationship changed.

Given by `Events.Campaign.RelationsChanged`.

**Properties**

- `ObjectId FactionA { get; }`
- `ObjectId FactionB { get; }`
- `string FactionAName { get; }`
- `string FactionBName { get; }`
- `float OldValue { get; }`  
  Relationship before (-100..100).
- `float NewValue { get; }`  
  Relationship after (-100..100).
- `float Change { get; }`
- `bool AtWar { get; }`  
  At war now (below 0).
- `bool WarStarted { get; }`  
  This change started a war.
- `bool WarEnded { get; }`  
  This change ended a war.
- `bool AllianceFormed { get; }`  
  This change made them allies (above 50).
- `bool AllianceEnded { get; }`  
  This change ended their alliance.
- `bool InvolvesPlayer { get; }`  
  True when one side is the local player's faction.

Also has everything from [`GameEvent`](events.md#gameevent).

## RequestSource

```csharp
public enum RequestSource
```

Who asked to put a force into or out of play.

| Value | Number | Meaning |
|---|---|---|
| `Player` | 0 |  |
| `Game` | 1 |  |
| `Server` | 2 | A multiplayer client's request, handled on the host. |

## ResourceGainSource

```csharp
public enum ResourceGainSource
```

Where gained resources came from.

| Value | Number | Meaning |
|---|---|---|
| `Salvage` | 0 | Destroying blocks of a craft (salvage reward to the craft or faction that did it). |
| `DumpPickup` | 1 | A craft picking up a resource dump. |

## ResourcesGainedEvent

```csharp
public sealed class ResourcesGainedEvent : GameEvent
```

Resources that were given to a store: the amounts actually added.

Given by `Events.Resources.Gained`.

**Properties**

- `IResourceStore Store { get; }`  
  The store that received: a craft's store or a faction's commodity store. Game object.
- `ObjectId Team { get; }`
- `Force Force { get; }`  
  The craft whose store this is, or null for a faction store.
- `float Material { get; }`  
  Materials added (after the multiplier and the storage limit).
- `float Energy { get; }`  
  Energy added.
- `ObjectId SourceTeam { get; }`
- `bool IsOwnTeam { get; }`
- `Vector3d Position { get; }`
- `ResourceGainSource Source { get; }`

Also has everything from [`GameEvent`](events.md#gameevent).

## ResourcesGainingEvent

```csharp
public sealed class ResourcesGainingEvent : CancellableEvent
```

Resources about to be given to a store. Change Material/Energy, or cancel.

Given by `Events.Resources.Gaining`.

**Properties**

- `IResourceStore Store { get; }`  
  The store receiving: a craft's store or a faction's commodity store. Game object.
- `ObjectId Team { get; }`  
  The team of the store receiving.
- `Force Force { get; }`  
  The craft whose store this is, or null for a faction store.
- `float Material { get; set; }`  
  Materials, before the campaign's salvage multiplier.
- `float Energy { get; set; }`  
  Energy (usually 0).
- `ObjectId SourceTeam { get; }`  
  The team the resources came from (the destroyed craft's team, or the dump's).
- `bool IsOwnTeam { get; }`  
  True when the resources came from the receiver's own team (no salvage multiplier).
- `Vector3d Position { get; }`  
  Where the block was destroyed or the dump lies (universe coordinates).
- `ResourceGainSource Source { get; }`

Also has everything from [`CancellableEvent`](events.md#cancellableevent).

## ScrapKind

```csharp
public enum ScrapKind
```

What happens to a scrapped craft.

| Value | Number | Meaning |
|---|---|---|
| `Destroy` | 0 | The craft is removed. |
| `KeepWreck` | 1 | The craft is scrapped but its wreck is kept. |
| `KeepAsDeadBlueprint` | 2 | Campaign: the craft is kept as a dead blueprint (repairable later). |

## SeatEnteringEvent

```csharp
public sealed class SeatEnteringEvent : CancellableEvent
```

Given by `Events.Players.SeatEntering`.

**Properties**

- `PlayerSetupBase Player { get; }`
- `Chair Seat { get; }`
- `MainConstruct Construct { get; }`

Also has everything from [`CancellableEvent`](events.md#cancellableevent).

## SeatEvent

```csharp
public sealed class SeatEvent : PlayerEvent
```

Given by `Events.Players.SeatEntered`, `Events.Players.SeatLeft`.

**Properties**

- `Chair Seat { get; }`  
  The seat block (cockpit, chair).
- `MainConstruct Construct { get; }`  
  The craft the seat is on.

Also has everything from [`PlayerEvent`](events.md#playerevent).

## ShieldHitEvent

```csharp
public sealed class ShieldHitEvent : GameEvent
```

A projectile hit a shield. Not cancellable, but `ShieldHitEvent.Reflects` can be changed.

Given by `Events.Projectiles.ShieldHit`.

**Properties**

- `ShieldProjector Shield { get; }`  
  The shield projector. Read-only use only: this runs on a worker thread.
- `float AngleOfIncidence { get; }`  
  Angle between the projectile and the shield, in degrees.
- `float ProjectileDiameterMm { get; }`  
  The projectile's diameter in millimetres. Bigger shells are harder to reflect.
- `float ReflectionChance { get; }`  
  The game's chance (0 to 1) of reflecting this projectile, from its diameter, the angle and the shield's strength.
- `bool GameReflects { get; }`  
  What the game rolled.
- `bool Reflects { get; set; }`  
  Whether the projectile is reflected. Set it to override the game's roll.

Also has everything from [`GameEvent`](events.md#gameevent).

## SubconstructAddedEvent

```csharp
public sealed class SubconstructAddedEvent : ConstructEventBase
```

Given by `Events.Constructs.SubconstructAdded`.

**Properties**

- `SubConstruct Subconstruct { get; }`  
  The turret, spin block or piston subconstruct.
- `AllConstruct Parent { get; }`  
  The construct it sits on (the craft, or another subconstruct).
- `bool IsNewPlacement { get; }`  
  True when a player just placed it, on its own or as part of a saved sub-object or the gait driver's legs; false when it was created while a craft spawned from its blueprint.

Also has everything from [`ConstructEventBase`](events.md#constructeventbase).

## SubconstructRemovedEvent

```csharp
public sealed class SubconstructRemovedEvent : ConstructEventBase
```

Given by `Events.Constructs.SubconstructRemoved`.

**Properties**

- `SubConstruct Subconstruct { get; }`
- `AllConstruct Parent { get; }`

Also has everything from [`ConstructEventBase`](events.md#constructeventbase).

## SupplyTransfer

```csharp
public sealed class SupplyTransfer
```

One supply-group member's change in a transfer run.

**Properties**

- `Force Force { get; }`  
  The craft (or other supply member; null if it is not a craft). Game object.
- `string Name { get; }`
- `ObjectId Team { get; }`
- `double Material { get; }`  
  Materials received (positive) or sent (negative).
- `double Energy { get; }`  
  Energy received (positive) or sent (negative).

## TerritoryChangeCause

```csharp
public enum TerritoryChangeCause
```

Why a map square changed owner.

| Value | Number | Meaning |
|---|---|---|
| `Other` | 0 | Not known (map editor, cheats, a multiplayer client applying the host's change). |
| `Captured` | 1 | A fleet finished capturing it. |
| `CutOff` | 2 | Cut off from its faction's HQ, so it became neutral. The game no longer does this: since 4.4.4, territory that is cut off stays with its owner, so this cause is never reported. Kept so existing mods still compile. |
| `FactionEliminated` | 3 | Its faction lost its last HQ. |

## TerritoryChangedEvent

```csharp
public sealed class TerritoryChangedEvent : GameEvent
```

A map square changed owner.

Given by `Events.Campaign.TerritoryChanged`.

**Properties**

- `MapBoardSection Section { get; }`
- `int East { get; }`
- `int North { get; }`
- `ObjectId OldOwner { get; }`
- `ObjectId NewOwner { get; }`
- `string OldOwnerName { get; }`
- `string NewOwnerName { get; }`
- `bool BecameNeutral { get; }`
- `bool InvolvesPlayer { get; }`  
  True when the local player's faction gained or lost this square.
- `TerritoryChangeCause Cause { get; }`  
  Why it changed. Only known on the host.

Also has everything from [`GameEvent`](events.md#gameevent).

## TerritoryChangingEvent

```csharp
public sealed class TerritoryChangingEvent : TerritoryEventBase
```

A map square is about to change owner. Give it to someone else with `TerritoryChangingEvent.SetNewOwner`, or cancel.

Given by `Events.Campaign.TerritoryChanging`.

**Methods**

- `void SetNewOwner(ObjectId faction)`  
  Gives the square to another faction instead (an invalid id makes it neutral).

Also has everything from [`TerritoryEventBase`](events.md#territoryeventbase).

## TerritoryEventBase

```csharp
public abstract class TerritoryEventBase : CancellableEvent
```

Shared members of the territory events.

**Properties**

- `MapBoardSection Section { get; }`  
  The map square. Game object.
- `int East { get; }`  
  The square's map coordinates.
- `int North { get; }`
- `ObjectId OldOwner { get; }`  
  The faction that owned it (not valid when it was neutral).
- `ObjectId NewOwner { get; set; }`  
  The faction that gets it (not valid when it becomes neutral).
- `string OldOwnerName { get; }`
- `string NewOwnerName { get; }`
- `bool BecomesNeutral { get; }`  
  True when the square becomes neutral.
- `TerritoryChangeCause Cause { get; }`
- `bool IsResourceZone { get; }`  
  True when the square has a resource zone.
- `string AreaName { get; }`  
  The name of the area the square belongs to, if any.

Also has everything from [`CancellableEvent`](events.md#cancellableevent).

## TickEvent

```csharp
public sealed class TickEvent : GameEvent
```

A timed tick. The same object is reused for every tick, so don't keep it.

Given by `Events.Ticks.Frame`, `Events.Ticks.PhysicsStep`, `Events.Ticks.EveryQuarterSecond`, `Events.Ticks.EveryHalfSecond`, `Events.Ticks.EverySecond`, `Events.Ticks.EveryTwoSeconds`, `Events.Ticks.EveryFourSeconds`, `Events.Ticks.EveryFiveSeconds`, `Events.Ticks.EveryMinute`.

**Properties**

- `ITimeStep TimeStep { get; }`  
  The game's time step for this tick.
- `float DeltaTime { get; }`  
  Seconds since the previous tick of this kind (game time).

Also has everything from [`GameEvent`](events.md#gameevent).

## TransferredEvent

```csharp
public sealed class TransferredEvent : GameEvent
```

A supply-group transfer run: every member whose stock changed.

Given by `Events.Resources.Transferred`.

**Properties**

- `IReadOnlyList<SupplyTransfer> Changes { get; }`

Also has everything from [`GameEvent`](events.md#gameevent).

## VictoryAssessingEvent

```csharp
public sealed class VictoryAssessingEvent : CancellableEvent
```

The game checked for a winner. Cancellable.

Given by `Events.Campaign.VictoryAssessing`.

**Properties**

- `ConditionHeader GameResult { get; }`  
  What the game found, or null when nobody has won or lost.
- `ConditionHeader Result { get; set; }`  
  The result to use; null to play on. Game object: to change it, use `VictoryAssessingEvent.EndGame` or set a new one.

**Methods**

- `void EndGame(ObjectId faction, bool wins, string title, string text)`  
  Ends the game with a win or a loss for one faction. It no longer counts for the leaderboard.

  - `faction`: The faction that wins or loses.
  - `wins`: True for a victory, false for a defeat.
  - `title`: One line, such as "Convoy delivered".
  - `text`: The text on the victory screen.

Also has everything from [`CancellableEvent`](events.md#cancellableevent).

## WalkerBalanceEvent

```csharp
public sealed class WalkerBalanceEvent : GameEvent
```

A walker lost or regained its balance.

Given by `Events.Walkers.LostBalance`, `Events.Walkers.RegainedBalance`.

**Properties**

- `MainConstruct Construct { get; }`  
  The craft. Game object.
- `string Name { get; }`
- `bool IsFalling { get; }`  
  True for `Walkers.LostBalance`, false for `Walkers.RegainedBalance`.
- `int LegsDown { get; }`  
  How many of its legs had a foot on the ground at that moment.

Also has everything from [`GameEvent`](events.md#gameevent).

## WeaponEventBase

```csharp
public abstract class WeaponEventBase : GameEvent
```

Common properties of weapon events.

**Constructors**

- `protected WeaponEventBase(ConstructableWeapon weapon)`

**Properties**

- `ConstructableWeapon Weapon { get; }`  
  The weapon block (firing piece, launcher controller, laser combiner, ...). Game object.
- `WeaponKind Kind { get; }`
- `MainConstruct MainConstruct { get; }`  
  The craft the weapon is on.

Also has everything from [`GameEvent`](events.md#gameevent).

## WeaponFiredEvent

```csharp
public sealed class WeaponFiredEvent : WeaponEventBase
```

Given by `Events.Weapons.Fired`.

**Properties**

- `IDamageLogger Gunner { get; }`
- `int WeaponSlot { get; }`

Also has everything from [`WeaponEventBase`](events.md#weaponeventbase).

## WeaponFiringEvent

```csharp
public sealed class WeaponFiringEvent : CancellableEvent
```

Given by `Events.Weapons.Firing`.

**Properties**

- `ConstructableWeapon Weapon { get; }`
- `WeaponKind Kind { get; }`
- `MainConstruct MainConstruct { get; }`  
  The craft the weapon is on.
- `IDamageLogger Gunner { get; }`  
  Who gets the credit for hits. May be null.
- `int WeaponSlot { get; }`  
  The weapon slot being fired (0 = all).
- `bool ForceFire { get; }`  
  True when the player or a script forced the shot regardless of aim.

Also has everything from [`CancellableEvent`](events.md#cancellableevent).

## WeaponKind

```csharp
public enum WeaponKind
```

The game's weapon families, as the API sees them.

| Value | Number | Meaning |
|---|---|---|
| `Other` | 0 |  |
| `Aps` | 1 | Advanced cannon firing piece. |
| `Cram` | 2 | CRAM cannon firing piece. |
| `Missile` | 3 | Missile launcher controller (all its tubes). |
| `Laser` | 4 |  |
| `ParticleCannon` | 5 |  |
| `Plasma` | 6 |  |
| `Flamer` | 7 |  |
| `Simple` | 8 | Simple and custom simple cannons, guns and similar. |

## WindowEvent

```csharp
public class WindowEvent : GameEvent
```

A window opened or closed.

Given by `Events.Ui.WindowOpened`, `Events.Ui.WindowClosed`.

**Properties**

- `IGui_GuiSystem Window { get; }`  
  The window. Game object.
- `string TypeName { get; }`  
  The window's class name, e.g. "AiControlUi" (stable across languages; use it to recognise windows).
- `object Focus { get; }`  
  What the window is about (a block, a craft, a fleet...), or null. For WindowClosed, what it showed before it closed. Some windows set it only after opening, so it can be null in WindowOpened. Game object.
- `Block Block { get; }`  
  The block the window is about, or null.

**Methods**

- `bool Is<T>() where T : class`  
  True when the window is of this type (or derives from it).

Also has everything from [`GameEvent`](events.md#gameevent).

## WindowOpeningEvent

```csharp
public sealed class WindowOpeningEvent : CancellableEvent
```

A window is about to open. Cancellable.

Given by `Events.Ui.WindowOpening`.

**Properties**

- `IGui_GuiSystem Window { get; }`
- `string TypeName { get; }`
- `GuiActivateType ActivateType { get; }`  
  How it is being opened (replacing other windows, stacked on top, ...).
- `object Focus { get; }`
- `Block Block { get; }`

**Methods**

- `bool Is<T>() where T : class`

Also has everything from [`CancellableEvent`](events.md#cancellableevent).
