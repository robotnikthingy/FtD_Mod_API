# Settings menu

Reference: [Tunables and settings](../api/tunables.md).

Press **Ctrl+Shift+M** anywhere (or main menu > Settings > Mod settings). Every tunable (the game's, the unlocked
read-only ones, and every mod system's) is listed with its **Default**, **Current** value and a **Player Value**
box. A Player Value overrides every mod and the game; clearing it hands control back. Player values are saved to
`FtdModApi.player.json` in the game's player folder when the window closes, outside the Mods folder so Workshop
updates never touch them. The tooltip on each value starts with a plain-language description of what it does,
then lists which mods change it. The search box also matches descriptions.

The API's own settings are in **Mod values > FtdModApi**: `VerboseLogging` and `ApsMaxGaugeMm` (the APS gauge
cap; the highest mod request is applied there, and a Player Value overrides it).

## Value descriptions

FtdModApi ships a description for every game value (embedded in the DLL). Descriptions are optional: a value
nobody described just shows no description line. Where they come from, strongest first:

1. the owning mod's own `description:` argument (`dozers.Float("BaseDamage", 500f, description: "...")`);
2. `Tunables.Describe("MyMod", "AdvCannon.BaseReloadTime", "...")` or a `FtdModApi.descriptions.json` file in
   your mod folder (`{ "Group.Name": "text" }`); the first mod to describe a key keeps it;
3. the built-in descriptions.

Write them for players: what changes in game when the number goes up or down, and the unit. Technical notes
(such as "read-only in the game; N reads redirected") are shown on a separate line.
