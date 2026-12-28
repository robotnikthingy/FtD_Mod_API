# Compatibility

## Game versions

| FtdModApi | Made for | Notes |
|---|---|---|
| 0.30.1 | 4.4.4 | Also checked offline against 4.4.5: it compiles, every patch still fits, and the offline tests pass. Not yet played on 4.4.5. |

A game update can move the code a feature hooks into. The API checks each patch when the game starts. If one no longer fits, only
the feature it belongs to is switched off, and the rest keep working.

## API versions

Version numbers are `major.minor.patch`.

- **Patch and minor** (0.30 to 0.31) add features and fix things. Mods built for an older minor version should keep working.
- **Major** (0.x to 1.0) means something was removed or changed. Mods need checking.

Say which version you need at the start of `OnLoad`:

```csharp
FtdApi.Require(new Version(0, 30, 0), "MyMod");
```

It throws if the player's API is older, or has another major version. The game then lists your mod as failed, with the reason. Ask
for the oldest version that has what you use. The [feature list](features/feature-list.md) and its pages note when some parts were added.

## Feature checks

Check a feature before you depend on it, so a game update turns part of your mod off instead of breaking it:

```csharp
if (Features.IsAvailable(Features.ApsPayloads))
    RegisterMyWarhead();
else
    FtdApi.GetLog("MyMod").Warning("Custom warheads are off: " + Features.Get(Features.ApsPayloads)?.Detail);
```

| State | Meaning |
|---|---|
| `Available` | Works. |
| `Degraded` | Works, but an optional part of it doesn't. `IsAvailable` is true. |
| `Pending` | Not started yet. Some features start at the main menu or when a mod first uses them. |
| `Unavailable` | Off in this game version. Using it does nothing. |

## Game objects

Many contexts and events hand you the game's own objects (`Block`, `AllConstruct` and so on). The API can't protect you from changes
to those. After a game update, list the game and API members your DLL uses that no longer exist, without starting the game:

```powershell
.\RunPatchChecker.ps1 --mod "<path>\MyMod.dll"
```

## Licence

FtdModApi is under the LGPL v3.0, so a mod that uses it can have any licence. The example mods are under the MIT licence, so you can
copy them. See [Licence](licence.md).

## Other mods

- Mods that use the API can change the same value. Their changes are applied in priority order, whatever order the mods load in.
- A mod with its own Harmony patches on the same game method may still conflict. `FtdModApi_status.txt` lists those under
  "OTHER MODS PATCHING THE SAME GAME METHODS".
- In multiplayer, everyone needs the same mods and settings.
