<!-- Written by RunApiDocs.ps1 from the XML comments in FtdModApi/. Edit the comments, not this file. -->

# Tunables and settings

The game's balance values, your mod's own values, and the in-game settings menu.

[All pages](README.md)

## Types on this page

- [`PlayerValues`](#playervalues)
- [`SettingsMenu`](#settingsmenu)
- [`Tunables`](#tunables)
- [`TunableBool`](#tunablebool)
- [`TunableFloat`](#tunablefloat)
- [`TunableInfo`](#tunableinfo)
- [`TunableInt`](#tunableint)
- [`TunableKind`](#tunablekind)
- [`Tunables.Change`](#tunableschange)
- [`TunableSystem`](#tunablesystem)
- [`TunableValue`](#tunablevalue)

## PlayerValues

```csharp
public static class PlayerValues
```

Values the player typed into the settings menu's "Player Value" column. Each one overrides every mod and the game (it is applied last, at the highest priority). Saved to FtdModApi.player.json in the game's player folder, outside the Mods folder so Workshop updates never touch it.

**Fields**

- `const string Owner = "Player"`  
  The owner name player values show under in reports.
- `const string FileName = "FtdModApi.player.json"`  
  The file name, in the root of the game's user folder.

**Properties**

- `static string FilePath { get; }`  
  Full path of the player file (null until the API has started).
- `static int Count { get; }`  
  How many player values are set.
- `static IReadOnlyDictionary<string, double> All { get; }`  
  All player values (including ones for systems that are not installed right now).

**Methods**

- `static bool TryGet(string key, out double value)`  
  The player's value for a key, if they set one.
- `static void Set(string key, double? value)`  
  Sets (or with null, clears) the player's value for a key. Applies immediately; saved when the menu closes.
- `static int ClearAll(Func<string, bool> filter = null)`  
  Clears every player value whose key matches (all of them when no filter is given).

## SettingsMenu

```csharp
public static class SettingsMenu
```

Namespace `FtdModApi.Settings`.

Opens the settings window: a hotkey (Ctrl+Shift+M, no patching) and a "Mod settings" button on the main menu's Settings tab (one optional patch). Feature id: `Features.SettingsMenu`.

**Fields**

- `const string HotkeyText = "Ctrl+Shift+M"`  
  The hotkey, as shown to players.

**Methods**

- `static void Open()`  
  Opens the settings window (or brings it back if it is already open).
- `static void Close()`  
  Closes the settings window if it is open (saving player values).

## Tunables

```csharp
public static class Tunables
```

Game balance values that FtD keeps as plain static fields on its *Constants classes: AdvCannonConstants, MissileConstants, CramConstants, LaserConstants, FuelConstants, DetectionConstants and others, roughly 450 values. FtD never writes these itself, so changing them needs no patches.

Several mods can change the same value. Each change is a contribution (set, add or multiply) applied in `Priority` order to the game's default, so the result does not depend on mod load order, and removing a mod's contribution restores the correct value.

Make changes in your plugin's OnLoad. The game reads most of these values when it computes stats (for example, shell stats are recomputed when a shell design changes or loads), so a value changed mid-battle may not affect things already built. In multiplayer every player needs the same values.

Every key, with its default and current value, is listed in Mods/FtdModApi/FtdModApi_tunables.txt after each launch. Mods add their own groups with `Tunables.RegisterSystem`.

Data-only mods: put a file named `FtdModApi.tunables.json` in your mod folder (no DLL needed):

```csharp
{
  "AdvCannon.BaseReloadTime": 30,                // set
  "Cram.SomeValue":           { "multiply": 1.5 },
  "Missile.SomeValue":        { "add": -10 },
  "Laser.SomeValue":          { "set": 5, "priority": 350 }
}
```

**Fields**

- `const string JsonFileName = "FtdModApi.tunables.json"`  
  File name the API looks for in every enabled mod folder.
- `const string GameOwner = "Game"`  
  The `TunableInfo.Owner` of the game's own values.

**Properties**

- `static IReadOnlyList<TunableInfo> All { get; }`  
  All tunables, sorted by key.
- `static IReadOnlyList<TunableSystem> Systems { get; }`  
  All mod-registered systems.

**Methods**

- `static bool Exists(string key)`  
  True if the key exists in this game build.
- `static TunableInfo Find(string key)`  
  Info for one key, or null if it does not exist in this game build.
- `static double Get(string key, double fallback = NaN)`  
  Current value (bools as 0/1), or `fallback` if the key does not exist.
- `static Registration Set(string modId, string key, double value, int priority = 300)`  
  Replaces the value. Runs at `Priority.Override` unless told otherwise.
- `static Registration Set(string modId, string key, bool value, int priority = 300)`  
  Sets a bool tunable.
- `static Registration Add(string modId, string key, double amount, int priority = 100)`  
  Adds to the value. Runs at `Priority.Add` unless told otherwise.
- `static Registration Multiply(string modId, string key, double factor, int priority = 200)`  
  Scales the value. Runs at `Priority.Multiply` unless told otherwise.
- `static int LoadJson(string modId, string path)`  
  Applies a tunables JSON file (format in the class remarks). Returns how many entries were applied. Unknown keys and bad entries are logged and skipped.
- `static IReadOnlyList<Tunables.Change> ChangesOf(string key)`  
  Every change applied to a key, in the order they run.
- `static string Format(double v)`  
  Formats a value the way reports and the settings menu show it.
- `static TunableSystem RegisterSystem(string modId, string name, string description = null)`  
  Registers a system: a group of values your mod owns (e.g. "Bulldozers" with BaseDamage, DesignSpeedModifier). They become tunables like the game's own: other mods change them with `Tunables.Set`, `Tunables.Add` and `Tunables.Multiply`, players with FtdModApi.tunables.json, and they are listed in FtdModApi_tunables.txt with their owner, default and current value. Returns null if the name is taken.

  - `modId`: Your mod's id.
  - `name`: System name: letters, digits and '_' (it becomes the first part of every key).
  - `description`: One line shown in reports and the settings menu.
- `static TunableSystem FindSystem(string name)`  
  The mod system with this name, or null.
- `static bool Describe(string modId, string key, string description)`  
  Gives a value a player-facing description for the settings menu tooltip, for values whose owner did not describe them (game values, or another mod's). The owner's own description always wins. The key does not have to exist yet. The same can be done without code with a FtdModApi.descriptions.json file (`{ "Group.Name": "text" }`) in your mod folder.

  Returns: False if the key already has a description from another mod (the first one is kept).

## TunableBool

```csharp
public sealed class TunableBool : TunableValue
```

An on/off value in a `TunableSystem`.

**Properties**

- `bool Value { get; }`  
  The current value.

Also has everything from [`TunableValue`](tunables.md#tunablevalue).

## TunableFloat

```csharp
public sealed class TunableFloat : TunableValue
```

A decimal value in a `TunableSystem`.

**Properties**

- `float Value { get; }`  
  The current value.

Also has everything from [`TunableValue`](tunables.md#tunablevalue).

## TunableInfo

```csharp
public sealed class TunableInfo
```

Description of one tunable game value.

**Properties**

- `string Key { get; }`  
  "Group.Name", e.g. "AdvCannon.BaseReloadTime". Case-insensitive when looked up.
- `string Group { get; }`  
  The constants class without its "Constants" suffix (e.g. "AdvCannon"), or a mod system's name.
- `string Name { get; }`
- `string Owner { get; }`  
  "Game" for the game's own values, otherwise the id of the mod that registered the system.
- `bool IsModValue { get; }`  
  True for values a mod registered (`Tunables.RegisterSystem`).
- `bool IsRedirectedGetter { get; }`  
  True for game values that are read-only getters in the game, made tunable by redirecting their readers.
- `double? Min { get; }`  
  Lowest allowed value, if the owner set one (the final value is clamped to it).
- `double? Max { get; }`  
  Highest allowed value, if the owner set one.
- `string Description { get; }`  
  Player-facing text saying what the value does, shown in the settings menu tooltip. The owning mod's own description wins; otherwise it comes from a FtdModApi.descriptions.json file or `Tunables.Describe` (FtdModApi ships one for every game value). Empty when nobody described it.
- `string Note { get; }`  
  Technical note for modders (e.g. how a read-only game value was made tunable). Empty if none.
- `string Units { get; }`  
  Units, e.g. "s" or "damage" (mod values; empty for game values).
- `TunableKind Kind { get; }`
- `double DefaultValue { get; }`  
  The game's own value, captured before any mod changed it. Bools are 0 or 1.
- `double CurrentValue { get; }`  
  The value the game is using right now. Bools are 0 or 1.
- `FieldInfo Field { get; }`  
  Raw field for game values (null for mod values). Unstable: it can be renamed or removed by any game update.

## TunableInt

```csharp
public sealed class TunableInt : TunableValue
```

A whole-number value in a `TunableSystem`.

**Properties**

- `int Value { get; }`  
  The current value.

Also has everything from [`TunableValue`](tunables.md#tunablevalue).

## TunableKind

```csharp
public enum TunableKind
```

The value type of a `TunableInfo`.

| Value | Number | Meaning |
|---|---|---|
| `Float` | 0 |  |
| `Int` | 1 |  |
| `Double` | 2 |  |
| `Bool` | 3 |  |

## Tunables.Change

```csharp
public struct Tunables.Change
```

One change made to a tunable, for menus and reports.

**Properties**

- `string ModId { get; }`  
  The mod that made it ("Player" for the settings menu).
- `string Operation { get; }`  
  "set", "add" or "multiply".
- `double Value { get; }`
- `int Priority { get; }`

## TunableSystem

```csharp
public sealed class TunableSystem
```

A group of values owned by one mod, e.g. a "Bulldozers" system with BaseDamage and DesignSpeedModifier. Create it with `Tunables.RegisterSystem`, then declare values with `TunableSystem.Float`, `TunableSystem.Int` and `TunableSystem.Bool`.

```csharp
var dozers = Tunables.RegisterSystem("BulldozerMod", "Bulldozers", "Bulldozer blades and drive.");
var baseDamage = dozers.Float("BaseDamage", 500f, min: 0f, description: "Damage per blade hit.", units: "damage");
// later, wherever it is needed (cheap, thread-safe, always the current value):
float damage = baseDamage.Value;
```

 Other mods change it like any game value: `Tunables.Multiply("OtherMod", "Bulldozers.BaseDamage", 1.5)`, or in FtdModApi.tunables.json: `"Bulldozers.BaseDamage": { "multiply": 1.5 }`.

**Properties**

- `string ModId { get; }`  
  The mod that registered the system.
- `string Name { get; }`  
  The system's name: the first part of every key, e.g. "Bulldozers".
- `string Description { get; }`
- `IReadOnlyList<TunableValue> Values { get; }`  
  The values declared so far.

**Methods**

- `TunableFloat Float(string name, float defaultValue, float? min = default, float? max = default, string description = null, string units = null)`  
  Declares a decimal value. Min and max clamp the final value after every mod's change.
- `TunableInt Int(string name, int defaultValue, int? min = default, int? max = default, string description = null, string units = null)`  
  Declares a whole-number value (changes are rounded).
- `TunableBool Bool(string name, bool defaultValue, string description = null)`  
  Declares an on/off value (other mods can only Set it).
- `ModifierPipeline<TContext> CreatePipeline<TContext>(string name) where TContext : class`  
  Publishes a hook other mods can add modifiers to, with the same priority and fault-isolation rules as the API's own hooks. Your own code runs it with `pipeline.Run(context)` wherever the hook belongs.

  ```csharp
  public static readonly ModifierPipeline<DozerHit> Hit = dozers.CreatePipeline<DozerHit>("Hit");
  // in your bulldozer code: Hit.Run(context);
  ```
- `ApiEvent<TArgs> CreateEvent<TArgs>(string name)`  
  Publishes an event other mods can subscribe to. Your own code raises it with `evt.Raise(args)`.

## TunableValue

```csharp
public abstract class TunableValue
```

One value in a `TunableSystem`. Reading it is cheap and safe from any thread.

**Properties**

- `TunableSystem System { get; }`
- `string Name { get; }`
- `string Key { get; }`  
  "System.Name", the key other mods and JSON files use.
- `TunableKind Kind { get; }`
- `double DefaultValue { get; }`  
  The value the owning mod declared.
- `double AsDouble { get; }`  
  The current value as a double (bools are 0 or 1).
- `TunableInfo Info { get; }`  
  Full description, defaults and who changed it.

**Events**

- `event Action<TunableValue> Changed`  
  Raised (on the thread that made the change) when another mod or the player changes the value. Useful when your mod caches something computed from it.
