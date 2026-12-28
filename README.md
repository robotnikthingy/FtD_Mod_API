# FtdModApi

A shared modding API for From The Depths. FtdModApi owns the Harmony patches. Other mods register
**modifiers** and **event handlers** instead of patching the game themselves, so:

- Several mods can change the same value (for example kinetic damage) without overwriting each other.
- A game update breaks one patch in one place, and the API switches that feature off cleanly
  instead of every mod crashing or silently doing nothing.
- Mods don't copy whole game methods into prefixes or ship their own Harmony.

Version 0.30.1, built for FtD **4.4.4**. Also checked offline against 4.4.5 (every patch fits and the offline tests pass), but not yet
played on it.

**[Read the documentation in the wiki](https://github.com/robotnikthingy/FtD_Mod_API/wiki)**

## Install

Close the game first. You need the [.NET SDK](https://dotnet.microsoft.com/download) (6 or later).

```
git clone https://github.com/robotnikthingy/FtD_Mod_API.git
cd FtD_Mod_API
dotnet build FtdModApi/FtdModApi.csproj -c Release
```

The build copies the API into the game's `Mods` folder. If the game isn't in the default Steam folder, see
[Building the API](https://github.com/robotnikthingy/FtD_Mod_API/wiki/Building-the-API).

After launching the game, `Mods\FtdModApi\FtdModApi_status.txt` shows which features are working.

## A small example

Set `"depends": ["FtdModApi"]` in your `plugin.json`, then in your plugin's `OnLoad`:

```csharp
FtdApi.Require(new Version(0, 30, 0), "MyMod");

// APS shells launch with 20% more kinetic damage.
DamageApi.ProjectileLaunch.Add("MyMod", ctx =>
{
    if (ctx.Source == ProjectileSource.AdvancedCannon) ctx.KineticDamage *= 1.2f;
});

// Be told when a block is destroyed.
Events.Blocks.Destroyed.Subscribe("MyMod", e => FtdApi.GetLog("MyMod").Info($"{e.ItemName} was destroyed"));
```

A balance mod can also be a JSON file with no code.
[Getting started](https://github.com/robotnikthingy/FtD_Mod_API/wiki/Getting-Started) has both, step by step. The
[Examples](Examples) folder has two working mods.

## Documentation

| | |
|---|---|
| **Guides** | [Getting started](https://github.com/robotnikthingy/FtD_Mod_API/wiki/Getting-Started) · [Blueprint safety](https://github.com/robotnikthingy/FtD_Mod_API/wiki/Blueprint-Safety) · [Compatibility](https://github.com/robotnikthingy/FtD_Mod_API/wiki/Compatibility) · [Troubleshooting](https://github.com/robotnikthingy/FtD_Mod_API/wiki/Troubleshooting) |
| **Features** | [Modifiers](https://github.com/robotnikthingy/FtD_Mod_API/wiki/Modifiers) · [Events](https://github.com/robotnikthingy/FtD_Mod_API/wiki/Events) · [Tunables](https://github.com/robotnikthingy/FtD_Mod_API/wiki/Tunables) · [Content](https://github.com/robotnikthingy/FtD_Mod_API/wiki/Content) · [all features](https://github.com/robotnikthingy/FtD_Mod_API/wiki/Feature-List) |
| **Reference** | [Every type and member](https://github.com/robotnikthingy/FtD_Mod_API/wiki/API-Reference) · [every event](https://github.com/robotnikthingy/FtD_Mod_API/wiki/API-Events#all-events) |
| **Working on the API** | [Building](https://github.com/robotnikthingy/FtD_Mod_API/wiki/Building-the-API) · [Testing in game](https://github.com/robotnikthingy/FtD_Mod_API/wiki/Testing-in-Game) |

The wiki is written from the [docs](docs) folder by `RunWikiExport.ps1`. Change the files there, not the wiki pages.

## Licence

FtdModApi is under the [LGPL v3.0](COPYING.LESSER), which builds on the [GPL v3.0](COPYING). A mod that uses the API can have any licence.
The example mods and the bundled Harmony 2.2.2 are under the MIT licence. See
[Licence](https://github.com/robotnikthingy/FtD_Mod_API/wiki/Licence).
