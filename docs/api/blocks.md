<!-- Written by RunApiDocs.ps1 from the XML comments in FtdModApi/. Edit the comments, not this file. -->

# Blocks

Block health, armour class and stopping power.

[All pages](README.md)

## Types on this page

- [`BlockApi`](#blockapi)
- [`ArmourClassContext`](#armourclasscontext)
- [`MaxHealthContext`](#maxhealthcontext)
- [`StoppingPowerContext`](#stoppingpowercontext)

## BlockApi

```csharp
public static class BlockApi
```

Hooks into block properties.

**Properties**

- `static ModifierPipeline<StoppingPowerContext> StoppingPower { get; }`  
  Modify any block's stopping power: how much of a piercing hit it can take before the hit carries on through it. Feature id: `Features.BlockStoppingPower`. Used for shells, pulsed lasers and particle beams. The block's tooltip keeps showing the game's own value. Runs for every hit, so keep modifiers cheap and thread-safe.

  ```csharp
  BlockApi.SetStoppingPower("MyMod", "Metal Duct (3x3)", 2000f);
  ```
- `static ModifierPipeline<ArmourClassContext> ArmourClass { get; }`  
  Modify any block's armour class. Feature id: `Features.ArmourClass`. Because the game reads armour class wherever it needs it, this also changes what the block tooltip shows ("Armour class boosted from X to Y"), and how the damage shed by piercing shells spreads into the blocks around the hole. Not used for lasers, which work against a block's fire resistance. Keep modifiers very cheap: the game can ask for hundreds of blocks per hit, on several threads at once.

  ```csharp
  BlockApi.ArmourClass.Add("MyMod", ctx => { if (ctx.BlockName == "Metal Block") ctx.ArmourClass *= 1.1f; });
  ```
- `static ModifierPipeline<MaxHealthContext> MaxHealth { get; }`  
  Modify any block's maximum health. Feature id: `Features.BlockHealth`. Applies to blocks placed or loaded after the modifier is added.

  ```csharp
  BlockApi.MaxHealth.Add("MyMod", ctx => { if (ctx.BlockName == "Metal Block") ctx.MaxHealth *= 1.25f; });
  ```

**Methods**

- `static Registration SetStoppingPower(string modId, string blockGuidOrName, float stoppingPower)`  
  Convenience: set one block type's stopping power (guid or name). A negative value removes the limit, so the block stops any hit up to its full health.
- `static float StoppingPowerOf(Block block)`  
  A block's stopping power with every mod's changes; negative when it has no limit.
- `static float StoppingPowerFor(float stoppingPower, Block block)`  
  Called from patched game code after it reads ItemDefinition.StoppingPower.
- `static Registration SetHealthMultiplier(string modId, string blockGuidOrName, float factor)`  
  Convenience: multiply one block type's maximum health (guid or name). Works for duplicated blocks too.
- `static Registration SetArmourMultiplier(string modId, string blockGuidOrName, float factor)`  
  Convenience: multiply one block type's armour class (guid or name).
- `static float CalculateMaximumHealthFor(ObjectId team, float itemHealth, Block block)`  
  Called from patched game code in place of Block.CalculateMaximumHealth(team, itemHealth).

## ArmourClassContext

```csharp
public sealed class ArmourClassContext
```

The armour class of one block, as the game is about to use it (damage, explosion resistance, the block tooltip). Change `ArmourClassContext.ArmourClass`. Possibly on a worker thread; the context is reused, so do not keep it.

**Properties**

- `float ArmourClass { get; set; }`  
  Armour class to use. Values below 1 are raised to 1, as the game does.
- `float OriginalArmourClass { get; }`  
  The game's value: the item's armour class, reduced by fire damage (and with whatever ring shields still add).
- `float ItemArmourClass { get; }`  
  The item's base armour class, before fire damage and shields.
- `string BlockName { get; }`
- `Guid BlockGuid { get; }`
- `MainConstruct Construct { get; }`  
  The construct the block belongs to, or null.
- `Block Block { get; }`  
  Raw game block. Unstable.

## MaxHealthContext

```csharp
public sealed class MaxHealthContext
```

The maximum health of one block, worked out when it is placed or loaded (and again when campaign difficulty or the damage setting changes). Change `MaxHealthContext.MaxHealth`. The context is reused, so do not keep it.

**Properties**

- `float MaxHealth { get; set; }`  
  Maximum health to use (at least 1). Current health is scaled with it.
- `float OriginalMaxHealth { get; }`  
  The game's value: the item's health with campaign difficulty and the damage setting applied.
- `float ItemHealth { get; }`  
  The health in the block's item definition.
- `string BlockName { get; }`
- `Guid BlockGuid { get; }`
- `ObjectId Team { get; }`  
  The team the block belongs to (may be null while a construct is being built).
- `Block Block { get; }`  
  Raw game block. Unstable.

## StoppingPowerContext

```csharp
public sealed class StoppingPowerContext
```

The stopping power of one block, as the game is about to use it for a hit. Change `StoppingPowerContext.StoppingPower`. Usually on a worker thread, several at once; the context is reused, so do not keep it.

**Properties**

- `float StoppingPower { get; set; }`  
  The most damage one piercing hit can do to the block before it carries on through. Negative: no limit, so the block stops any hit up to its full health (the game's rule for ordinary blocks).
- `float OriginalStoppingPower { get; }`  
  The value in the block's item definition.
- `string BlockName { get; }`
- `Guid BlockGuid { get; }`
- `MainConstruct Construct { get; }`  
  The construct the block belongs to, or null.
- `Block Block { get; }`  
  Raw game block. Unstable.
