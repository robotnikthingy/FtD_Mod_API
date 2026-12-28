<!-- Written by RunApiDocs.ps1 from the XML comments in FtdModApi/. Edit the comments, not this file. -->

# Core

Entry point, feature checks, logging, and the modifier pipelines everything else uses.

[All pages](README.md)

## Types on this page

- [`Features`](#features)
- [`FtdApi`](#ftdapi)
- [`Lifecycle`](#lifecycle)
- [`Priority`](#priority)
- [`ApiEvent<TArgs>`](#apieventtargs)
- [`ApiPlugin`](#apiplugin)
- [`CallbackList<TArg>`](#callbacklisttarg)
- [`FeatureInfo`](#featureinfo)
- [`FeatureState`](#featurestate)
- [`ModifierPipeline<TContext>`](#modifierpipelinetcontext)
- [`ModLog`](#modlog)
- [`Registration`](#registration)

## Features

```csharp
public static class Features
```

Every API feature and whether it survived the current game build. Mods should check `Features.IsAvailable` before relying on a feature, so a game update degrades gracefully instead of silently doing nothing.

**Fields**

- `const string BlockDamage = "Damage.Block"`
- `const string BlockDamagedEvent = "Damage.BlockDamagedEvent"`
- `const string ProjectileLaunch = "Damage.ProjectileLaunch"`
- `const string ProjectileSource = "Damage.ProjectileSource"`
- `const string Explosion = "Damage.Explosion"`
- `const string PierceShed = "Damage.PierceShed"`
- `const string MainMenuEvent = "Lifecycle.MainMenu"`
- `const string ArmourClass = "Blocks.ArmourClass"`
- `const string BlockHealth = "Blocks.Health"`
- `const string BlockStoppingPower = "Blocks.StoppingPower"`
- `const string Tunables = "Tunables"`
- `const string ReadOnlyTunables = "Tunables.ReadOnly"`
- `const string SettingsMenu = "Settings.Menu"`
- `const string ContentItems = "Content.Items"`
- `const string ContentShellParts = "Content.ShellParts"`
- `const string ContentPaste = "Content.PreventPaste"`
- `const string ShellPartRegistry = "Content.ShellPartRegistry"`
- `const string ShellPartBehaviour = "Content.ShellPartBehaviour"`
- `const string CramPellets = "Content.CramPellets"`
- `const string CramShellStats = "Cram.ShellStats"`
- `const string MissilePartRegistry = "Content.MissilePartRegistry"`
- `const string MissilePartBehaviour = "Content.MissilePartBehaviour"`
- `const string ApsShellStats = "Aps.ShellStats"`
- `const string ApsLoaderTiming = "Aps.LoaderTiming"`
- `const string ApsGaugeCap = "Aps.GaugeCap"`
- `const string ApsPayloads = "Aps.Payloads"`
- `const string EventTicks = "Events.Ticks"`
- `const string EventBuildMode = "Events.BuildMode"`
- `const string EventConstructLifecycle = "Events.Constructs.Lifecycle"`
- `const string EventConstructPlay = "Events.Constructs.Play"`
- `const string EventConstructScrap = "Events.Constructs.Scrap"`
- `const string EventConstructTeam = "Events.Constructs.Team"`
- `const string EventSubconstructs = "Events.Constructs.Subconstructs"`
- `const string EventBlockBuild = "Events.Blocks.Build"`
- `const string EventBlockDestroyed = "Events.Blocks.Destroyed"`
- `const string EventBlockRepaired = "Events.Blocks.Repaired"`
- `const string EventWeapons = "Events.Weapons"`
- `const string EventAps = "Events.Aps"`
- `const string EventCram = "Events.Cram"`
- `const string EventMissiles = "Events.Missiles"`
- `const string EventProjectiles = "Events.Projectiles"`
- `const string EventSession = "Events.Session"`
- `const string EventPlayers = "Events.Players"`
- `const string EventResources = "Events.Resources"`
- `const string EventCampaign = "Events.Campaign"`
- `const string EventAi = "Events.Ai"`
- `const string EventDetection = "Events.Detection"`
- `const string EventHacking = "Events.Hacking"`
- `const string EventWalkers = "Events.Walkers"`
- `const string HackingRules = "Hacking.Rules"`
- `const string WalkerPower = "Walkers.SupportPower"`
- `const string MissileJamming = "Missiles.Jamming"`
- `const string MissileDecoys = "Missiles.Decoys"`
- `const string SmokeObscuration = "Smoke.Obscuration"`
- `const string DetectionSignatures = "Detection.Signatures"`
- `const string SupplyLines = "Campaign.SupplyLines"`
- `const string BuildProblems = "Build.Problems"`
- `const string EventLua = "Events.Lua"`
- `const string LuaFunctions = "Lua.Functions"`
- `const string Keybinds = "Input.Keybinds"`
- `const string EventUi = "Events.Ui"`
- `const string BreadboardComponents = "Breadboard.Components"`
- `const string ModNet = "Net.ModNet"`
- `const string CraftData = "Craft.Data"`

**Properties**

- `static IReadOnlyList<FeatureInfo> All { get; }`  
  All registered features, sorted by id.

**Methods**

- `static bool IsAvailable(string id)`  
  True when the feature is `FeatureState.Available` or `FeatureState.Degraded`.
- `static FeatureInfo Get(string id)`  
  Status of one feature, or null if the id is unknown.

## FtdApi

```csharp
public static class FtdApi
```

Entry point for mods built on the API.

To use the API from your mod:

1. Reference FtdModApi.dll (and 0Harmony.dll if you write your own patches). Do not ship either with your mod.
2. Add "FtdModApi" to "depends" in your plugin.json, so FtD loads the API first.
3. Register modifiers in your plugin's OnLoad, e.g. `DamageApi.ProjectileLaunch.Add("MyMod", ctx => ctx.KineticDamage *= 1.2f);`

**Fields**

- `const string ModId = "FtdModApi"`  
  Id the API uses for its own log lines and Harmony instance.

**Properties**

- `static Version Version { get; }`  
  API version. Minor bumps add features; a major bump means something was removed or changed.
- `static bool IsReady { get; }`  
  True once the API has applied its patches (during its own OnLoad).
- `static string GameVersion { get; }`  
  The game version string the API is running under, e.g. "4.4.4".
- `static bool VerboseLogging { get; }`  
  True when verbose logging is on. Turn it on with "FtdModApi.VerboseLogging": true in any FtdModApi.tunables.json.

**Methods**

- `static ModLog GetLog(string modId)`  
  A logger that prefixes every line with your mod id.
- `static void Require(Version minimum, string modId)`  
  Throws if the API is older than your mod needs. Call it first thing in your OnLoad: `FtdApi.Require(new Version(0, 1, 0), "MyMod");` FtD then lists your mod as failed with a clear reason.

## Lifecycle

```csharp
public static class Lifecycle
```

Game lifecycle events mods commonly need.

**Properties**

- `static bool MainMenuReached { get; }`  
  True once the main menu has been shown for the first time this session.
- `static ApiEvent<EventArgs> MainMenuEntered { get; }`  
  Raised every time the main menu appears, once it is on screen (so a window opened here is on top of it). Not raised when the launcher goes straight to the designer. For one-time setup use `Lifecycle.WhenMainMenuReady`, which runs on every launch. Feature id: `Features.MainMenuEvent`.

**Methods**

- `static void WhenMainMenuReady(string modId, Action action)`  
  Runs `action` once, the first time the main menu is shown (immediately if it already was). Some game systems, notably UI styles, are not ready while plugins load; code that patches or builds UI should wait for this. It replaces the "patch on MainMenuChangeSequence.StartFromChange" trick several existing mods copy.

## Priority

```csharp
public static class Priority
```

Standard priorities for modifiers. Lower runs first. Within the same priority, modifiers run in order of mod id, then registration order, so the result does not depend on mod load order. Any int works; these are conventions so independent mods compose predictably.

**Fields**

- `const int Add = 100`  
  Flat additions/subtractions (e.g. +50 damage).
- `const int Multiply = 200`  
  Percentage scaling (e.g. x1.2 damage). Multipliers commute, so they stack cleanly.
- `const int Override = 300`  
  Replace the value outright. The last override wins, so use sparingly.
- `const int Clamp = 400`  
  Clamp to limits after everything else (e.g. never more than 10k per block).
- `const int Observe = 1000`  
  Read-only observers that want the final value. Should not change anything.

## ApiEvent\<TArgs>

```csharp
public sealed class ApiEvent<TArgs> : CallbackList<TArgs>
```

A notification that something happened. Handlers cannot change the outcome; use a `ModifierPipeline` for that.

**Methods**

- `Registration Subscribe(string modId, Action<TArgs> handler, int priority = 0, string name = null)`  
  Subscribes a handler. Handlers run in priority order like modifiers.
- `void Raise(TArgs args)`  
  Notifies every handler. The API raises its own events; call this for events your mod published.

Also has everything from [`CallbackList<TArg>`](core.md#callbacklisttarg).

## ApiPlugin

```csharp
public sealed class ApiPlugin : GamePlugin_PostLoad, GamePlugin
```

Namespace `FtdModApi.Core`.

The plugin FtD's PluginLoader instantiates. Kept free of Harmony types so the assembly resolver is installed before anything asks for 0Harmony.

**Properties**

- `string name { get; }`
- `Version version { get; }`

**Methods**

- `void OnLoad()`
- `void OnSave()`
- `bool AfterAllPluginsLoaded()`

## CallbackList\<TArg>

```csharp
public abstract class CallbackList<TArg>
```

Ordered list of callbacks with per-callback fault isolation. Shared by modifier pipelines and events. Reads are lock-free (copy-on-write array), because damage hooks run on the game's worker threads.

**Constructors**

- `protected CallbackList(string id)`

**Fields**

- `const int MaxFailures = 5`  
  A callback that throws this many times is switched off so it cannot keep breaking the game.

**Properties**

- `string Id { get; }`  
  Name used in logs, e.g. "Damage.Block".
- `bool IsEmpty { get; }`  
  True when nothing is registered. Hooks check this first so unused features cost almost nothing.
- `int Count { get; }`  
  Number of registered callbacks (including any switched off after repeated failures).

**Methods**

- `protected Registration AddEntry(string modId, Action<TArg> callback, int priority, string name)`
- `void RemoveAll(string modId)`  
  Removes every callback registered by a mod.
- `protected void Invoke(TArg arg)`

## FeatureInfo

```csharp
public sealed class FeatureInfo
```

Status of one API feature.

**Properties**

- `string Id { get; }`  
  Stable id, e.g. "Damage.Block". Use these with `Features.IsAvailable`.
- `string Description { get; }`
- `FeatureState State { get; }`
- `string Detail { get; }`  
  Why the feature is degraded or unavailable; empty when it is fine.

## FeatureState

```csharp
public enum FeatureState
```

Whether an API feature is working in the current game build.

| Value | Number | Meaning |
|---|---|---|
| `Pending` | 0 | Not attempted yet (the API is still loading, or the feature waits for the main menu). |
| `Available` | 1 | All of the feature's patches applied and passed their checks. |
| `Degraded` | 2 | Some patches failed. The feature works but with gaps, described in `FeatureInfo.Detail`. |
| `Unavailable` | 3 | The feature's required patches failed, usually because a game update changed the code it hooks. |

## ModifierPipeline\<TContext>

```csharp
public sealed class ModifierPipeline<TContext> : CallbackList<TContext> where TContext : class
```

A chain of modifiers that each get to change a mutable context object, in priority order. This is how the API lets several mods change the same game value without overwriting each other.

```csharp
DamageApi.Block.Add("MyMod", ctx => { if (ctx.DamageType == ApiDamageType.Explosive) ctx.Damage *= 1.25f; });
```

**Methods**

- `Registration Add(string modId, Action<TContext> modifier, int priority = 200, string name = null)`  
  Registers a modifier. Keep it fast: some pipelines run thousands of times per second, on worker threads.

  - `modId`: Your mod's id (used in logs and for `CallbackList.RemoveAll`).
  - `modifier`: Changes the context in place.
  - `priority`: When to run relative to other modifiers; see `Priority`.
  - `name`: Optional label for logs. Defaults to the method name.
- `void Run(TContext context)`  
  Runs every modifier on the context, in priority order. The API runs its own pipelines; call this for pipelines your mod published with `TunableSystem.CreatePipeline`.

Also has everything from [`CallbackList<TArg>`](core.md#callbacklisttarg).

## ModLog

```csharp
public sealed class ModLog
```

Prefixed logger for one mod. Writes to the normal FtD log (Player.log / the in-game console). Get one with `FtdApi.GetLog`. The game's log file leaves out a line repeated within 0.1 s of game time and writes any one line at most 51 times; lines written through this logger get " (repeat N)" added instead of being left out.

**Properties**

- `string ModId { get; }`  
  The id this logger prefixes every line with.
- `static bool VerboseEnabled { get; }`  
  True when verbose logging is on (the "FtdModApi.VerboseLogging" setting). One switch for the API and every mod that logs through it.
- `bool IsVerbose { get; }`  
  Same as `ModLog.VerboseEnabled`; check it before building expensive messages.

**Methods**

- `void Verbose(string message)`  
  Extra detail for troubleshooting, written only when verbose logging is on. Lines are tagged "[verbose]".
- `void Verbose(Func<string> message)`  
  Verbose line whose text is only built when verbose logging is on (use on hot paths).
- `void VerboseOnce(string key, Func<string> message)`  
  Verbose line written only the first time `key` is seen.
- `void Info(string message)`
- `void Warning(string message)`
- `void Error(string message)`
- `void Error(string message, Exception e)`
- `void Hud(string message)`  
  Shows the message on the in-game HUD as well as writing it to the log.
- `void WarningOnce(string key, string message)`  
  Logs a warning only the first time `key` is seen. Use this on hot paths (damage, per-frame code) so a recurring problem does not flood the log.
- `void ErrorOnce(string key, string message, Exception e = null)`  
  Error variant of `ModLog.WarningOnce`.

## Registration

```csharp
public sealed class Registration : IDisposable
```

Returned when you register a modifier or event handler. Dispose it to unregister.

**Properties**

- `bool IsActive { get; }`

**Methods**

- `void Dispose()`
