<!-- Written by RunApiDocs.ps1 from the XML comments in FtdModApi/. Edit the comments, not this file. -->

# APS, CRAM and missiles

Shell stats, loaders, gauge cap, payloads, CRAM pellets, and missile parts.

[All pages](README.md)

## Types on this page

- [`ApsApi`](#apsapi)
- [`ApsGauge`](#apsgauge)
- [`ApsPayloads`](#apspayloads)
- [`CramApi`](#cramapi)
- [`CramPellets`](#crampellets)
- [`MissileApi`](#missileapi)
- [`MissileParts`](#missileparts)
- [`ApsLoaderContext`](#apsloadercontext)
- [`ApsLoaderKind`](#apsloaderkind)
- [`ApsPayload`](#apspayload)
- [`ApsPayloadHit`](#apspayloadhit)
- [`ApsPayloadShell`](#apspayloadshell)
- [`ApsPayloadStat`](#apspayloadstat)
- [`ApsShellContext`](#apsshellcontext)
- [`CramPelletCount`](#crampelletcount)
- [`CramPelletDefinition`](#crampelletdefinition)
- [`CramPelletInfo`](#crampelletinfo)
- [`CramPelletKind`](#crampelletkind)
- [`CramShellContext`](#cramshellcontext)
- [`MissileDecoyContext`](#missiledecoycontext)
- [`MissileJammingContext`](#missilejammingcontext)
- [`MissilePartDefinition`](#missilepartdefinition)
- [`MissilePartInfo`](#missilepartinfo)

## ApsApi

```csharp
public static class ApsApi
```

Hooks into the advanced cannon (APS). Feature ids: `Features.ApsShellStats` and `Features.ApsLoaderTiming`.

**Properties**

- `static ModifierPipeline<ApsShellContext> ShellStats { get; }`  
  An APS shell's stats, worked out once when the game builds the shell from its design (ammo customiser, loading a ship, changing gauge). Change the context's values to change every shell of that design: reload, cooldown, speed, kinetic damage, armour piercing, payload strength and shell health. Feature id: `Features.ApsShellStats`.

  The ammo customiser shows the changed values. Shells already built keep their stats until the game rebuilds them, so register modifiers in OnLoad. May run on a worker thread: keep it a pure calculation.
- `static ModifierPipeline<ApsLoaderContext> LoaderTiming { get; }`  
  How fast one APS loader loads its shells, as a factor on the shell's reload time (lower = faster). Runs whenever the game recalculates it: when the loader is placed, clips are attached or removed, or the gauge changes. Feature id: `Features.ApsLoaderTiming`.

**Methods**

- `static Registration SetLoaderTimeFactor(string modId, string blockGuidOrName, float factor)`  
  Convenience: multiply the loading time of one loader block (guid or name, e.g. "Autoloader (8m shells)"). 0.8 = 20% faster. Works for copies made with the game's item-duplicate files too.

## ApsGauge

```csharp
public static class ApsGauge
```

The APS gauge cap (500 mm in the game). Feature id: `Features.ApsGaugeCap`.

Mods request a higher cap with `ApsGauge.RequestMaxGauge` (or `"apsMaxGaugeMm"` in FtdModApi.content.json). The highest request wins, up to `ApsGauge.AbsoluteMaxGaugeMm`. With no requests the game behaves exactly as normal.

Above 500 mm the game's own formulas continue: each extra gauge increaser adds a little less, so 1000 mm needs about 19 gauge increasers on a single barrel. Multi-barrel guns scale the cap as usual (2 barrels: half).

Request the cap in OnLoad. Blueprints with guns above 500 mm load clamped to 500 mm on installs without a mod that raises the cap, and the smaller gauge is saved if the design is saved there.

**Fields**

- `const float GameMaxGaugeMm = 500f`  
  The game's own cap, in mm.
- `const float AbsoluteMaxGaugeMm = 3000f`  
  Highest cap the API allows, in mm. The game's gauge increaser formula approaches about 3060 mm with unlimited increasers, so higher caps could never be reached.
- `const string TunableKey = "FtdModApi.ApsMaxGaugeMm"`  
  The tunable key that holds the cap, so players see and change it in the settings menu.

**Properties**

- `static float MaxGaugeMm { get; }`  
  The cap in effect, in mm.
- `static float MaxGauge { get; }`  
  The cap in effect, in metres (the unit the game uses internally).
- `static int MaxGaugeIncreasers { get; }`  
  Gauge increasers a single-barrel gun needs to reach the cap.
- `static IReadOnlyList<KeyValuePair<string, float>> Requests { get; }`  
  Who asked for what, for reports.

**Methods**

- `static Registration RequestMaxGauge(string modId, float maxGaugeMm)`  
  Ask for the APS gauge cap to be at least `maxGaugeMm` (e.g. 1000). The highest request wins. Dispose the registration to withdraw it.
- `static float CapMetres()`  
  Called from patched game code in place of the constant 0.5 (m).
- `static float CapMillimetres()`  
  Called from patched game code in place of the constant 500 (mm).
- `static int CapIncreasers()`  
  Called from patched game code in place of the constant 8 (gauge increasers).

## ApsPayloads

```csharp
public static class ApsPayloads
```

Game-equivalent numbers for payload strengths, and the payload hooks.

**Methods**

- `static float HeDamage(float strength)`  
  HE damage the game would give HE bodies of this strength.
- `static float ExplosionRadius(float explosionDamage)`  
  Explosion radius the game uses for this explosion damage.
- `static float FlakDamage(float strength)`  
  Flak (anti-munition) damage the game would give flak bodies of this strength.
- `static float EmpDamage(float strength)`  
  EMP damage the game would give EMP bodies of this strength.
- `static float FragmentDamage(float strength)`  
  Total fragment damage the game would give frag bodies of this strength.
- `static int FragmentCount(float totalFragmentDamage)`  
  Number of fragments the game uses for this total fragment damage.

## CramApi

```csharp
public static class CramApi
```

Hooks into the CRAM cannon. Feature ids: `Features.CramShellStats` and `Features.CramPellets`.

To add a new pellet block, see `CramPellets`.

**Properties**

- `static ModifierPipeline<CramShellContext> ShellStats { get; }`  
  A CRAM shell's stats, worked out from the gun's pellets and how long it has packed. Change the context's values to change the shell. Feature id: `Features.CramShellStats`.

  The game asks for these stats when the gun fires, and also for the gun's tooltip, its firepower rating and the AI's fire control. So a modifier must give the same result every time for the same input: change values, do not count shots or keep state here (use `Cram.ShellFired` to react to shots, or `Cram.ProjectileReleased` for each projectile). It may run on a worker thread. This is the whole shell: with a shotgun barrel, bomb chute or cluster fuse the game splits it into shares afterwards.

## CramPellets

```csharp
public static class CramPellets
```

Add new CRAM pellet blocks. Feature id: `Features.CramPellets`.

```csharp
CramPellets.Register("MyMod", new CramPelletDefinition
{
    Id = "MyMod.DenseHePellets",
    Block = "6f1c3d2a-....",          // guid of your duplicated HE pellet block
    Payload = 1.3f,                   // +30% HE power per pellet
    Health = 0.8f
});
```

 Or with no code, in FtdModApi.content.json:

```csharp
"cramPellets": [ { "id": "MyMod.DenseHePellets", "block": "6f1c3d2a-....", "payload": 1.3, "health": 0.8 } ]
```

**Properties**

- `static IReadOnlyList<CramPelletInfo> All { get; }`  
  All registered modded pellets.

**Methods**

- `static CramPelletInfo Register(string modId, CramPelletDefinition definition)`  
  Registers a pellet. Returns null if the definition is invalid (the reason is logged).
- `static CramPelletInfo Find(string id)`  
  The modded pellet with this id, or null.
- `static IReadOnlyList<CramPelletCount> On(RailwayGunStats gun)`  
  Modded pellets connected to a gun (empty when none). For your own patches.

## MissileApi

```csharp
public static class MissileApi
```

Missile countermeasures mods can change: jamming of missiles' guidance links, and how strongly decoys pull missiles. For launches, reloads and detonations, see `Missiles`. Feature ids: `Features.MissileJamming`, `Features.MissileDecoys`.

**Properties**

- `static ModifierPipeline<MissileJammingContext> Jamming { get; }`  
  Interference a jammer puts on one missile's wireless link (remote guidance, Lua receiver or breadboard receiver). Asked 20 times a second for each missile in a Directional ECM Jammer's beam, and for each enemy missile near a Sensor scrambler. Set `MissileJammingContext.Strength` to 0 to leave the missile alone. Runs on every machine, possibly on a worker thread: keep a modifier fast and thread-safe, and give the same answer on every machine. Nothing is saved.

  ```csharp
  MissileApi.Jamming.Add("MyMod", ctx => { if (ctx.IsDirectional) ctx.Strength *= 1.5f; }); // stronger directional jammers
  ```
- `static ModifierPipeline<MissileDecoyContext> DecoyPull { get; }`  
  How strongly decoys and flares pull one missile, worked out once when it is launched (the game rolls a number between the seeker's lowest and highest, times its signal processor's factor). A decoy's signal is multiplied by it, so 0 makes the missile ignore decoys. Not asked for missiles with a Lua receiver: the game also scales their Lua aim error (and so any jamming) by this number. Main thread, on every machine.

## MissileParts

```csharp
public static class MissileParts
```

Add new missile parts. Feature ids: `Features.MissilePartRegistry` (parts exist, appear in the missile designer and survive saving) and `Features.MissilePartBehaviour` (they count as the game part they are based on wherever the game checks part numbers).

Two ways to make a part:

- Data: `MissileParts.Register` or `"missileParts"` in FtdModApi.content.json. A copy of a game part with a new name and numbers.
- Code: `MissileParts.Register` with your own class deriving from a game part (or from `MissileComponent`), overriding whatever you like. Declare `public new const enumMissileComponentType ComponentType = enumMissileComponentType.None;` in it so the game's own part scan skips it quietly; the API gives it its number.

Parts are added when the main menu first opens. If a mod that added parts is removed, missiles that used them load with a plain body in that slot. The API also keeps the missing part's settings from being applied to that body, and logs which part is missing.

**Properties**

- `static IReadOnlyList<MissilePartInfo> All { get; }`  
  All registered modded parts.

**Methods**

- `static MissilePartInfo Register(string modId, MissilePartDefinition definition)`  
  Registers a data part. Returns null if the definition is invalid (the reason is logged).
- `static MissilePartInfo Register<T>(string modId, string id) where T : MissileComponent`  
  Registers a part implemented by your own class. `T` needs a public (MissileSize, UIParameterBag) constructor, like the game's parts.
- `static MissilePartInfo Find(string id)`  
  The modded part with this id, or null.
- `static int EffectiveType(int number)`  
  The game part number a part behaves as: itself for game parts, the BehavesAs part for modded ones. Use it in your own patches instead of reading `componentType` directly.
- `static enumMissileComponentType EffectiveTypeOf(MissileComponent component)`  
  Called from patched game code in place of reading `MissileComponent.componentType`.

## ApsLoaderContext

```csharp
public sealed class ApsLoaderContext
```

One APS loader's timing while modifiers run. Do not keep a reference to the context (it is reused).

**Properties**

- `ApsLoaderKind Kind { get; }`  
  Autoloader or belt feed.
- `Guid BlockGuid { get; }`  
  The loader block's guid (works for duplicated blocks too).
- `string BlockName { get; }`  
  The loader block's internal name, e.g. "Autoloader (8m shells)".
- `float LengthCapacity { get; }`  
  Longest shell the loader can take, in metres.
- `float Diameter { get; }`  
  Gauge of the cannon it feeds, in metres (0 until known).
- `int ClipCount { get; }`  
  Ammo clips attached.
- `float OriginalLoadingTimeFactor { get; }`  
  The game's factor before any modifier.
- `float LoadingTimeFactor { get; set; }`  
  Loading time = shell reload time x this. Lower is faster. Change this.
- `AdvCannonAutoloader Block { get; }`  
  The game's loader block. Raw game type: may change between game versions.

## ApsLoaderKind

```csharp
public enum ApsLoaderKind
```

Which kind of APS loader a `ApsLoaderContext` is about.

| Value | Number | Meaning |
|---|---|---|
| `Autoloader` | 0 | Standard autoloaders (1m to 8m). |
| `BeltFeed` | 1 | Belt feed autoloaders. |

## ApsPayload

```csharp
public abstract class ApsPayload
```

A payload of your own for an APS shell part: code that runs when the shell detonates. Set it as `ShellPartDefinition.Payload`. Feature: `Features.ApsPayloads`.

`ApsPayload.Detonate` runs on the host only (the host decides all damage in FtD), once per shell, when the shell's fuse or impact sets it off, the same moment as the game's own HE, frag and EMP go off. A shell whose only payload is yours stops at that point, as an HE shell does. It runs on a game worker thread: use the helpers on `ApsPayloadHit` (explosion, EMP, fire, fragments) or `ApsPayloadHit.OnMainThread` for anything else.

Strength follows the game's rules: `ApsPayloadShell.Strength` is what the game would multiply by its base damage if the parts were one of its own payload bodies (bigger and longer shells hit harder, sabot heads weaken it, `ApsApi.ShellStats` payload multipliers apply). The static helpers on `ApsPayloads` turn a strength into game-equivalent damage.

**Methods**

- `abstract void Detonate(ApsPayloadHit hit)`  
  Runs when a shell carrying this part detonates (host only, worker thread).
- `virtual IEnumerable<ApsPayloadStat> Describe(ApsPayloadShell shell)`  
  Rows shown for this part in the ammo customiser's stats tab, for the inspected shell. Keep it fast: it runs every time the tab draws. Default: one row with the strength.

## ApsPayloadHit

```csharp
public sealed class ApsPayloadHit : ApsPayloadShell
```

A detonating shell. Valid only during `ApsPayload.Detonate`.

**Properties**

- `Vector3 Position { get; }`  
  Where the shell detonates (world position).
- `Vector3 Velocity { get; }`  
  The shell's velocity this frame.
- `Vector3 Direction { get; }`  
  The shell's direction of travel.
- `float DamageFactor { get; }`  
  0–1: how intact the shell is (damaged shells deliver less, as the game's payloads do). Multiply your damage by it; the helpers below already do.
- `string Reason { get; }`  
  Why it detonated, as the game names it: "inertial_fuse", "soft_head", "penetration_depth_fuse", "ground_hit", "shell_destroyed", "run_out_of_kinetic_energy", and so on.
- `ExplosionReason ReasonValue { get; }`  
  Raw game reason. Unstable.
- `bool StoppedByEra { get; }`  
  True when explosive reactive armour set the shell off. The game's own HE and frag then do only 20% of their damage; the helpers here don't reduce anything by themselves, so multiply by 0.2 if your payload should follow that rule.
- `MainConstruct Craft { get; }`  
  The craft hit (or the one the shell was inside for delayed fuses), or null in the open.
- `IAllConstructBlock Construct { get; }`  
  The construct (craft or turret/spin-block part of it) hit, or null. Raw game type.
- `Block Block { get; }`  
  The block hit, or null (fuses and proximity detonations have none).
- `bool HitCraft { get; }`  
  True when the shell detonated in contact with (or inside) a craft.
- `ObjectId Team { get; }`  
  The faction that fired the shell.

**Methods**

- `void Explosion(float damage, float radius, bool flak = false)`  
  An explosion like the game's HE (damage and radius as the game uses them; damage is multiplied by `ApsPayloadHit.DamageFactor`). Other mods' explosion modifiers apply to it.
- `void ExplosionAt(Vector3 position, float damage, float radius, bool flak = false)`  
  As `ApsPayloadHit.Explosion`, at another world position (e.g. a little ahead of the shell).
- `void HeExplosion(float strength)`  
  An HE explosion of the given strength, exactly as the game makes one for HE bodies of that strength.
- `void Emp(float damage)`  
  EMP damage to the craft hit (spreads through its electronics as the game's EMP does). No effect in the open.
- `void Fire(float fuel, float intensity, float oxidizer = 0f)`  
  Starts a fire in the craft hit, as incendiary shells do. No effect in the open.
- `void Fragments(int count, float damagePerFragment, float coneAngle = 60f, float armourPiercing = -1f)`  
  Fragments flying on in the shell's direction, as frag warheads make them. `coneAngle` in degrees (game frag bodies default to 60).
- `void OnMainThread(Action action)`  
  Runs `action` on the game's main thread soon (e.g. for visuals or spawning things).

Also has everything from [`ApsPayloadShell`](weapons.md#apspayloadshell).

## ApsPayloadShell

```csharp
public class ApsPayloadShell
```

A shell design that carries a modded payload part.

**Properties**

- `ShellPartInfo Part { get; }`  
  The modded part this payload belongs to.
- `int Count { get; }`  
  How many of these parts the shell has.
- `float Strength { get; }`  
  Payload strength of all these parts together, in the game's units: the value the game multiplies by e.g. `AdvCannonConstants.BaseExplosiveDamage` for HE bodies. See `ApsPayloads`.
- `float Diameter { get; }`  
  Shell diameter in metres.
- `ShellModel Shell { get; }`  
  Raw game shell model. Unstable.

## ApsPayloadStat

```csharp
public sealed class ApsPayloadStat
```

One row in the ammo customiser's stats tab.

**Constructors**

- `ApsPayloadStat(string name, string value, string toolTip = null)`

**Properties**

- `string Name { get; }`
- `string Value { get; }`
- `string ToolTip { get; }`

## ApsShellContext

```csharp
public sealed class ApsShellContext
```

One APS shell design's stats while modifiers run. Only the settable values change the shell. Do not keep a reference to the context after your modifier returns (it is reused).

**Properties**

- `float Diameter { get; }`  
  Shell diameter (gauge) in metres.
- `IReadOnlyList<string> Parts { get; }`  
  Part names in the shell (game names such as "HeWarhead", or a modded part's id), base first.
- `float PropellantAmount { get; }`  
  Propellant in the casings (gunpowder plus railgun casings equivalent).
- `float ShellLength { get; }`  
  Length of the shell without casings, in metres.
- `float TotalLength { get; }`  
  Total length including casings, in metres.
- `ShellModel GameShell { get; }`  
  The game's shell object. Raw game type: may change between game versions.
- `float ReloadTime { get; set; }`  
  Seconds a loader takes to load this shell (before the loader's own factor).
- `float IntakeTime { get; set; }`  
  Seconds an ammo intake takes to take this shell in.
- `float CooldownTime { get; set; }`  
  Barrel cooldown time after firing this shell.
- `float SpeedModifier { get; set; }`  
  Muzzle velocity multiplier from the shell's parts (also scales railgun speed).
- `float KineticDamageModifier { get; set; }`  
  Kinetic damage multiplier from the shell's parts.
- `float ArmourPiercingModifier { get; set; }`  
  Armour piercing multiplier from the shell's parts.
- `float Health { get; set; }`  
  Shell health (minimum 1).
- `float PayloadMultiplier { get; set; }`  
  Multiplier on every payload: HE, frag, flak, EMP, incendiary, HEAT/HESH. 1 = unchanged.

**Methods**

- `int CountOf(string part)`  
  How many of a part (game name or modded id) the shell has.

## CramPelletCount

```csharp
public struct CramPelletCount
```

How many of one modded pellet are connected to a CRAM gun.

**Properties**

- `CramPelletInfo Pellet { get; }`
- `int Count { get; }`  
  Connections counted (a pellet touching two packers counts twice, like the game's own pellets).

## CramPelletDefinition

```csharp
public sealed class CramPelletDefinition
```

A new CRAM pellet: a copy of one of the game's pellet blocks with its own strength.

The block itself is ordinary game content in your mod folder: usually an `.itemduplicateandmodify` file in an `ItemDup` folder that duplicates a game pellet (e.g. "High Explosive Pellets") under a new guid, name and look. It keeps the game's pellet class, so it packs, connects and shows in the gun's tooltip exactly like the pellet it copies. This definition then tells the API how much stronger or weaker it is than that pellet.

Multipliers are per pellet and relative to the copied pellet: 1 = the same, 1.5 = 50% more.

**Properties**

- `string Id { get; set; }`  
  Id used in logs, reports and `CramShellContext.ModdedPelletCount`, e.g. "MyMod.DenseHePellets".
- `string Block { get; set; }`  
  The pellet block: its guid (preferred) or internal name.
- `string Description { get; set; }`  
  Optional line added to the block's tooltip, e.g. "Denser filling: +30% HE power, -20% shell health".
- `float Payload { get; set; }`  
  Strength of the pellet's main effect: HE power for HE pellets, frag power for frag, EMP damage for EMP, fuel and oxidizer for incendiary. Hardener pellets use `CramPelletDefinition.ArmourPiercing` instead.
- `float KineticDamage { get; set; }`  
  The pellet's share of the shell's kinetic damage.
- `float ArmourPiercing { get; set; }`  
  The pellet's share of the shell's armour piercing (hardener-based pellets only).
- `float Health { get; set; }`  
  The pellet's share of the shell's health.

## CramPelletInfo

```csharp
public sealed class CramPelletInfo
```

A registered modded pellet.

**Properties**

- `string ModId { get; }`
- `string Id { get; }`
- `Guid BlockGuid { get; }`  
  The block's guid, once found (Guid.Empty until the game has built its content).
- `CramPelletKind? BasedOn { get; }`  
  Which game pellet the block is a copy of (null until found, or if it is a custom pellet class).
- `string Status { get; }`  
  What happened when the API looked for the block, for reports.

## CramPelletKind

```csharp
public enum CramPelletKind
```

The game's five CRAM pellet kinds.

| Value | Number | Meaning |
|---|---|---|
| `Hardener` | 0 | Hardener pellets: kinetic damage and armour piercing. |
| `Explosive` | 1 | High explosive pellets. |
| `Fragmentation` | 2 | Fragmentation pellets. |
| `Emp` | 3 | EMP pellets. |
| `Incendiary` | 4 | Incendiary pellets. |

## CramShellContext

```csharp
public sealed class CramShellContext
```

One CRAM shell's stats while it is being worked out. Only the settable values change the shell. Do not keep a reference to the context after your modifier returns (it is reused).

**Properties**

- `float PackTime { get; }`  
  Seconds of packing this shell represents (capped at the gun's maximum).
- `float ShellDiameter { get; }`  
  Shell diameter in metres.
- `int HardenerPellets { get; }`  
  Hardener pellets connected (including modded pellets based on hardener).
- `int ExplosivePellets { get; }`  
  HE pellets connected (including modded pellets based on HE).
- `int FragmentationPellets { get; }`  
  Frag pellets connected (including modded pellets based on frag).
- `int EmpPellets { get; }`  
  EMP pellets connected (including modded pellets based on EMP).
- `int IncendiaryPellets { get; }`  
  Incendiary pellets connected (including modded pellets based on incendiary).
- `float TotalPayload { get; }`  
  Total payload packed into the shell.
- `float AmmoCost { get; }`  
  Ammo used to pack this shell (read-only: the game takes ammo while packing).
- `bool IsImpactFused { get; }`  
  True when the fusing box is set to impact (the game then reduces kinetic damage and AP).
- `IReadOnlyList<CramPelletCount> ModdedPellets { get; }`  
  Every modded pellet connected to this gun, with counts.
- `RailwayGunStats GameStats { get; }`  
  The game's own stats object for this gun. Raw game type: may change between game versions, so prefer the properties above.
- `float KineticDamage { get; set; }`  
  Kinetic damage of the shell.
- `float ArmourPiercing { get; set; }`  
  Armour piercing of the shell.
- `float Health { get; set; }`  
  Shell health (how much anti-munition damage it takes to destroy it). 0 or less: the gun will not fire.
- `float ExplosivePower { get; set; }`  
  HE payload power (the game turns this into explosion damage and radius).
- `float FragmentationPower { get; set; }`  
  Frag payload power.
- `float FragmentationAngle { get; set; }`  
  Frag cone angle in degrees (normally the player's setting).
- `float EmpDamage { get; set; }`  
  EMP damage.
- `float FireFuel { get; set; }`  
  Incendiary fuel.
- `float FireIntensity { get; set; }`  
  Incendiary intensity (normally from the player's setting).
- `float FireOxidizer { get; set; }`  
  Incendiary oxidizer.

**Methods**

- `int ModdedPelletCount(string pelletId)`  
  How many of a modded pellet (`CramPellets`) are connected to this gun.

## MissileDecoyContext

```csharp
public sealed class MissileDecoyContext
```

How strongly decoys pull one missile. Change `MissileDecoyContext.Pull`.

**Properties**

- `Missile Missile { get; }`  
  The missile just launched. Game object: read only.
- `MissileBlueprint Blueprint { get; }`
- `enumSignalType? Seeker { get; }`  
  What its seeker homes on (heat, radar, sonar, ...), or null when it has no seeker.
- `MainConstruct LaunchingCraft { get; }`  
  The craft that launched it, or null.
- `float Pull { get; set; }`  
  Multiplies every decoy's signal for this missile (0 or more; the game's is usually around 1).
- `float OriginalPull { get; }`

## MissileJammingContext

```csharp
public sealed class MissileJammingContext
```

Jamming on one missile. Change `MissileJammingContext.Strength`.

**Properties**

- `MissileBlueprint Blueprint { get; }`  
  The missile's parts. Game object: read only.
- `Missile Missile { get; }`  
  The missile in flight, or null when the game asks about a design. Game object: read only.
- `Block Jammer { get; }`  
  The block doing the jamming: a Directional ECM Jammer or a Sensor scrambler. Null when the game jams from somewhere else.
- `MainConstruct JammerCraft { get; }`  
  The craft of `MissileJammingContext.Jammer`, or null.
- `bool IsDirectional { get; }`  
  True for a Directional ECM Jammer's beam, false for a Sensor scrambler or when the jammer is unknown.
- `float Strength { get; set; }`  
  Interference added this tick. The missile's aim error grows with it: about (strength / 20000)^0.45 times Missile.BaseInterferenceError. A signal processor halves the effect and a cable link ignores it.
- `float OriginalStrength { get; }`

## MissilePartDefinition

```csharp
public sealed class MissilePartDefinition
```

A new missile part made from data: a copy of a game part (`MissilePartDefinition.BehavesAs`) with its own name and numbers. For new behaviour, write a class instead and use `MissileParts.Register`. Don't change a definition after registering it: the game reads it from several worker threads.

**Properties**

- `string Id { get; set; }`  
  Permanent id, e.g. "MyMod.HeavyHeWarhead". It becomes the number saved in missile designs and blueprints, so never change it after release.
- `string Name { get; set; }`  
  Name shown in the missile designer. Must differ from every other part's name.
- `string Description { get; set; }`  
  Description shown in the missile designer tooltip.
- `string BehavesAs { get; set; }`  
  The game part to copy: its class name with or without the "Missile" prefix (e.g. "ExplosiveWarhead", "MissileFins") or its number. FtdModApi_content.txt lists them. The new part is an instance of that class, so it has its settings, model and behaviour everywhere the game checks for that part.
- `float? HealthModifier { get; set; }`  
  Health of the part relative to the missile's base health (warheads 0.1, bodies 1.6, most parts 0.4).
- `float? LaunchSpeed { get; set; }`  
  Launch speed factor (propulsion parts).
- `float? AmmoCostModifier { get; set; }`  
  Ammo cost factor.
- `float? MassModifier { get; set; }`  
  Mass factor.
- `float? DragModifier { get; set; }`  
  Drag factor.
- `float? AngularDragModifier { get; set; }`  
  Angular drag factor.
- `float? PayloadVolume { get; set; }`  
  How much payload the part counts as for its load type (HE, frag, EMP, incendiary, fuel, reinforcement). Game parts count as 1. 1.25 means "a quarter more HE than a normal HE warhead".

## MissilePartInfo

```csharp
public sealed class MissilePartInfo
```

A registered modded missile part.

**Properties**

- `string ModId { get; }`
- `string Id { get; }`
- `int Number { get; }`  
  The number saved in missile designs for this part.
- `int BehavesAs { get; }`  
  The game part number it behaves as (0 until the game's missile parts are loaded).
- `bool IsActive { get; }`  
  True once the part is in the game's part list.
- `string Status { get; }`  
  What happened when the part was added, for reports.
