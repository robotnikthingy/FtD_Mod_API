<!-- Written by RunApiDocs.ps1 from the XML comments in FtdModApi/. Edit the comments, not this file. -->

# Breadboards, Lua and keybinds

Breadboard components, Lua functions and rebindable keys.

[All pages](README.md)

## Types on this page

- [`BreadboardComponents`](#breadboardcomponents)
- [`KeyBinds`](#keybinds)
- [`LuaFunctions`](#luafunctions)
- [`BreadboardComponentInfo`](#breadboardcomponentinfo)
- [`BreadboardKind`](#breadboardkind)
- [`BreadboardKinds`](#breadboardkinds)
- [`BreadboardSetting`](#breadboardsetting)
- [`KeyBind`](#keybind)
- [`KeyCombo`](#keycombo)
- [`KeyModifiers`](#keymodifiers)
- [`LuaCall`](#luacall)
- [`LuaFunctionInfo`](#luafunctioninfo)
- [`MissingBreadboardComponent`](#missingbreadboardcomponent)
- [`ModBreadboardComponent`](#modbreadboardcomponent)
- [`NumberSetting`](#numbersetting)
- [`TextSetting`](#textsetting)
- [`ToggleSetting`](#togglesetting)

## BreadboardComponents

```csharp
public static class BreadboardComponents
```

Mod components for players' breadboards. Write a class deriving from `ModBreadboardComponent` and register it in your plugin's OnLoad; it appears under "New Component Inventory" on the chosen breadboards.

**Properties**

- `static IReadOnlyList<BreadboardComponentInfo> All { get; }`  
  Every registered component.

**Methods**

- `static BreadboardComponentInfo Register<T>(string modId, string id, string name, string description = null, BreadboardKinds kinds = BreadboardKinds.VehicleAndAi) where T : ModBreadboardComponent, new()`  
  Adds a component to players' breadboards. Call on the main thread in your plugin's OnLoad (the AI breadboard takes its list when the block is placed, so later registrations only reach AI breadboards placed after). The mod id and id are what saved crafts refer to: never change them, or players' components become "missing". The name and description can change.
- `static Guid IdFor(string modId, string id)`  
  The id the game saves for a mod component.
- `static bool IsModComponentId(Guid id)`  
  True when the id belongs to a mod component (registered or not).

## KeyBinds

```csharp
public static class KeyBinds
```

Mod keybinds: register them in your plugin's OnLoad, and the player can rebind them in the FtdModApi settings window.

```csharp
var boost = KeyBinds.Register("MyMod", "boost", "Engine boost", new KeyCombo(KeyCode.B, KeyModifiers.Ctrl), "Doubles engine power for 5 s.");
boost.OnPressed(e => StartBoost());
```

**Fields**

- `const string FileName = "FtdModApi.keybinds.json"`  
  The file name, in the root of the game's user folder.

**Properties**

- `static string FilePath { get; }`  
  Full path of the keybinds file (null until the API has started).
- `static IReadOnlyList<KeyBind> All { get; }`  
  Every registered keybind, in registration order.

**Methods**

- `static KeyBind Register(string modId, string id, string name, KeyCombo defaultCombo, string description = null, bool worksWhileTyping = false)`  
  Registers a keybind (or returns the one already registered with this mod and id). Use KeyCombo.None as the default to ship it unbound.
- `static KeyBind Find(string fullId)`  
  The keybind with this "ModId.Id", or null.
- `static IReadOnlyList<KeyBind> ConflictsWith(KeyBind bind)`  
  Other mod keybinds using the same combination (none for an unbound one).

## LuaFunctions

```csharp
public static class LuaFunctions
```

Functions mods add to players' Lua scripts. Each mod gets a table under `Mods`: a function registered as ("MyMod", "Boost") is called from a Lua box as `Mods.MyMod.Boost(5)` (or `Mods["My Mod"].Boost(5)` when the mod id has spaces); use a dot, not a colon. Register on the main thread, ideally in your plugin's OnLoad (functions registered later still reach running scripts). Scripts can't change or remove the functions. A Lua box's Update runs on the host only, but the code outside Update also runs once on multiplayer clients when it loads.

```csharp
LuaFunctions.Register("MyMod", "CraftName", call => call.Construct?.GetName(), "The name of the craft running the script.");
// Lua:  I:Log(Mods.MyMod.CraftName())
```

**Fields**

- `const string TableName = "Mods"`  
  The name of the global table that holds every mod's functions.

**Properties**

- `static IReadOnlyList<LuaFunctionInfo> All { get; }`  
  Every registered function.

**Methods**

- `static LuaFunctionInfo Register(string modId, string name, Func<LuaCall, object> handler, string description = null)`  
  Adds a function to players' Lua scripts. The handler runs on the game's thread while the script runs; return a number, string, bool, null, or a game value Lua already knows (Vector3, ...). Throwing stops that Lua box with your message shown in its error box, like a Lua error.

## BreadboardComponentInfo

```csharp
public sealed class BreadboardComponentInfo
```

A registered mod breadboard component.

**Properties**

- `string ModId { get; }`
- `string Id { get; }`  
  The id given at registration. Saved crafts refer to the component by mod id + this id.
- `string Name { get; }`
- `string Description { get; }`
- `Type Type { get; }`
- `Guid Guid { get; }`  
  The id the game saves, made from the mod id and component id.
- `BreadboardKinds Kinds { get; }`

## BreadboardKind

```csharp
public enum BreadboardKind
```

The kind of breadboard a component is on.

| Value | Number | Meaning |
|---|---|---|
| `Unknown` | 0 |  |
| `Vehicle` | 1 |  |
| `Ai` | 2 |  |
| `Missile` | 3 |  |

## BreadboardKinds

```csharp
[Flags] public enum BreadboardKinds
```

Which breadboards a mod component can be placed on.

| Value | Number | Meaning |
|---|---|---|
| `Vehicle` | 1 | The ordinary breadboard block. |
| `Ai` | 2 | The AI breadboard (it also offers everything the ordinary breadboard has). |
| `Missile` | 4 | The missile breadboard. |
| `VehicleAndAi` | 3 |  |
| `All` | 7 |  |

## BreadboardSetting

```csharp
public abstract class BreadboardSetting
```

A setting of a mod breadboard component, saved with the craft.

**Properties**

- `string Key { get; }`  
  The name it is saved under. Don't change it between versions, or players lose the value.
- `string Label { get; }`
- `string Description { get; }`

## KeyBind

```csharp
public sealed class KeyBind
```

A keybind registered by a mod. The player can rebind it in the FtdModApi settings window (Keybinds tab); their choice is saved to FtdModApi.keybinds.json in the game's player folder. React to it with `KeyBind.OnPressed`, `Input.KeyPressed`, or by checking `KeyBind.IsHeld`.

**Properties**

- `string ModId { get; }`
- `string Id { get; }`  
  The id within the mod.
- `string FullId { get; }`  
  "ModId.Id": the key in the keybinds file.
- `string Name { get; }`  
  The name shown to players.
- `string Description { get; }`
- `KeyCombo Default { get; }`  
  The mod's default combination.
- `KeyCombo Current { get; }`  
  The combination in use: the player's, or the default.
- `bool IsPlayerSet { get; }`  
  True when the player rebound (or unbound) it.
- `bool WorksWhileTyping { get; }`  
  False (the default): ignored while the player is typing in a text box (chat, a name field). True: always.
- `bool IsHeld { get; }`  
  True while the key and exactly its modifiers are held.

**Methods**

- `Registration OnPressed(Action<KeyBindEvent> handler, int priority = 0)`  
  Runs your handler each time this key is pressed. Same as subscribing to KeyPressed and filtering.
- `Registration OnReleased(Action<KeyBindEvent> handler, int priority = 0)`  
  Runs your handler each time this key is released (after a press that was reported; also when the player rebinds it while held).

## KeyCombo

```csharp
public struct KeyCombo : IEquatable<KeyCombo>
```

A key plus modifiers, e.g. Ctrl+Shift+K. `KeyCombo.None` means unbound.

**Constructors**

- `KeyCombo(KeyCode key, KeyModifiers modifiers = KeyModifiers.None)`

**Properties**

- `KeyCode Key { get; }`
- `KeyModifiers Modifiers { get; }`
- `static KeyCombo None { get; }`  
  No key (unbound).
- `bool IsNone { get; }`

**Methods**

- `static bool TryParse(string text, out KeyCombo combo)`  
  Reads "Ctrl+Shift+K", "F5", "Alt+Keypad1" or "None" (Unity KeyCode names; case does not matter).

## KeyModifiers

```csharp
[Flags] public enum KeyModifiers
```

Modifier keys of a key combination.

| Value | Number | Meaning |
|---|---|---|
| `None` | 0 |  |
| `Ctrl` | 1 |  |
| `Shift` | 2 |  |
| `Alt` | 4 |  |

## LuaCall

```csharp
public sealed class LuaCall
```

One call of a mod Lua function: its arguments and the Lua box that made it.

**Properties**

- `LuaBox Box { get; }`  
  The Lua box running the script. Game object.
- `MainConstruct Construct { get; }`  
  The craft the Lua box is on.
- `int Count { get; }`  
  How many arguments the script passed.

**Methods**

- `DynValue Arg(int i)`  
  The raw Lua value of argument i (0-based). Nil when there is none.
- `double Number(int i, double fallback = 0)`  
  Argument i as a number, or the fallback when it is missing or not a number.
- `string String(int i, string fallback = null)`  
  Argument i as text, or the fallback when it is missing.
- `bool Bool(int i, bool fallback = false)`  
  Argument i as true/false (Lua rules: only nil and false are false), or the fallback when missing.
- `object Object(int i)`  
  Argument i converted to a .NET object (number, string, table, game object), or null.

## LuaFunctionInfo

```csharp
public sealed class LuaFunctionInfo
```

A registered mod Lua function.

**Properties**

- `string ModId { get; }`
- `string Name { get; }`
- `string Description { get; }`
- `string LuaName { get; }`  
  How players call it, e.g. Mods.MyMod.Boost().

## MissingBreadboardComponent

```csharp
public sealed class MissingBreadboardComponent : ModBreadboardComponent
```

Stands in for a component whose mod is not installed (or no longer registers it). It keeps the component's place, links and settings so the craft can be saved without losing them; it outputs nothing.

**Properties**

- `override Guid ComponentTypeId { get; }`
- `string ModId { get; }`  
  The mod the component came from, if known.
- `string ComponentName { get; }`  
  The component's name, if known.
- `protected override string Label { get; }`
- `override string Description { get; }`
- `override int MinInputs { get; }`
- `override int MaxInputs { get; }`
- `override int MinOutputs { get; }`
- `override int MaxOutputs { get; }`

**Methods**

- `override string DescribeInput(int i)`
- `override string DescribeOutput(int i)`
- `protected override void Compute()`

Also has everything from [`ModBreadboardComponent`](breadboards-lua-input.md#modbreadboardcomponent).

## ModBreadboardComponent

```csharp
public abstract class ModBreadboardComponent : Component
```

Base class for a breadboard component added by a mod. Derive from it, add inputs, outputs and settings in the constructor, compute the outputs in `ModBreadboardComponent.Compute`, and register it with `BreadboardComponents.Register`.

Keep everything the player sets in settings (`ModBreadboardComponent.AddNumberSetting` and friends): they are saved with the craft, copied with prefabs and synced in multiplayer. Don't add your own game Var properties. If a player loads a craft without your mod, the component is kept (shown as missing) with its settings and links, so it comes back when the mod does.

```csharp
public class Scale : ModBreadboardComponent
{
    private readonly NumberSetting _factor;
    public Scale()
    {
        AddInput("Value");
        AddOutput("Scaled");
        _factor = AddNumberSetting("factor", "Factor", 2, -10, 10, 0.1);
    }
    protected override void Compute() => Out(0, InNumber(0) * _factor.Value);
}
// in OnLoad:
BreadboardComponents.Register<Scale>("MyMod", "scale", "Scale", "Multiplies the input by a factor.");
```

**Fields**

- `const uint ModDataIndex = 7777`  
  The save index of `ModBreadboardComponent.ModData`; don't use it for anything else in a component.

**Properties**

- `VarString ModData { get; set; }`  
  Everything about this component that is saved: its identity and its settings. Managed by the API; don't change it yourself.
- `BreadboardComponentInfo Info { get; }`  
  What was registered for this component; null for a missing mod's component.
- `Board Board { get; }`  
  The board this component is on. Game object.
- `BreadboardKind Kind { get; }`  
  Which kind of breadboard it is on.
- `MainConstruct Construct { get; }`  
  The craft the breadboard is on (for a missile breadboard, the craft that launched the missile). Null in the prefab editor and while the board is not on a craft.
- `Block BreadboardBlock { get; }`  
  The breadboard block (vehicle, AI or missile breadboard). Game object.
- `Missile Missile { get; }`  
  On a missile breadboard, the missile being computed right now (one board runs once per missile), else null. Game object.
- `override int MinInputs { get; }`
- `override int MaxInputs { get; }`
- `override int MinOutputs { get; }`
- `override int MaxOutputs { get; }`
- `protected virtual string Label { get; }`  
  Text shown on the component on the board. Defaults to its name.
- `override string Description { get; }`
- `IReadOnlyList<BreadboardSetting> Settings { get; }`  
  The settings, in the order they were added.
- `override Guid ComponentTypeId { get; }`

**Methods**

- `protected int AddInput(string name, string description = null)`  
  Adds an input pin (call in the constructor). Returns its index.
- `protected int AddOutput(string name, string description = null)`  
  Adds an output pin (call in the constructor). Returns its index.
- `protected bool IsConnected(int input)`  
  True when input i has a link to it.
- `protected double InNumber(int input, double fallback = 0)`  
  Input i as a number (vectors give their length), or the fallback when nothing is linked.
- `protected bool InBool(int input, bool fallback = false)`  
  Input i as true/false: true when it is above 0. The fallback when nothing is linked.
- `protected Vector3 InVector(int input, Vector3 fallback = default)`  
  Input i as a vector (a rotation gives its forward direction), or the fallback.
- `protected Quaternion InRotation(int input, Quaternion? fallback = default)`  
  Input i as a rotation, or the fallback (identity when not given).
- `protected string InText(int input, string fallback = "")`  
  Input i as text, or the fallback.
- `protected void Out(int output, double value)`  
  Sets output i to a number.
- `protected void Out(int output, bool value)`  
  Sets output i to 1 (true) or 0 (false).
- `protected void Out(int output, Vector3 value)`  
  Sets output i to a vector.
- `protected void Out(int output, Quaternion value)`  
  Sets output i to a rotation.
- `protected void Out(int output, string value)`  
  Sets output i to text.
- `protected void OutInteger(int output, long value)`  
  Sets output i to a whole number (the breadboard's 64-bit integer type).
- `protected void Remember(int slot, double value)`  
  Remembers a number until the next run, in slot 0-4. Use this instead of fields for anything that changes while running: a missile breadboard runs the same component once for every missile, and this memory is kept per missile. Not saved.
- `protected double Recall(int slot, double fallback = 0)`  
  A number stored with `ModBreadboardComponent.Remember`, or the fallback if none was.
- `protected abstract void Compute()`  
  Reads the inputs and sets the outputs, every time the board runs. Runs on one of the game's worker threads, like the game's own components: keep it quick, reading the craft is fine, but don't create or destroy game objects or touch the UI (post that with MainThread.Post). An exception is logged once and the outputs keep their last values.
- `override bool Run()`
- `override string GetString()`
- `override string DescribeInput(int i)`
- `override string DescribeOutput(int i)`
- `override string DescribeOutputLink(int index)`
- `override void PopulateSegment(CircuitComponentEditorSegment segment, CircuitBoardDisplay displayer)`
- `protected NumberSetting AddNumberSetting(string key, string label, double defaultValue, double min, double max, double step = 0.01, string description = null)`  
  Adds a number the player sets with a slider (call in the constructor).
- `protected ToggleSetting AddToggleSetting(string key, string label, bool defaultValue, string description = null)`  
  Adds an on/off switch (call in the constructor).
- `protected TextSetting AddTextSetting(string key, string label, string defaultValue = "", string description = null)`  
  Adds a text box (call in the constructor).

## NumberSetting

```csharp
public sealed class NumberSetting : BreadboardSetting
```

A number setting (a slider in the component's editor).

**Properties**

- `double Min { get; }`
- `double Max { get; }`
- `double Step { get; }`
- `double Default { get; }`
- `double Value { get; set; }`  
  The value (kept between Min and Max). Setting it saves and syncs it; do that from the main thread.

Also has everything from [`BreadboardSetting`](breadboards-lua-input.md#breadboardsetting).

## TextSetting

```csharp
public sealed class TextSetting : BreadboardSetting
```

A text setting.

**Properties**

- `string Default { get; }`
- `string Value { get; set; }`  
  The value. Setting it saves and syncs it; do that from the main thread.

Also has everything from [`BreadboardSetting`](breadboards-lua-input.md#breadboardsetting).

## ToggleSetting

```csharp
public sealed class ToggleSetting : BreadboardSetting
```

An on/off setting.

**Properties**

- `bool Default { get; }`
- `bool Value { get; set; }`  
  The value. Setting it saves and syncs it; do that from the main thread.

Also has everything from [`BreadboardSetting`](breadboards-lua-input.md#breadboardsetting).
