# Getting started

- [Install the API](#install-the-api)
- [A mod with no code](#a-mod-with-no-code)
- [A code mod](#a-code-mod)
- [Check that it works](#check-that-it-works)
- [Where to go next](#where-to-go-next)

## Install the API

There is no ready-made download yet, so for now you build the API yourself. You need the
[.NET SDK](https://dotnet.microsoft.com/download) (6 or later) and From The Depths. Close the game first.

```powershell
git clone https://github.com/robotnikthingy/FtD_Mod_API.git
cd FtD_Mod_API
dotnet build FtdModApi/FtdModApi.csproj -c Release
```

The build copies the API to `Mods\FtdModApi` in the game's player folder. If the game isn't in the default Steam folder,
add `-p:FtdManaged="<game>\From_The_Depths_Data\Managed"`.

**The player folder.** Since game 4.4.4 this is normally `%USERPROFILE%\AppData\LocalLow\Brilliant Skies\From_The_Depths`.
If you told the game to use another folder, `Player folder location.txt` in that place says which. Before 4.4.4 it was
`Documents\From The Depths`.

Start the game. The mod list should show FtdModApi with a one-line status, and
`Mods\FtdModApi\FtdModApi_status.txt` should appear.

## A mod with no code

A balance mod can be a folder with two text files. It needs no DLL and no `plugin.json`.

**1.** Make the folder `Mods\MyBalanceMod`.

**2.** Add `header.header`. The game needs it to recognise the mod. Make your own Guid (in PowerShell: `New-Guid`): two mods
must never share one.

```json
{
  "Authors": "Your name",
  "Version": "00000000-0000-0000-0000-000000000000",
  "ComponentId": {
    "Guid": "PUT-YOUR-OWN-GUID-HERE",
    "Name": "MyBalanceMod"
  },
  "Description": "What the mod does. Needs FtdModApi."
}
```

**3.** Add `FtdModApi.tunables.json`:

```json
{
  "AdvCannon.BaseReloadTime": 26.25,
  "AdvCannon.BaseAmmoCost": { "multiply": 1.2 },
  "Cram.MinGaugePackDelay": { "add": 1 }
}
```

A plain number replaces the value. `multiply` and `add` change it, and combine with what other mods do. Every key, with its
default, is in `Mods\FtdModApi\FtdModApi_tunables.txt` after a launch.

To hide or replace blocks, or add CRAM pellets and missile parts, add `FtdModApi.content.json`. See
[Content](features/content.md) and the [data-only example](../Examples/ExampleDataOnlyMod). Block names and
guids are listed in `FtdModApi_blocks.txt`; prefab and shell part names are in `FtdModApi_content.txt`. Read
[Blueprint safety](blueprint-safety.md) before you replace anything.

## A code mod

You need the .NET SDK and the API installed as above. Make a folder for your project with these four files.

**`MyMod.csproj`**

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>netstandard2.1</TargetFramework>
    <LangVersion>9.0</LangVersion>
    <Version>0.1.0</Version>
    <!-- Change these two if your folders are different. -->
    <FtdManaged>C:\Program Files (x86)\Steam\steamapps\common\From The Depths\From_The_Depths_Data\Managed</FtdManaged>
    <FtdMods>$(USERPROFILE)\AppData\LocalLow\Brilliant Skies\From_The_Depths\Mods</FtdMods>
  </PropertyGroup>

  <!-- Private=false: used to compile, never copied next to your DLL. -->
  <ItemGroup>
    <Reference Include="FtdModApi" HintPath="$(FtdMods)\FtdModApi\FtdModApi.dll" Private="false" />
    <Reference Include="Modding" HintPath="$(FtdManaged)\Modding.dll" Private="false" />
    <Reference Include="Core" HintPath="$(FtdManaged)\Core.dll" Private="false" />
    <Reference Include="Common" HintPath="$(FtdManaged)\Common.dll" Private="false" />
    <Reference Include="Ftd" HintPath="$(FtdManaged)\Ftd.dll" Private="false" />
    <Reference Include="UnityEngine.CoreModule" HintPath="$(FtdManaged)\UnityEngine.CoreModule.dll" Private="false" />
  </ItemGroup>
</Project>
```

If the compiler says a type "is defined in an assembly that is not referenced", add that DLL from `Managed` the same way.

**`MyPlugin.cs`**

```csharp
using System;
using BrilliantSkies.Modding;
using FtdModApi;

namespace MyMod
{
    public class MyPlugin : GamePlugin
    {
        // Use the same id everywhere, and never change it once people use the mod.
        private const string ModId = "MyMod";

        public string name => ModId;
        public Version version => new Version(0, 1, 0);

        public void OnLoad()
        {
            // Stops here with a clear message if the player's API is too old.
            FtdApi.Require(new Version(0, 30, 0), ModId);
            var log = FtdApi.GetLog(ModId);

            // A modifier: changes a number the game is about to use.
            DamageApi.ProjectileLaunch.Add(ModId, ctx =>
            {
                if (ctx.Source == ProjectileSource.AdvancedCannon) ctx.KineticDamage *= 1.2f;
            }, Priority.Multiply);

            // A tunable: changes one of the game's balance values.
            Tunables.Multiply(ModId, "AdvCannon.BaseAmmoCost", 1.2);

            // An event: tells you something happened.
            if (Features.IsAvailable(Features.EventBuildMode))
                Events.BuildMode.Entered.Subscribe(ModId, e => log.Info("Entered build mode."));

            log.Info("Loaded.");
        }

        // Part of the game's interface, but the game never calls it.
        public void OnSave() { }
    }
}
```

**`plugin.json`**

```json
{
  "name": "MyMod",
  "version": "0.1.0",
  "gameversion": "4.4.4",
  "depends": ["FtdModApi"],
  "conflicts": [],
  "filename": "MyMod.dll"
}
```

All six keys are needed. `depends` makes the game load the API first. `gameversion` is the oldest game version your mod
needs: the game refuses a mod that names a newer version than its own.

**`header.header`**: the same as in [a mod with no code](#a-mod-with-no-code), with its own Guid and name.

**Build and install.** Close the game, then:

```powershell
dotnet build -c Release
```

Copy `MyMod.dll` (from `bin\Release\netstandard2.1`), `plugin.json` and `header.header` to `Mods\MyMod`. Nothing else: don't
ship `FtdModApi.dll`, `0Harmony.dll` or any game DLL.

## Check that it works

1. Start the game and look for your mod in the mod list. Problems are shown there.
2. Open `Mods\FtdModApi\FtdModApi_status.txt`. Every feature you use should say `Available`.
3. Your log lines are in the game's log, in the `Logs` folder of the player folder, starting with your mod id.
4. Press **Ctrl+Shift+M** for the settings window. Its Changed tab shows which values mods have changed.

If something is wrong, see [Troubleshooting](troubleshooting.md).

## Where to go next

- **Threads.** Damage modifiers and some events can run on several threads at once. Don't touch Unity objects there, and don't
  keep the `ctx` or `e` object. The Thread column in [All events](api/events.md#all-events) says which events do this. See also
  [Threading and multiplayer](features/modifiers.md#threading-and-multiplayer).
- **Multiplayer.** Everyone needs the same mods and settings. The Side column says which machines raise an event.
- **Priorities.** `Add`, then `Multiply`, `Override`, `Clamp`, `Observe`. See [Priorities](features/modifiers.md#priorities).
- **Your own settings.** `Tunables.RegisterSystem` puts your numbers in the settings window. See
  [Your own systems and values](features/tunables.md#your-own-systems-and-values).
- **Licence.** Your mod can have any licence. The example mods are MIT, so you can copy from them. See
  [Licence](licence.md).
- **New parts, breadboard components or craft data.** Read [Blueprint safety](blueprint-safety.md) first.
