<!-- Written by RunApiDocs.ps1 from the XML comments in FtdModApi/. Edit the comments, not this file. -->

# Craft data and modules

Keep your mod's data on a craft.

[All pages](README.md)

## Types on this page

- [`CraftData`](#craftdata)
- [`CraftModules`](#craftmodules)
- [`CraftModule`](#craftmodule)
- [`CraftModuleInfo`](#craftmoduleinfo)

## CraftData

```csharp
public static class CraftData
```

Values a mod keeps on a craft (a MainConstruct: ship, plane, fortress...). They are saved with the craft: in its blueprint file, in campaign saves, and when a craft leaves play and comes back. Text values (or JSON with `CraftData.GetJson` / `CraftData.SetJson`), per mod and key.

Values belong to the design as saved: every craft spawned from a saved blueprint file starts with the values it was saved with (copies and other players' downloads too). Retrofitting a craft to another design takes that design's values. Values of mods that aren't installed are kept, so a craft saved without your mod still has its values when the mod comes back.

Every machine in a multiplayer game loads the values the craft was spawned with; later changes are not synced (send them with `ModNet` if clients need them), and a client keeps its own copy when a craft goes out of play.

```csharp
CraftData.Set(craft, "MyMod", "kills", "3");
int kills = int.TryParse(CraftData.Get(craft, "MyMod", "kills"), out var k) ? k : 0;
```

**Methods**

- `static string Get(MainConstruct craft, string modId, string key)`  
  The value, or null when there is none (or the craft is null).
- `static void Set(MainConstruct craft, string modId, string key, string value)`  
  Sets the value; null removes it. Any thread.
- `static bool Has(MainConstruct craft, string modId, string key)`  
  True when the craft has a value for the key.
- `static T GetJson<T>(MainConstruct craft, string modId, string key, T fallback = null)`  
  The value read as JSON, or the fallback when there is none or it can't be read.
- `static void SetJson<T>(MainConstruct craft, string modId, string key, T value)`  
  Stores the value as JSON (null removes it).
- `static void Clear(MainConstruct craft, string modId)`  
  Removes every value of the mod from the craft.
- `static IReadOnlyList<string> Keys(MainConstruct craft, string modId)`  
  The keys the mod has on the craft.

## CraftModules

```csharp
public static class CraftModules
```

Registers and finds craft modules (`CraftModule`).

**Properties**

- `static IReadOnlyList<CraftModuleInfo> All { get; }`  
  Every registered module type.

**Methods**

- `static CraftModuleInfo Register<T>(string modId, string id, Func<MainConstruct, bool> appliesTo = null) where T : CraftModule, new()`  
  Attaches a new T to every craft that spawns from now on (register in OnLoad). The mod id and id name the saved data: keep them the same between versions. appliesTo can limit it to some craft (e.g. `c => c is Fortress`... any test on the MainConstruct); it is checked once, when the craft spawns.
- `static T Get<T>(MainConstruct craft) where T : CraftModule`  
  The craft's module of type T, or null.
- `static IReadOnlyList<CraftModule> Of(MainConstruct craft)`  
  All modules on the craft.

## CraftModule

```csharp
public abstract class CraftModule
```

A mod's object attached to each craft: created when the craft spawns (with what it saved last time), asked for its data whenever the craft is saved, updated every frame if it wants, and told when the craft is removed. Register the class with `CraftModules.Register`.

A module exists on every machine in multiplayer (each machine has its own copy of the craft). Use `ModNet` to keep clients in step when the host changes something. `CraftModule.OnSave` can run on a worker thread (the game saves craft off the main thread at times): only read your own fields there.

**Properties**

- `MainConstruct Craft { get; }`  
  The craft. Game object.
- `CraftModuleInfo Info { get; }`  
  What was registered for this module.
- `FrameChange FrameChange { get; }`  
  How block positions moved since the craft was saved, or null when they didn't (the usual case). Set when the player moved the vehicle's origin or rotated the design in the loader: every block then has new coordinates. If your saved data contains block positions, run them through `FrameChange.Point(position)` (and rotations through `Orientation`) in `CraftModule.OnSpawned`. Game object.

**Methods**

- `protected virtual void OnSpawned(string savedData)`  
  The craft has spawned (blocks, force, name and position are all set). savedData is what `CraftModule.OnSave` returned when it was last saved, or null for a new craft (or one saved without this module). If this throws, the module never saves, so the data it couldn't read is kept.
- `protected virtual string OnSave()`  
  The craft is being saved. Return the text to keep (null keeps nothing).
- `protected virtual void OnUpdate()`  
  Every frame on the main thread while the craft exists. Only called for modules that override it.
- `protected virtual void OnRemoved()`  
  The craft is being removed from the game (destroyed, deleted, pulled out of play, mode change). Called while it is still intact. Not called when the game quits.

## CraftModuleInfo

```csharp
public sealed class CraftModuleInfo
```

A registered craft module.

**Properties**

- `string ModId { get; }`
- `string Id { get; }`
- `Type Type { get; }`
