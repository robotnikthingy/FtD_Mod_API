<!-- Written by RunApiDocs.ps1 from the XML comments in FtdModApi/. Edit the comments, not this file. -->

# Damage

Change projectiles, explosions and the damage blocks take.

[All pages](README.md)

## Types on this page

- [`DamageApi`](#damageapi)
- [`ApiDamageType`](#apidamagetype)
- [`BlockDamageContext`](#blockdamagecontext)
- [`BlockDamagedArgs`](#blockdamagedargs)
- [`ExplosionContext`](#explosioncontext)
- [`PierceShedContext`](#pierceshedcontext)
- [`ProjectileLaunchContext`](#projectilelaunchcontext)
- [`ProjectileSource`](#projectilesource)

## DamageApi

```csharp
public static class DamageApi
```

Hooks into how damage is created and applied. All weapon types share these, so one modifier covers APS, CRAM, missiles, lasers, PACs, plasma, fire and simple weapons alike.

Where each hook sits in the game:

- `DamageApi.ProjectileLaunch`: when a shell, bullet or fragment is launched (its starting kinetic damage and AP).
- `DamageApi.Explosion`: when any explosion is created (its damage and radius).
- `DamageApi.Block`: when any damage is about to be subtracted from one block's health.
- `DamageApi.BlockDamaged`: after a block lost health.

Check `Features.IsAvailable` with the matching `Features` id if your mod cannot work without a hook. After a game update a hook may be switched off rather than misbehave.

Damage is decided by the server. In multiplayer every player should run the same mods with the same settings, or the clients will see shells behave differently from what the server applies.

**Properties**

- `static ModifierPipeline<BlockDamageContext> Block { get; }`  
  Damage about to be removed from a single block, for every damage type. Feature id: `Features.BlockDamage`.
- `static ApiEvent<BlockDamagedArgs> BlockDamaged { get; }`  
  Raised after a block lost health. Feature id: `Features.BlockDamagedEvent`.
- `static ModifierPipeline<ProjectileLaunchContext> ProjectileLaunch { get; }`  
  A kinetic projectile's starting damage and armour piercing. This is the place for "+20% APS kinetic damage" style changes. Feature id: `Features.ProjectileLaunch`.
- `static ModifierPipeline<ExplosionContext> Explosion { get; }`  
  An explosion's damage and radius, before it is applied to anything. Feature id: `Features.Explosion`.
- `static ModifierPipeline<PierceShedContext> PierceShed { get; }`  
  The damage a piercing shell, pulsed laser or particle beam sheds into the blocks around its hole. You can only lower it. The shed damage then arrives through `DamageApi.Block` like any other (`BlockDamageContext.IsPierceShed`). Runs for every structural block pierced, on several worker threads at once. Feature id: `Features.PierceShed`.

## ApiDamageType

```csharp
public enum ApiDamageType
```

The kind of damage, independent of the game's internal enum so mods keep compiling across updates.

| Value | Number | Meaning |
|---|---|---|
| `Other` | 0 |  |
| `Kinetic` | 1 | Shells and bullets (APS, CRAM, simple weapons, fragments) penetrating blocks. |
| `Crash` | 2 | Rams, collisions, CRAM impact/thumper and hollow-point heads: kinetic damage applied in one go. Also the damage piercing shells and particle beams shed into the blocks around their hole (see `BlockDamageContext.IsPierceShed`). |
| `Explosive` | 3 |  |
| `Emp` | 4 |  |
| `Laser` | 5 | Lasers, including what pulsed lasers shed into the blocks around their hole. |
| `Particle` | 6 |  |
| `Plasma` | 7 |  |
| `Fire` | 8 |  |

## BlockDamageContext

```csharp
public sealed class BlockDamageContext
```

Damage about to be dealt to one block. Change `BlockDamageContext.Damage` to scale or replace it.

Runs for every damage type at the point where the game subtracts health from a block, on the server (or in single player) only, and possibly on a worker thread: do not touch Unity objects, and do not keep a reference to the context after your modifier returns (it is reused).

This changes the health removed from this block only. It does not change how far a shell penetrates or the damage numbers shown on the HUD; use `DamageApi.ProjectileLaunch` or `DamageApi.Explosion` to change a weapon's actual output.

**Properties**

- `float Damage { get; set; }`  
  Health that will be removed from the block. Change this. Negative values are treated as 0.
- `float OriginalDamage { get; }`  
  The game's own figure before any modifier ran.
- `ApiDamageType DamageType { get; }`
- `bool IsExplosion { get; }`  
  True for explosions and explosion-like effects (including blast force callbacks).
- `float CurrentHealth { get; }`
- `float MaximumHealth { get; }`
- `float ArmourClass { get; }`  
  Armour class the game used for this hit (fire resistance for lasers, as the game does).
- `float StoppingPower { get; }`  
  The most one piercing hit can take from this block before it carries on through, or a negative number when the block has no such limit (then it stops any hit up to its full health). Set on large blocks: ducts, drill bits, wheels, big joints.
- `bool IsPierceShed { get; }`  
  True for damage a piercing shell or particle beam shed into nearby blocks instead of carrying it on. It arrives as `ApiDamageType.Crash`, a moment after the hit itself.
- `float ArmourPierce { get; }`  
  The attack's armour piercing value.
- `float RemainingPotential { get; }`  
  Damage potential the attack has left after this block (already reduced by the game). For shells this is the remaining kinetic energy.
- `string BlockName { get; }`  
  Name of the block's item, e.g. "Metal Block". Null if unknown.
- `Guid BlockGuid { get; }`  
  Guid of the block's item definition; stable across saves and game versions.
- `Vector3 Position { get; }`  
  World position of the block.
- `IDamageLogger Attacker { get; }`  
  Who caused the damage, or null (some environmental damage has no attacker).
- `ObjectId AttackerTeam { get; }`  
  Team of the attacker, or null.
- `MainConstruct TargetConstruct { get; }`  
  The vehicle or structure being hit. Null for blocks not on a main construct.
- `ObjectId TargetTeam { get; }`  
  Team of the construct being hit, or null.
- `bool IsFriendlyFire { get; }`  
  True when attacker and target are on the same team.
- `Block Block { get; }`  
  Raw game block. Unstable: its members can change in any game update.
- `IDamageDescription Description { get; }`  
  Raw game damage description. Unstable: its members can change in any game update.

## BlockDamagedArgs

```csharp
public sealed class BlockDamagedArgs
```

A block just lost health. Raised after the game applied the damage, on the server (or in single player), possibly on a worker thread. Do not keep a reference to it: it is reused.

**Properties**

- `ApiDamageType DamageType { get; }`
- `float HealthBefore { get; }`
- `float HealthAfter { get; }`
- `float DamageDealt { get; }`
- `bool Destroyed { get; }`  
  True when this hit took the block to zero. The block itself is removed slightly later, on the main thread.
- `string BlockName { get; }`
- `Guid BlockGuid { get; }`
- `IDamageLogger Attacker { get; }`
- `ObjectId AttackerTeam { get; }`
- `MainConstruct TargetConstruct { get; }`
- `Block Block { get; }`  
  Raw game block. Unstable.
- `IDamageDescription Description { get; }`  
  Raw game damage description. Unstable.

## ExplosionContext

```csharp
public sealed class ExplosionContext
```

An explosion is about to be applied to the world: HE shells, missiles, warheads, ammo and fuel cook-offs, exploding blocks. Change `ExplosionContext.Damage` and `ExplosionContext.Radius`. Runs on the server (or in single player).

**Properties**

- `float Damage { get; set; }`  
  Explosive damage potential. Change this.
- `float Radius { get; set; }`  
  Blast radius in metres. Change this. The game draws its own visual effect before this runs, so the visual keeps its original size.
- `float OriginalDamage { get; }`
- `float OriginalRadius { get; }`
- `Vector3 Position { get; }`
- `bool IsFlak { get; }`  
  True for flak (proximity-fused) explosions.
- `bool HasSourceConstruct { get; }`  
  True when the game passed the construct the explosion started on (e.g. a shell impact or an exploding block).
- `IDamageLogger Attacker { get; }`
- `ObjectId AttackerTeam { get; }`
- `ExplosionDamageDescription Description { get; }`  
  Raw game description. Unstable.

## PierceShedContext

```csharp
public sealed class PierceShedContext
```

Damage a piercing hit is about to shed into the blocks around its hole, instead of carrying it on (game 4.4.4: 10 to 20% per metre of armour). Change `PierceShedContext.Shed` to shed less. Reused: don't keep it.

**Properties**

- `float Shed { get; set; }`  
  The damage the hit loses here. You can only lower it (0 = shed nothing): the shell must not lose more than it has. To shed more, raise the game's own rates, such as the tunable `AdvCannon.KineticThumpFractionPerMetre`.
- `float OriginalShed { get; }`  
  The game's value.
- `float RingShieldShare { get; }`  
  The extra share per metre from ring shields around the block, 0 to 0.75. 0 when none protects it.
- `float ArmourPierce { get; }`  
  The armour piercing of the hit, which the shed damage has too.
- `bool IsLaser { get; }`  
  True for pulsed lasers, false for shells and particle beams.
- `IDamageLogger Attacker { get; }`  
  Who fired. May be null.
- `ObjectId AttackerTeam { get; }`
- `Block Block { get; }`  
  The structural block that was pierced. Raw game block.
- `string BlockName { get; }`
- `Guid BlockGuid { get; }`
- `MainConstruct TargetConstruct { get; }`  
  The craft it is on, or null.

## ProjectileLaunchContext

```csharp
public sealed class ProjectileLaunchContext
```

A kinetic projectile (shell, bullet or fragment) is being launched. Changing `ProjectileLaunchContext.KineticDamage` and `ProjectileLaunchContext.ArmourPiercing` here changes the projectile itself, so it affects penetration through every block it hits. Runs on server and clients alike.

**Properties**

- `float KineticDamage { get; set; }`  
  Kinetic damage the projectile starts with. Change this.
- `float ArmourPiercing { get; set; }`  
  Armour piercing. Change this.
- `float OriginalKineticDamage { get; }`
- `float OriginalArmourPiercing { get; }`
- `Vector3 Velocity { get; }`  
  Launch velocity (world space, m/s).
- `float Speed { get; }`
- `ProjectileSource Source { get; }`
- `IDamageLogger Attacker { get; }`  
  Who fired it. Known for APS, CRAM and fragments; null for simple weapons, where the game attaches the firer later.

## ProjectileSource

```csharp
public enum ProjectileSource
```

Which weapon family launched a kinetic projectile.

| Value | Number | Meaning |
|---|---|---|
| `Unknown` | 0 | Source tagging failed or a new projectile type was added by a game update. |
| `AdvancedCannon` | 1 |  |
| `Cram` | 2 |  |
| `SimpleWeapon` | 3 | Simple (non-customisable) cannons and guns. |
| `Fragment` | 4 | Fragments from frag warheads. |
