# Tunables

Reference: [Tunables and settings](../api/tunables.md).

## Changing game values

FtD keeps most balance numbers as static fields on classes like `AdvCannonConstants`, `MissileConstants`
and `CramConstants`, and never writes them itself. The API finds them all at startup, records the
defaults, and lists them in `Mods/FtdModApi/FtdModApi_tunables.txt`.

```csharp
Tunables.Multiply("MyMod", "AdvCannon.BaseReloadTime", 1.5);   // slower APS reloads
Tunables.Set("MyMod", "Missile.BaseHealth", 900);                  // tougher missiles
```

69 more values (Explosion, Detection, UnderwaterDetection, SharedWeapon and FuelRefinery) are read-only getters in the game
(`public static float X => 3f;`). Mono can copy such tiny methods into their callers, so the API redirects the code that reads
them instead (`Tunables.ReadOnly`). They work like any other tunable. Some Game, Fuel and Map values are still read-only.

When a game update renames a value, the API moves changes made under the old name to the new one. `FtdModApi_tunables.txt` lists
the current names.

A balance mod needs no code at all: put `FtdModApi.tunables.json` in a mod folder with a `header.header`
(see `Examples/ExampleDataOnlyMod`). Contributions from several mods combine in priority order,
just like modifiers. Change values in `OnLoad`: the game reads most of them when it computes stats,
so mid-battle changes may not reach things already built.

## Your own systems and values

A mod that adds its own weapon or mechanic publishes its numbers as a system. They then work exactly like the
game's tunables: other mods change them with `Tunables.Set/Add/Multiply`, players with `FtdModApi.tunables.json`,
and `FtdModApi_tunables.txt` lists them with owner, default, current value and limits.

```csharp
var dozers = Tunables.RegisterSystem("BulldozerMod", "Bulldozers", "Bulldozer blades and drive.");
var baseDamage = dozers.Float("BaseDamage", 500f, min: 0f, description: "Damage per blade hit.", units: "damage");
float damage = baseDamage.Value;   // cheap and thread-safe; always the current value

// Optional: hooks other mods can modify, with the same priority rules as the API's own.
public static readonly ModifierPipeline<DozerHit> Hit = dozers.CreatePipeline<DozerHit>("Hit");
Hit.Run(context);
```

Another mod or a JSON file can change `Bulldozers.BaseDamage` before the bulldozer mod has loaded, or when it is
not installed: the change waits and applies when the system registers (the report lists waiting changes).
