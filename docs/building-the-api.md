# Building the API

For people working on the API itself. To write a mod, start with [Getting started](getting-started.md).

## Building

Requires the .NET SDK (6 or later).

```
git clone https://github.com/robotnikthingy/FtD_Mod_API.git
cd FtD_Mod_API
dotnet build -c Release
```

The build copies the API into the `Mods` folder of the game's player folder. Since 4.4.4 the game moves that folder out
of Documents on its first start (to `AppData\LocalLow\Brilliant Skies\From_The_Depths`, or a folder the player picks); the
build finds it in either place. Pass `-p:FtdUserDir="<folder>"` to use another. The example mods are only
copied when you add `-p:DeployExamples=true`, and the test mod when you add `-p:DeployTestMod=true`. If the game is installed somewhere
else, pass `-p:FtdManaged="<game>\From_The_Depths_Data\Managed"`. Pass `-p:FtdDeploy=false` to build
without copying.

After launching the game, open `Mods\FtdModApi\FtdModApi_status.txt` to see which features are
working, every patch result, and any other mods patching the same game methods. The mod list also
shows a one-line status.

## Layout

```
FtD_Mod_API/
  Directory.Build.props      shared settings: game path, target framework, game references
  FtdModApi.sln
  FtdModApi/                 the API mod
    FtdApi.cs                entry point: version, logging, Require()
    Core/                    plugin entry, assembly resolver, features, lifecycle events
    Patching/                PatchSpec + PatchManager (self-checking Harmony patches)
    Pipelines/               ModifierPipeline / ApiEvent (priority-ordered, fault-isolated)
    Damage/                  DamageApi + the patches behind it
    Blocks/                  BlockApi (armour class)
    Tunables/                the game's *Constants balance values, from code or JSON
    Content/                 hide or replace blocks, prefabs and shell parts; stable numeric ids for modded content
    Cram/                    CRAM shell stats hook and modded CRAM pellets
    Missiles/                modded missile parts
    Aps/                     APS shell stats and loader timing hooks
    Systems/                 hacking, smoke, detection, supply lines, the Problems tab
    lib/0Harmony.dll         Harmony 2.2.2 (net45), MIT licence
    ModFiles/                plugin.json + header.header deployed with the DLL
  Examples/ExampleBalanceMod a mod that uses only the API (no Harmony)
  Examples/ExampleDataOnlyMod a balance mod with no code: one JSON file (copy the folder into Mods to try it)
  TestMod/FtdModApiTest      the API test mod: checks every feature and writes a pass/fail report
  Tools/PatchChecker         offline patch checker (RunPatchChecker.ps1 / .cmd)
  Tools/ApiTests             offline tests: the API's rules, without the game (RunTests.ps1 / .cmd)
  Tools/ApiDocs              writes docs/api from the XML comments (RunApiDocs.ps1), and the wiki from docs/ (RunWikiExport.ps1)
  docs/                      guides and the API reference
```

## How the patches protect themselves

Each patch is a `PatchSpec`: a target resolver, hook methods, an optional `Verify` check, and the
feature it belongs to. `PatchManager` applies them one at a time:

1. Target missing (type or method renamed): the patch fails, nothing is applied.
2. Harmony throws (for example, the signature changed): the patch is rolled back.
3. `Verify` fails (for example, the transpiler could not find the call it injects after): the patch is rolled back.

Failures mark only the owning feature `Unavailable` (required patch) or `Degraded` (optional patch).
Mods check `Features.IsAvailable(id)` and can tell the player.

## Checking a new game version (offline patch checker)

After a From The Depths update, run the patch checker before launching the game:

```
.\RunPatchChecker.ps1        (PowerShell, in the repository's main folder)
RunPatchChecker.cmd           (Command Prompt)
```

Add `--managed "<game>\From_The_Depths_Data\Managed"` for another install, `--all` to list OK patches too, `--verbose` to
see what the API logged while checking, `--no-transpilers` to skip running transpilers on the game's code.

It loads the game's DLLs without running the game and goes through every patch the API can apply: the startup ones,
the main-menu ones, every event hook (normally patched only when a mod first uses the event), and the Lua and breadboard
ones. For each it checks that:

- the game method still exists (same class, name and overload);
- every parameter our hook relies on still has the same name and type (`__instance`, `__result`, `__state`, `___field`
  and named parameters, by Harmony's rules);
- each transpiler still finds the code it rewrites, and the patch's own check passes.

It also looks for two things a working patch can hide:

- **Missing game members:** types, methods and fields the API's own code uses that the game no longer has.
- **Coverage gaps:** new game code that reads a value the API redirects everywhere else (read-only tunables, shell and missile part types).

For your own mod, `.\RunPatchChecker.ps1 --mod "<path>\MyMod.dll"` lists the game and API members it uses that no longer exist.

It prints a summary and the problems, writes the full report to `FtdModApi_patchcheck.txt`, and exits with 0 when every
required patch fits (1 when a feature is broken, 2 when it couldn't run). It builds with the .NET SDK you already use and
is not part of the normal build. It confirms the patches will attach; it can't tell whether the game still behaves
the way a patch expects, so test in game too. Patches it can't inspect outside the game are listed as UNKNOWN
(for example, the Lua ones may be: the game's Lua library has a version quirk that only the game's own runtime accepts).
It runs on .NET 8 or newer.

## Offline tests (no game needed)

The rules that don't need a running game are checked by a test program that loads the game's DLLs (like the patch
checker) and takes about 2 seconds:

```
.\RunTests.ps1        (PowerShell, in the repository's main folder)
RunTests.cmd           (Command Prompt)
```

Add `--filter <text>` to run only matching tests, `--verbose` to see what the API logged, `--managed <folder>` for
another install. It writes `FtdModApi_tests.txt` and exits with 0 when everything passed (1 when something failed, 2
when it couldn't run, 3 when it didn't build). It checks:

- **Blueprint safety:** the content ids, breadboard component ids, craft data keys, breadboard settings text and mod
  save data file are exactly what existing blueprints and saves hold (the numbers are the ones the game logged). Values
  of mods that aren't installed survive loading and saving again. A real content id collision is refused.
- **Pipelines and events:** priority and mod-id order, a failing modifier switched off, four threads running a
  pipeline while mods add and remove modifiers, cancelling and Monitor handlers, events from worker threads waiting
  for the main thread.
- **Tunables:** Add/Multiply/Set, limits, whole numbers and true/false values, changes made before a mod's system
  registers, `FtdModApi.tunables.json` (and its mistakes), the game's 456 values and their descriptions, renamed values.
- **ModNet and keybinds:** every value type, the exact bytes on the wire (so older and newer API versions understand
  each other), damaged messages, key combos.
- **Walker tracking:** when a foot counts as planted or lifted and when a walker counts as falling, including 20,000
  random steps checking that planted and lifted always take turns.
- **The repository:** the version is the same in all its places, the mods need this API or older, the plugin.json
  files agree, the [feature list](features/feature-list.md) has every feature id, the catalog has an entry for this version, every patch has a unique
  id and a known feature, and git tracks no game DLL or decompiled source.

Run it after every change, and the patch checker after every change to a patch. Neither replaces a run in game.

## Updating the API reference

`docs/api` is written from the XML comments in the code. After changing a public type, member or comment, run:

```
.\RunApiDocs.ps1        (PowerShell, in the repository's main folder)
```

Add `--check` to only test whether the pages are up to date (exit code 1 when they aren't).

## Updating the wiki

The GitHub wiki is written from `docs/`, so change the files there. To update it, clone the wiki next to the repository and export into it:

```
git clone https://github.com/robotnikthingy/FtD_Mod_API.wiki.git ../wiki
.\RunWikiExport.ps1 ..\wiki
```

The export checks every link first and writes nothing if one is broken. Then commit and push in the wiki folder. While the code is on
another branch, add its name (`.\RunWikiExport.ps1 ..\wiki ftd-4.4.4`), so that links to code and the clone command point there. A new page in `docs/` also
needs a line in `Tools/ApiDocs/WikiExport.cs`.
