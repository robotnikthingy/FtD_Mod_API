<!-- Written by RunApiDocs.ps1 from the XML comments in FtdModApi/. Edit the comments, not this file. -->

# API reference

Every public type and member of FtdModApi 0.30.1. New to the API? Start with [Getting started](../getting-started.md).

| Page | What is in it |
|---|---|
| [Core](core.md) | Entry point, feature checks, logging, and the modifier pipelines everything else uses. |
| [Damage](damage.md) | Change projectiles, explosions and the damage blocks take. |
| [Blocks](blocks.md) | Block health, armour class and stopping power. |
| [Tunables and settings](tunables.md) | The game's balance values, your mod's own values, and the in-game settings menu. |
| [Content](content.md) | Hide or replace blocks, stable content ids, and new APS shell parts. |
| [APS, CRAM and missiles](weapons.md) | Shell stats, loaders, gauge cap, payloads, CRAM pellets, and missile parts. |
| [Game systems](systems.md) | Hacking, walkers, smoke, detection, supply lines and the Problems tab. |
| [Events](events.md) | Every event, and the object each one gives your handler. |
| [Craft data and modules](craft-data.md) | Keep your mod's data on a craft. |
| [Breadboards, Lua and keybinds](breadboards-lua-input.md) | Breadboard components, Lua functions and rebindable keys. |
| [ModNet](modnet.md) | Messages between the host and clients in multiplayer. |
| [Tooling](tooling.md) | The patch checker. Most mods never need this page. |

## All types

| Type | Page | Summary |
|---|---|---|
| [`AiFiringChangedEvent`](events.md#aifiringchangedevent) | Events | A mainframe's firing mode changed. |
| [`AiMovementChangedEvent`](events.md#aimovementchangedevent) | Events | A mainframe's movement mode changed. |
| [`AiNodeEventBase`](events.md#ainodeeventbase) | Events | Shared members of AI mainframe events. |
| [`AiPrimaryTargetEvent`](events.md#aiprimarytargetevent) | Events | An AI mainframe changed its primary target. |
| [`AiRoutineChangedEvent`](events.md#airoutinechangedevent) | Events | A mainframe's selected behaviour or manoeuvre changed. |
| [`AiTargetEvent`](events.md#aitargetevent) | Events | An AI mainframe started or stopped tracking a target. |
| [`ApiDamageType`](damage.md#apidamagetype) | Damage | The kind of damage, independent of the game's internal enum so mods keep compiling across updates. |
| [`ApiEvent<TArgs>`](core.md#apieventtargs) | Core | A notification that something happened. |
| [`ApiPlugin`](core.md#apiplugin) | Core | The plugin FtD's PluginLoader instantiates. |
| [`ApsApi`](weapons.md#apsapi) | APS, CRAM and missiles | Hooks into the advanced cannon (APS). |
| [`ApsGauge`](weapons.md#apsgauge) | APS, CRAM and missiles | The APS gauge cap (500 mm in the game). |
| [`ApsLoaderContext`](weapons.md#apsloadercontext) | APS, CRAM and missiles | One APS loader's timing while modifiers run. |
| [`ApsLoaderKind`](weapons.md#apsloaderkind) | APS, CRAM and missiles | Which kind of APS loader a `ApsLoaderContext` is about. |
| [`ApsPayload`](weapons.md#apspayload) | APS, CRAM and missiles | A payload of your own for an APS shell part: code that runs when the shell detonates. |
| [`ApsPayloadHit`](weapons.md#apspayloadhit) | APS, CRAM and missiles | A detonating shell. |
| [`ApsPayloads`](weapons.md#apspayloads) | APS, CRAM and missiles | Game-equivalent numbers for payload strengths, and the payload hooks. |
| [`ApsPayloadShell`](weapons.md#apspayloadshell) | APS, CRAM and missiles | A shell design that carries a modded payload part. |
| [`ApsPayloadStat`](weapons.md#apspayloadstat) | APS, CRAM and missiles | One row in the ammo customiser's stats tab. |
| [`ApsShellContext`](weapons.md#apsshellcontext) | APS, CRAM and missiles | One APS shell design's stats while modifiers run. |
| [`ApsShellFiredEvent`](events.md#apsshellfiredevent) | Events |  |
| [`ArmourClassContext`](blocks.md#armourclasscontext) | Blocks | The armour class of one block, as the game is about to use it (damage, explosion resistance, the block tooltip). |
| [`AvatarDiedEvent`](events.md#avatardiedevent) | Events | A player's character died or was removed. |
| [`BattleCancelledEvent`](events.md#battlecancelledevent) | Events | A battle was cancelled during setup. |
| [`BattleEndedEvent`](events.md#battleendedevent) | Events | A battle ended. |
| [`BattlePreparingEvent`](events.md#battlepreparingevent) | Events | A battle's setup phase began. |
| [`BattleStartedEvent`](events.md#battlestartedevent) | Events | A battle began. |
| [`BlockadeEvent`](events.md#blockadeevent) | Events | A fleet became blockaded or stopped being blockaded. |
| [`BlockApi`](blocks.md#blockapi) | Blocks | Hooks into block properties. |
| [`BlockDamageContext`](damage.md#blockdamagecontext) | Damage | Damage about to be dealt to one block. |
| [`BlockDamagedArgs`](damage.md#blockdamagedargs) | Damage | A block just lost health. |
| [`BlockDestroyedEvent`](events.md#blockdestroyedevent) | Events |  |
| [`BlockEventBase`](events.md#blockeventbase) | Events | Common properties of events about one block. |
| [`BlockInteractedEvent`](events.md#blockinteractedevent) | Events | The local player interacted with a block. |
| [`BlockInteractingEvent`](events.md#blockinteractingevent) | Events | The local player is about to interact with a block. |
| [`BlockPlacedEvent`](events.md#blockplacedevent) | Events |  |
| [`BlockPlacingEvent`](events.md#blockplacingevent) | Events |  |
| [`BlockRemovedEvent`](events.md#blockremovedevent) | Events |  |
| [`BlockRemovingEvent`](events.md#blockremovingevent) | Events |  |
| [`BlockRepairedEvent`](events.md#blockrepairedevent) | Events |  |
| [`BreadboardComponentInfo`](breadboards-lua-input.md#breadboardcomponentinfo) | Breadboards, Lua and keybinds | A registered mod breadboard component. |
| [`BreadboardComponents`](breadboards-lua-input.md#breadboardcomponents) | Breadboards, Lua and keybinds | Mod components for players' breadboards. |
| [`BreadboardKind`](breadboards-lua-input.md#breadboardkind) | Breadboards, Lua and keybinds | The kind of breadboard a component is on. |
| [`BreadboardKinds`](breadboards-lua-input.md#breadboardkinds) | Breadboards, Lua and keybinds | Which breadboards a mod component can be placed on. |
| [`BreadboardSetting`](breadboards-lua-input.md#breadboardsetting) | Breadboards, Lua and keybinds | A setting of a mod breadboard component, saved with the craft. |
| [`BuildModeEvent`](events.md#buildmodeevent) | Events | The local player entered or left build mode. |
| [`BuildProblemReport`](systems.md#buildproblemreport) | Game systems | One run of the problem checks on a craft. |
| [`BuildProblems`](systems.md#buildproblems) | Game systems | Adds a mod's own warnings and errors to the game's Problems tab (vehicle info screen, V). |
| [`CallbackList<TArg>`](core.md#callbacklisttarg) | Core | Ordered list of callbacks with per-callback fault isolation. |
| [`CampaignApi`](systems.md#campaignapi) | Game systems | Campaign rules mods can change. |
| [`CancellableConstructEventBase`](events.md#cancellableconstructeventbase) | Events | Common properties of cancellable events about one craft. |
| [`CancellableEvent`](events.md#cancellableevent) | Events | Base class of events raised before the game acts. |
| [`ChatReceivedEvent`](events.md#chatreceivedevent) | Events |  |
| [`ChatSendingEvent`](events.md#chatsendingevent) | Events |  |
| [`ConstructDefeatingEvent`](events.md#constructdefeatingevent) | Events |  |
| [`ConstructDespawnedEvent`](events.md#constructdespawnedevent) | Events |  |
| [`ConstructEventBase`](events.md#constructeventbase) | Events | Common properties of events about one craft. |
| [`ConstructPlayedEvent`](events.md#constructplayedevent) | Events |  |
| [`ConstructPlayingEvent`](events.md#constructplayingevent) | Events |  |
| [`ConstructPulledEvent`](events.md#constructpulledevent) | Events |  |
| [`ConstructPullingEvent`](events.md#constructpullingevent) | Events |  |
| [`ConstructScrappedEvent`](events.md#constructscrappedevent) | Events |  |
| [`ConstructScrappingEvent`](events.md#constructscrappingevent) | Events |  |
| [`ConstructSpawnedEvent`](events.md#constructspawnedevent) | Events |  |
| [`ConstructTeamChangedEvent`](events.md#constructteamchangedevent) | Events |  |
| [`ConstructTeamChangingEvent`](events.md#constructteamchangingevent) | Events |  |
| [`ContactEvent`](events.md#contactevent) | Events | A craft first detected another craft. |
| [`Content`](content.md#content) | Content | Switch off or swap existing game content: blocks, prefabs and APS shell parts. |
| [`ContentIds`](content.md#contentids) | Content | Turns a mod's string id ("MyWW2Mod.ShellPart.Cordite") into a numeric id that is the same on every machine, every launch and every install order. |
| [`CraftData`](craft-data.md#craftdata) | Craft data and modules | Values a mod keeps on a craft (a MainConstruct: ship, plane, fortress...). |
| [`CraftModule`](craft-data.md#craftmodule) | Craft data and modules | A mod's object attached to each craft: created when the craft spawns (with what it saved last time), asked for its data whenever the craft is saved, updated every frame if it wants, and told when the craft is removed. |
| [`CraftModuleInfo`](craft-data.md#craftmoduleinfo) | Craft data and modules | A registered craft module. |
| [`CraftModules`](craft-data.md#craftmodules) | Craft data and modules | Registers and finds craft modules (`CraftModule`). |
| [`CramApi`](weapons.md#cramapi) | APS, CRAM and missiles | Hooks into the CRAM cannon. |
| [`CramPackedEvent`](events.md#crampackedevent) | Events |  |
| [`CramPelletCount`](weapons.md#crampelletcount) | APS, CRAM and missiles | How many of one modded pellet are connected to a CRAM gun. |
| [`CramPelletDefinition`](weapons.md#crampelletdefinition) | APS, CRAM and missiles | A new CRAM pellet: a copy of one of the game's pellet blocks with its own strength. |
| [`CramPelletInfo`](weapons.md#crampelletinfo) | APS, CRAM and missiles | A registered modded pellet. |
| [`CramPelletKind`](weapons.md#crampelletkind) | APS, CRAM and missiles | The game's five CRAM pellet kinds. |
| [`CramPellets`](weapons.md#crampellets) | APS, CRAM and missiles | Add new CRAM pellet blocks. |
| [`CramProjectileEvent`](events.md#cramprojectileevent) | Events | One projectile left a CRAM cannon. |
| [`CramShellContext`](weapons.md#cramshellcontext) | APS, CRAM and missiles | One CRAM shell's stats while it is being worked out. |
| [`CramShellFiredEvent`](events.md#cramshellfiredevent) | Events |  |
| [`DamageApi`](damage.md#damageapi) | Damage | Hooks into how damage is created and applied. |
| [`DefeatCause`](events.md#defeatcause) | Events | Which clean-up rule defeated a craft. |
| [`DesignBuildingEvent`](events.md#designbuildingevent) | Events | An AI faction is about to build a design. |
| [`DesignBuiltEvent`](events.md#designbuiltevent) | Events | An AI faction built a design. |
| [`DespawnReason`](events.md#despawnreason) | Events | Why a craft is being removed from the world. |
| [`DetectionApi`](systems.md#detectionapi) | Game systems | How far away craft can be noticed. |
| [`DetonationCause`](events.md#detonationcause) | Events | Why a missile detonated. |
| [`DetonationReason`](events.md#detonationreason) | Events | Why a shell detonated. |
| [`DumpedEvent`](events.md#dumpedevent) | Events | Materials were added to a resource dump. |
| [`DumpingEvent`](events.md#dumpingevent) | Events | A resource dump is about to be created. |
| [`EventChannel<TEvent>`](events.md#eventchanneltevent) | Events | One kind of game event that mods can subscribe to, e.g. `Events.Blocks.Placed`. |
| [`EventPriority`](events.md#eventpriority) | Events | Handler priorities for game events, in the order handlers run (lowest first), like Spigot's EventPriority. |
| [`Events`](events.md#events) | Events | Every game event the API offers, grouped by area: `Constructs`, `Blocks`, `Weapons`, `Projectiles`, `Session`, `Players`, `Resources`, `Campaign`, `Ai`, `Detection`, `Hacking`, `Walkers`, `Lua`, `Input`, `Ui`, `Ticks`, `BuildMode`. |
| [`EventSide`](events.md#eventside) | Events | Which machines raise an event in multiplayer. |
| [`EventThread`](events.md#eventthread) | Events | Which thread handlers run on. |
| [`ExplosionContext`](damage.md#explosioncontext) | Damage | An explosion is about to be applied to the world: HE shells, missiles, warheads, ammo and fuel cook-offs, exploding blocks. |
| [`FactionEliminatedEvent`](events.md#factioneliminatedevent) | Events | A faction is being eliminated. |
| [`FeatureInfo`](core.md#featureinfo) | Core | Status of one API feature. |
| [`Features`](core.md#features) | Core | Every API feature and whether it survived the current game build. |
| [`FeatureState`](core.md#featurestate) | Core | Whether an API feature is working in the current game build. |
| [`FleetEvent`](events.md#fleetevent) | Events | A fleet was created or is being removed. |
| [`FleetOrderedEvent`](events.md#fleetorderedevent) | Events | A fleet was given a move order. |
| [`FleetWaypointEvent`](events.md#fleetwaypointevent) | Events | A fleet reached a waypoint. |
| [`FootLiftedEvent`](events.md#footliftedevent) | Events | A clampy foot let go. |
| [`FootPlantedEvent`](events.md#footplantedevent) | Events | A clampy foot took hold. |
| [`FtdApi`](core.md#ftdapi) | Core | Entry point for mods built on the API. |
| [`GameEvent`](events.md#gameevent) | Events | Base class of every API game event. |
| [`GameFinishedEvent`](events.md#gamefinishedevent) | Events |  |
| [`GameLoadedEvent`](events.md#gameloadedevent) | Events |  |
| [`GameModeKind`](events.md#gamemodekind) | Events | The kind of game mode a change leads to. |
| [`GameQuittingEvent`](events.md#gamequittingevent) | Events |  |
| [`GameSavedEvent`](events.md#gamesavedevent) | Events |  |
| [`GameSaveFailedEvent`](events.md#gamesavefailedevent) | Events | The game refused or failed to save; the slot keeps the save it had. |
| [`GameSavingEvent`](events.md#gamesavingevent) | Events |  |
| [`GameSpeedEvent`](events.md#gamespeedevent) | Events |  |
| [`HackBreakReason`](events.md#hackbreakreason) | Events | Why a hack ended without a capture. |
| [`HackBrokenEvent`](events.md#hackbrokenevent) | Events | A hack ended without a capture. |
| [`HackCapturedEvent`](events.md#hackcapturedevent) | Events | A craft was captured by hacking. |
| [`HackCapturingEvent`](events.md#hackcapturingevent) | Events | A hack reached 100%. |
| [`HackEventBase`](events.md#hackeventbase) | Events | Common properties of the hacking events. |
| [`HackingApi`](systems.md#hackingapi) | Game systems | The rules of hacking cables. |
| [`HackLatchedEvent`](events.md#hacklatchedevent) | Events | A hacking cable latched on. |
| [`HackLatchingEvent`](events.md#hacklatchingevent) | Events | A hacking cable is about to latch on. |
| [`HackLimitsContext`](systems.md#hacklimitscontext) | Game systems | When a hack is held up. |
| [`HackProgressEvent`](events.md#hackprogressevent) | Events | A hack in progress. |
| [`HackStrengthContext`](systems.md#hackstrengthcontext) | Game systems | One craft's hacking strength. |
| [`HackTimeContext`](systems.md#hacktimecontext) | Game systems | The length of a capture. |
| [`HarvestedEvent`](events.md#harvestedevent) | Events | Materials a craft harvested over the last second or so. |
| [`ICancellable`](events.md#icancellable) | Events | An event that can be cancelled (Pre events, named "...ing": BlockPlacing, ConstructScrapping). |
| [`IncomingProjectileEvent`](events.md#incomingprojectileevent) | Events | A craft spotted an incoming projectile. |
| [`ItemInfo`](content.md#iteminfo) | Content | Read-only description of a block (item) definition. |
| [`KeyBind`](breadboards-lua-input.md#keybind) | Breadboards, Lua and keybinds | A keybind registered by a mod. |
| [`KeyBindEvent`](events.md#keybindevent) | Events | A mod keybind was pressed or released. |
| [`KeyBinds`](breadboards-lua-input.md#keybinds) | Breadboards, Lua and keybinds | Mod keybinds: register them in your plugin's OnLoad, and the player can rebind them in the FtdModApi settings window. |
| [`KeyCombo`](breadboards-lua-input.md#keycombo) | Breadboards, Lua and keybinds | A key plus modifiers, e.g. Ctrl+Shift+K. |
| [`KeyModifiers`](breadboards-lua-input.md#keymodifiers) | Breadboards, Lua and keybinds | Modifier keys of a key combination. |
| [`Lifecycle`](core.md#lifecycle) | Core | Game lifecycle events mods commonly need. |
| [`LuaCall`](breadboards-lua-input.md#luacall) | Breadboards, Lua and keybinds | One call of a mod Lua function: its arguments and the Lua box that made it. |
| [`LuaErrorEvent`](events.md#luaerrorevent) | Events | A Lua box's script stopped with an error. |
| [`LuaFunctionInfo`](breadboards-lua-input.md#luafunctioninfo) | Breadboards, Lua and keybinds | A registered mod Lua function. |
| [`LuaFunctions`](breadboards-lua-input.md#luafunctions) | Breadboards, Lua and keybinds | Functions mods add to players' Lua scripts. |
| [`LuaLogEvent`](events.md#lualogevent) | Events | A Lua script logged a message. |
| [`MaxHealthContext`](blocks.md#maxhealthcontext) | Blocks | The maximum health of one block, worked out when it is placed or loaded (and again when campaign difficulty or the damage setting changes). |
| [`MissileApi`](weapons.md#missileapi) | APS, CRAM and missiles | Missile countermeasures mods can change: jamming of missiles' guidance links, and how strongly decoys pull missiles. |
| [`MissileDecoyContext`](weapons.md#missiledecoycontext) | APS, CRAM and missiles | How strongly decoys pull one missile. |
| [`MissileDetonatedEvent`](events.md#missiledetonatedevent) | Events |  |
| [`MissileJammingContext`](weapons.md#missilejammingcontext) | APS, CRAM and missiles | Jamming on one missile. |
| [`MissileLaunchedEvent`](events.md#missilelaunchedevent) | Events |  |
| [`MissilePartDefinition`](weapons.md#missilepartdefinition) | APS, CRAM and missiles | A new missile part made from data: a copy of a game part (`MissilePartDefinition.BehavesAs`) with its own name and numbers. |
| [`MissilePartInfo`](weapons.md#missilepartinfo) | APS, CRAM and missiles | A registered modded missile part. |
| [`MissileParts`](weapons.md#missileparts) | APS, CRAM and missiles | Add new missile parts. |
| [`MissileReloadedEvent`](events.md#missilereloadedevent) | Events |  |
| [`MissingBreadboardComponent`](breadboards-lua-input.md#missingbreadboardcomponent) | Breadboards, Lua and keybinds | Stands in for a component whose mod is not installed (or no longer registers it). |
| [`ModBreadboardComponent`](breadboards-lua-input.md#modbreadboardcomponent) | Breadboards, Lua and keybinds | Base class for a breadboard component added by a mod. |
| [`ModeChangeEvent`](events.md#modechangeevent) | Events |  |
| [`ModifierPipeline<TContext>`](core.md#modifierpipelinetcontext) | Core | A chain of modifiers that each get to change a mutable context object, in priority order. |
| [`ModLog`](core.md#modlog) | Core | Prefixed logger for one mod. |
| [`ModNet`](modnet.md#modnet) | ModNet | Messages between the copies of a mod in a multiplayer game, carried by the game's own network messages. |
| [`ModNetChannel`](modnet.md#modnetchannel) | ModNet | One kind of message of a mod. |
| [`ModNetFormatException`](modnet.md#modnetformatexception) | ModNet | Thrown when a message is shorter than what is read from it, or otherwise malformed. |
| [`ModNetMessage`](modnet.md#modnetmessage) | ModNet | A message that arrived on a channel. |
| [`ModNetPeer`](modnet.md#modnetpeer) | ModNet | Another machine running FtdModApi. |
| [`ModNetPeerEvent`](modnet.md#modnetpeerevent) | ModNet | A machine running FtdModApi connected or left. |
| [`ModNetReader`](modnet.md#modnetreader) | ModNet | Reads the contents of a received ModNet message, in the order it was written. |
| [`ModNetWriter`](modnet.md#modnetwriter) | ModNet | Builds the contents of a ModNet message. |
| [`ModSaveData`](events.md#modsavedata) | Events | Per-save data for mods. |
| [`NumberSetting`](breadboards-lua-input.md#numbersetting) | Breadboards, Lua and keybinds | A number setting (a slider in the component's editor). |
| [`OffscreenBattleEvent`](events.md#offscreenbattleevent) | Events | An AI-vs-AI battle started or ended. |
| [`OffscreenForceKilledEvent`](events.md#offscreenforcekilledevent) | Events | A craft was destroyed in an AI-vs-AI battle. |
| [`PatchCheck`](tooling.md#patchcheck) | Tooling | One patch in a `PatchCheckReport`. |
| [`PatchChecker`](tooling.md#patchchecker) | Tooling | Checks every patch the API can apply against the loaded game assemblies, without patching anything: that each target method still exists, that the parameter names and types the API's hooks rely on still match, and (outside the game) that each transpiler still finds the code it rewrites. |
| [`PatchCheckReport`](tooling.md#patchcheckreport) | Tooling | The result of `PatchChecker.Run`. |
| [`PatchCheckStatus`](tooling.md#patchcheckstatus) | Tooling | How one patch fared in `PatchChecker`. |
| [`PatchResult`](tooling.md#patchresult) | Tooling | What happened to one `PatchSpec`. |
| [`PierceShedContext`](damage.md#pierceshedcontext) | Damage | Damage a piercing hit is about to shed into the blocks around its hole, instead of carrying it on (game 4.4.4: 10 to 20% per metre of armour). |
| [`PlacingKind`](events.md#placingkind) | Events | What a `BlockPlacingEvent` is placing. |
| [`PlayerBuildingEvent`](events.md#playerbuildingevent) | Events | A player is about to build a design from the map. |
| [`PlayerBuiltEvent`](events.md#playerbuiltevent) | Events | A player built a design from the map. |
| [`PlayerEvent`](events.md#playerevent) | Events | An event about one player. |
| [`PlayerValues`](tunables.md#playervalues) | Tunables and settings | Values the player typed into the settings menu's "Player Value" column. |
| [`PrefabPlacedEvent`](events.md#prefabplacedevent) | Events |  |
| [`PrefabPlacingEvent`](events.md#prefabplacingevent) | Events |  |
| [`Priority`](core.md#priority) | Core | Standard priorities for modifiers. |
| [`ProjectileDamagedEvent`](events.md#projectiledamagedevent) | Events |  |
| [`ProjectileDetonatedEvent`](events.md#projectiledetonatedevent) | Events |  |
| [`ProjectileHitEvent`](events.md#projectilehitevent) | Events |  |
| [`ProjectileKind`](events.md#projectilekind) | Events | What kind of munition a projectile is. |
| [`ProjectileLaunchContext`](damage.md#projectilelaunchcontext) | Damage | A kinetic projectile (shell, bullet or fragment) is being launched. |
| [`ProjectileSource`](damage.md#projectilesource) | Damage | Which weapon family launched a kinetic projectile. |
| [`Registration`](core.md#registration) | Core | Returned when you register a modifier or event handler. |
| [`RelationsChangedEvent`](events.md#relationschangedevent) | Events | Two factions' relationship changed. |
| [`RequestSource`](events.md#requestsource) | Events | Who asked to put a force into or out of play. |
| [`ResourceGainSource`](events.md#resourcegainsource) | Events | Where gained resources came from. |
| [`ResourcesGainedEvent`](events.md#resourcesgainedevent) | Events | Resources that were given to a store: the amounts actually added. |
| [`ResourcesGainingEvent`](events.md#resourcesgainingevent) | Events | Resources about to be given to a store. |
| [`ScrapKind`](events.md#scrapkind) | Events | What happens to a scrapped craft. |
| [`SeatEnteringEvent`](events.md#seatenteringevent) | Events |  |
| [`SeatEvent`](events.md#seatevent) | Events |  |
| [`SettingsMenu`](tunables.md#settingsmenu) | Tunables and settings | Opens the settings window: a hotkey (Ctrl+Shift+M, no patching) and a "Mod settings" button on the main menu's Settings tab (one optional patch). |
| [`ShellPartDefinition`](content.md#shellpartdefinition) | Content | A new APS shell part. |
| [`ShellPartInfo`](content.md#shellpartinfo) | Content | A registered modded shell part. |
| [`ShellParts`](content.md#shellparts) | Content | Add new APS shell parts. |
| [`ShieldHitEvent`](events.md#shieldhitevent) | Events | A projectile hit a shield. |
| [`SignatureContext`](systems.md#signaturecontext) | Game systems | One craft's signature. |
| [`SignatureKind`](systems.md#signaturekind) | Game systems | The ways a craft can be noticed. |
| [`SmokeApi`](systems.md#smokeapi) | Game systems | Smoke clouds: what they hide, and laying them from code. |
| [`SmokeContext`](systems.md#smokecontext) | Game systems | The smoke on one line of sight. |
| [`StoppingPowerContext`](blocks.md#stoppingpowercontext) | Blocks | The stopping power of one block, as the game is about to use it for a hit. |
| [`SubconstructAddedEvent`](events.md#subconstructaddedevent) | Events |  |
| [`SubconstructRemovedEvent`](events.md#subconstructremovedevent) | Events |  |
| [`SupplyLineContext`](systems.md#supplylinecontext) | Game systems | One resource zone's supply line. |
| [`SupplyTransfer`](events.md#supplytransfer) | Events | One supply-group member's change in a transfer run. |
| [`TerritoryChangeCause`](events.md#territorychangecause) | Events | Why a map square changed owner. |
| [`TerritoryChangedEvent`](events.md#territorychangedevent) | Events | A map square changed owner. |
| [`TerritoryChangingEvent`](events.md#territorychangingevent) | Events | A map square is about to change owner. |
| [`TerritoryEventBase`](events.md#territoryeventbase) | Events | Shared members of the territory events. |
| [`TextSetting`](breadboards-lua-input.md#textsetting) | Breadboards, Lua and keybinds | A text setting. |
| [`TickEvent`](events.md#tickevent) | Events | A timed tick. |
| [`ToggleSetting`](breadboards-lua-input.md#togglesetting) | Breadboards, Lua and keybinds | An on/off setting. |
| [`TransferredEvent`](events.md#transferredevent) | Events | A supply-group transfer run: every member whose stock changed. |
| [`TunableBool`](tunables.md#tunablebool) | Tunables and settings | An on/off value in a `TunableSystem`. |
| [`TunableFloat`](tunables.md#tunablefloat) | Tunables and settings | A decimal value in a `TunableSystem`. |
| [`TunableInfo`](tunables.md#tunableinfo) | Tunables and settings | Description of one tunable game value. |
| [`TunableInt`](tunables.md#tunableint) | Tunables and settings | A whole-number value in a `TunableSystem`. |
| [`TunableKind`](tunables.md#tunablekind) | Tunables and settings | The value type of a `TunableInfo`. |
| [`Tunables`](tunables.md#tunables) | Tunables and settings | Game balance values that FtD keeps as plain static fields on its *Constants classes: AdvCannonConstants, MissileConstants, CramConstants, LaserConstants, FuelConstants, DetectionConstants and others, roughly 450 values. |
| [`Tunables.Change`](tunables.md#tunableschange) | Tunables and settings | One change made to a tunable, for menus and reports. |
| [`TunableSystem`](tunables.md#tunablesystem) | Tunables and settings | A group of values owned by one mod, e.g. a "Bulldozers" system with BaseDamage and DesignSpeedModifier. |
| [`TunableValue`](tunables.md#tunablevalue) | Tunables and settings | One value in a `TunableSystem`. |
| [`VictoryAssessingEvent`](events.md#victoryassessingevent) | Events | The game checked for a winner. |
| [`WalkerApi`](systems.md#walkerapi) | Game systems | Walker rules mods can change. |
| [`WalkerBalanceEvent`](events.md#walkerbalanceevent) | Events | A walker lost or regained its balance. |
| [`WalkerPowerContext`](systems.md#walkerpowercontext) | Game systems | The power a walker needs to hold itself up. |
| [`WeaponEventBase`](events.md#weaponeventbase) | Events | Common properties of weapon events. |
| [`WeaponFiredEvent`](events.md#weaponfiredevent) | Events |  |
| [`WeaponFiringEvent`](events.md#weaponfiringevent) | Events |  |
| [`WeaponKind`](events.md#weaponkind) | Events | The game's weapon families, as the API sees them. |
| [`WindowEvent`](events.md#windowevent) | Events | A window opened or closed. |
| [`WindowOpeningEvent`](events.md#windowopeningevent) | Events | A window is about to open. |
