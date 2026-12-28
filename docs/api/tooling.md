<!-- Written by RunApiDocs.ps1 from the XML comments in FtdModApi/. Edit the comments, not this file. -->

# Tooling

The patch checker. Most mods never need this page.

[All pages](README.md)

## Types on this page

- [`PatchChecker`](#patchchecker)
- [`PatchCheck`](#patchcheck)
- [`PatchCheckReport`](#patchcheckreport)
- [`PatchCheckStatus`](#patchcheckstatus)
- [`PatchResult`](#patchresult)

## PatchChecker

```csharp
public static class PatchChecker
```

Checks every patch the API can apply against the loaded game assemblies, without patching anything: that each target method still exists, that the parameter names and types the API's hooks rely on still match, and (outside the game) that each transpiler still finds the code it rewrites. Used by the offline PatchChecker tool after a game update; also usable in game.

**Properties**

- `static IReadOnlyList<string> OfflineLog { get; }`  
  What the API logged during an offline run (it can't reach the game's log there).
- `static bool SkipTranspilers { get; set; }`  
  Set by the tool's --no-transpilers option: skip running transpilers.

**Methods**

- `static PatchCheckReport Run(bool offline)`  
  Runs the check. offline: true when called from the PatchChecker tool, outside the game. Then the API also runs transpilers on the game methods' code (in game they have already run, and running them again would disturb their counters).
- `static PatchCheckReport Run(bool offline, bool verbose)`  
  As `PatchChecker.Run`; verbose also records the API's verbose lines in `PatchChecker.OfflineLog`.
- `static List<string> FindMissingMembers(Assembly assembly)`  
  Lists every type, method and field a compiled mod uses that the loaded game (or API) no longer has, with the mod's methods that use it. Patches can all attach while the mod's own calls into the game are broken: a game update that adds a parameter to a method removes the old one for every mod compiled before it.

  Returns: One line per missing member; empty when everything the mod uses exists.

## PatchCheck

```csharp
public sealed class PatchCheck
```

One patch in a `PatchCheckReport`.

**Properties**

- `string Source { get; }`  
  Where the patch comes from: "startup", "main menu", "event", "Lua", "breadboards".
- `string Id { get; }`
- `string FeatureId { get; }`
- `bool Required { get; }`
- `PatchCheckStatus Status { get; }`
- `List<string> Targets { get; }`  
  The game method(s) it patches, when found.
- `List<string> Problems { get; }`  
  What is wrong (or couldn't be checked).
- `List<string> Notes { get; }`  
  Notes that are not problems (e.g. a transpiler that can't be run outside the game).

## PatchCheckReport

```csharp
public sealed class PatchCheckReport
```

The result of `PatchChecker.Run`.

**Properties**

- `string GameVersion { get; }`
- `string ApiVersion { get; }`
- `bool Offline { get; }`  
  True when run outside the game (the patch checker tool).
- `List<PatchCheck> Checks { get; }`
- `List<string> GatherErrors { get; }`  
  Problems gathering the patches themselves (a whole group that couldn't be built).
- `List<string> MissingMembers { get; }`  
  Game members the API's own code uses that this game build doesn't have (see `PatchChecker.FindMissingMembers`). Code that uses one throws when it runs, even when every patch attaches.
- `List<string> CoverageGaps { get; }`  
  Game code a feature should cover but doesn't (new readers of a value the API redirects). The feature still works, but not everywhere. Not counted as broken.
- `bool AllRequiredOk { get; }`  
  True when no required patch is broken, every group could be gathered and no game member is missing.

**Methods**

- `int Count(PatchCheckStatus status)`
- `string ToText(bool includeOk = true)`  
  A readable report: a summary, then each feature with its patches.

## PatchCheckStatus

```csharp
public enum PatchCheckStatus
```

How one patch fared in `PatchChecker`.

| Value | Number | Meaning |
|---|---|---|
| `Ok` | 0 | Target found and everything the patch relies on matches. |
| `Warning` | 1 | An optional patch is broken: its feature still works, with less detail. |
| `Broken` | 2 | A required patch is broken: its feature (or event) won't work on this game build. |
| `Unknown` | 3 | Couldn't be checked here (for example a game assembly that only loads inside the game). |

## PatchResult

```csharp
public sealed class PatchResult
```

Namespace `FtdModApi.Patching`.

What happened to one `PatchSpec`.

**Properties**

- `string Id { get; }`
- `string FeatureId { get; }`
- `bool Required { get; }`
- `bool Success { get; }`
- `string Target { get; }`  
  The resolved game method, e.g. "Block.ApplyDamage(IDamageDescription, Single)".
- `string Error { get; }`
