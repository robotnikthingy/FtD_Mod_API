<!-- Written by RunApiDocs.ps1 from the XML comments in FtdModApi/. Edit the comments, not this file. -->

# Content

Hide or replace blocks, stable content ids, and new APS shell parts.

[All pages](README.md)

## Types on this page

- [`Content`](#content)
- [`ContentIds`](#contentids)
- [`ShellParts`](#shellparts)
- [`ItemInfo`](#iteminfo)
- [`ShellPartDefinition`](#shellpartdefinition)
- [`ShellPartInfo`](#shellpartinfo)

## Content

```csharp
public static class Content
```

Switch off or swap existing game content: blocks, prefabs and APS shell parts. This is what a total-conversion mod (for example a WWII mod without lasers or PACs) is built on.

Register rules in your plugin's OnLoad. FtD builds its content after plugins load, and the API applies the rules at that moment, so they cover every save, blueprint and campaign design.

- Hide: removes a block or prefab from the build menu and block search. Existing blueprints that contain it still load and work, and players can still paste it in from a prefab (add Prevent paste to stop that).
- Prevent paste: the block is left out when a player pastes a prefab with the build tool, including prefabs captured from other craft and blueprints. The player is told what was left out. Their prefab is not changed, and spawning blueprints, loading saves and retrofitting are not affected, so existing designs never lose blocks.
- Replace: every existing copy of a block, in every blueprint, save and campaign design, becomes another block (the game's own item-replacement system). Requires a restart to change.
- Hide shell part: removes an APS shell part from the ammo customiser. Existing shell designs that use it keep working.

Blocks and prefabs can be named by guid or by internal name (case-insensitive). After each launch, Mods/FtdModApi/FtdModApi_content.txt lists every block, prefab and shell part with its guid, and shows what each rule matched.

Data-only mods: put `FtdModApi.content.json` in your mod folder:

```csharp
{
  "hideItems":      ["Laser Combiner", "0a1b2c3d-...."],
  "hidePrefabs":    ["Some Laser Prefab"],
  "hideModFolders": ["Core_Laser", "Core_Plasma"],
  "preventPaste":   ["Laser Combiner"],
  "preventPasteModFolders": ["Core_Laser"],
  "replaceItems":   { "Old Block Name": "Replacement Block Name" },
  "hideShellParts": ["EmpWarhead", "GravitonRam"],
  "cramPellets":    [ { "id": "MyMod.DenseHe", "block": "guid or name", "payload": 1.3, "health": 0.8 } ],
  "missileParts":   [ { "id": "MyMod.HeavyHe", "name": "Heavy HE warhead", "behavesAs": "ExplosiveWarhead", "payloadVolume": 1.25 } ],
  "apsLoaders":     { "Autoloader (8m shells)": 0.9 },
  "apsMaxGaugeMm":  1000,
  "blockHealth":    { "Heavy Armour": 1.25 },
  "blockArmour":    { "Metal Block": 1.1 },
  "blockStoppingPower": { "Metal Duct (3x3)": 2000 }
}
```

**Fields**

- `const string JsonFileName = "FtdModApi.content.json"`  
  File name the API looks for in every enabled mod folder.

**Properties**

- `static IReadOnlyList<ItemInfo> Items { get; }`  
  All block definitions, once the game has built its content (empty before that, e.g. during OnLoad; use `Lifecycle.WhenMainMenuReady` if you need them).

**Methods**

- `static Registration HideItem(string modId, string guidOrName)`  
  Hide a block from the build menu and block search. Feature: `Features.ContentItems`.
- `static Registration HideModFolder(string modId, string folderName)`  
  Hide every block and prefab defined in one mod folder, e.g. "Core_Laser" or "Core_Plasma" (the folder names are listed in FtdModApi_content.txt). Feature: `Features.ContentItems`.
- `static Registration PreventPaste(string modId, string guidOrName)`  
  Leave a block out when a player pastes a prefab with the build tool (prefabs captured from other craft and blueprints included); its mirror variants are left out too. Usually combined with `Content.HideItem`. The player sees what was left out. Spawning blueprints, loading saves, retrofitting and undo are not affected, and the player's prefab itself is not changed. Feature: `Features.ContentPaste`.
- `static Registration PreventPasteFromModFolder(string modId, string folderName)`  
  `Content.PreventPaste` for every block defined in one mod folder, e.g. "Core_Laser". Feature: `Features.ContentPaste`.
- `static Registration HidePrefab(string modId, string guidOrName)`  
  Hide a prefab from the build menu. Feature: `Features.ContentItems`.
- `static Registration ReplaceItem(string modId, string itemGuidOrName, string replacementGuidOrName)`  
  Turn every copy of one block into another, everywhere (blueprints, saves, campaign designs). The replaced block's id is kept, so removing the rule later restores the original block. Feature: `Features.ContentItems`.
- `static Registration HideShellPart(string modId, string shellPartName)`  
  Hide an APS shell part from the ammo customiser, by its game name (e.g. "EmpWarhead", "GravitonRam"; see FtdModApi_content.txt for the list). Feature: `Features.ContentShellParts`.
- `static ItemInfo FindItem(string guidOrName)`  
  Finds a block by guid or internal name, or null (also null before the game has built its content).
- `static int LoadJson(string modId, string path)`  
  Applies a content JSON file (format in the class remarks). Returns how many rules were added.

## ContentIds

```csharp
public static class ContentIds
```

Turns a mod's string id ("MyWW2Mod.ShellPart.Cordite") into a numeric id that is the same on every machine, every launch and every install order. Use it wherever the game saves content as a number (APS shell parts are saved as ints, for example), so blueprints keep working across mod updates.

Numbers are derived from the string with a fixed hash (FNV-1a) into a reserved range far above anything the game uses, so nothing has to be stored. If two different strings land on the same number in the same category, the second registration fails with a clear error and the mod author renames one of them.

**Fields**

- `const int FirstModdedId = 1000000`  
  Smallest id handed out. Game enums use small values (APS shell parts are 0–35).

**Methods**

- `static int Register(string category, string id)`  
  The numeric id for `id` within `category` (e.g. "ApsShellPart"). Calling it again with the same strings returns the same number. Ids are case-sensitive.
- `static string Lookup(string category, int number)`  
  The string id registered for a number, or null.
- `static bool IsModded(int number)`  
  True for numbers in the modded range (i.e. not the game's own).
- `static int Compute(string category, string id)`  
  The number `ContentIds.Register` would return, without registering it.

## ShellParts

```csharp
public static class ShellParts
```

Add new APS shell parts. Feature ids: `Features.ShellPartRegistry` (the part exists and appears in the customiser) and `Features.ShellPartBehaviour` (it acts as its BehavesAs part in shell stats, fusing, projectile flight and the part settings UI).

Shells are saved with a number per part. Modded parts get a number derived from their `Id` (`ContentIds`), the same on every machine and every launch, so saved shells keep their modded parts. If the mod is removed, those parts are dropped from the shell when it loads (the game skips parts it does not know); the save itself is not damaged until it is re-saved.

Register parts in your plugin's OnLoad. In multiplayer every player needs the same parts.

**Properties**

- `static IReadOnlyList<ShellPartInfo> All { get; }`  
  All registered modded parts.

**Methods**

- `static ShellPartInfo Register(string modId, ShellPartDefinition definition)`  
  Registers a new shell part and returns it, or null if the definition is invalid (the reason is logged).
- `static ShellPartInfo Find(string id)`  
  The modded part with this id, or null.
- `static ShellPartInfo Find(ShellModuleType type)`  
  The modded part with this saved number, or null.
- `static ShellModuleType EffectiveType(ShellModuleType type)`  
  The game part a part behaves as: itself for game parts, its BehavesAs for modded ones. Useful when your own patches check part types.
- `static ShellModuleType EffectivePayloadModuleType(ShellModule module)`  
  As `ShellParts.EffectiveModuleType`, in the game's payload code.
- `static ShellModuleType EffectiveModuleTypeForAccuracy(ShellModule module)`  
  As `ShellParts.EffectiveModuleType`, in the game's accuracy code.
- `static ShellModuleType EffectivePayloadParamsType(ShellModuleParams parameters)`  
  As `ShellParts.EffectiveParamsType`, in the game's payload code.
- `static ShellModuleType EffectiveModuleType(ShellModule module)`  
  Called from patched game code in place of reading `ShellModule.Type`.
- `static ShellModuleType EffectiveParamsType(ShellModuleParams parameters)`  
  Called from patched game code in place of reading `ShellModuleParams.Type`.

## ItemInfo

```csharp
public sealed class ItemInfo
```

Read-only description of a block (item) definition.

**Properties**

- `Guid Guid { get; }`
- `string Name { get; }`  
  Internal name, e.g. "Metal Block". Used for lookups.
- `string DisplayName { get; }`  
  Name shown to players (English).
- `string ClassName { get; }`  
  The C# block class that implements it (e.g. "AdvCannonFiringPiece"), or empty for plain blocks.
- `string Tab { get; }`  
  The inventory tab or variant group the item sits under.
- `string ModFolder { get; }`  
  Folder of the mod that defines it (core game content lives in the game's core mod folders).
- `bool ShownInBuildMenu { get; }`  
  False when hidden from the build menu and block search.
- `ItemDefinition Definition { get; }`  
  Raw game definition. Unstable.

## ShellPartDefinition

```csharp
public sealed class ShellPartDefinition
```

A new APS shell part. Start from an existing game part (`ShellPartDefinition.BehavesAs`) and override the numbers you want to change.

**Properties**

- `string Id { get; set; }`  
  Permanent id, e.g. "MyMod.CorditeCasing". It is turned into the number saved in blueprints, so never change it after release. Renaming the part is fine; renaming the id breaks saved shells.
- `string Name { get; set; }`  
  Name shown in the ammo customiser.
- `string Description { get; set; }`  
  Description shown in the ammo customiser tooltip.
- `string BehavesAs { get; set; }`  
  The game part whose behaviour this part copies (its game name, e.g. "PropellantCasing", "HeWarhead", "CompositeHead", "TimedFuse"; see FtdModApi_content.txt). Wherever the game asks "is this an HE body?", "is this a casing?" and so on, this part answers as that part. Placement, category, mesh and any part settings are also copied from it unless you set them below.
- `string LooksLike { get; set; }`  
  Optional: use another game part's 3D model instead of `ShellPartDefinition.BehavesAs`'s.
- `float? KineticDamage { get; set; }`  
  Relative kinetic damage (game parts use roughly 0.1–1.6).
- `float? ArmourPiercing { get; set; }`  
  Relative armour piercing.
- `float? Speed { get; set; }`  
  Relative speed.
- `float? Health { get; set; }`  
  Relative shell health (resistance to lasers and anti-munition defences).
- `float? Inaccuracy { get; set; }`  
  Relative inaccuracy (lower is more accurate).
- `float? AmmoCost { get; set; }`  
  Relative ammo cost.
- `float? MaximumLength { get; set; }`  
  Maximum length in calibres (game parts are 1, or shorter for fuses).
- `float? Detectability { get; set; }`  
  How visible the shell is to enemy warning systems (1 = normal).
- `ShellPlacement? Placement { get; set; }`  
  Where the part may go. Raw game type: may change between game versions.
- `ShellCategory? Category { get; set; }`  
  Category it is listed under. Raw game type: may change between game versions.
- `int? SortingIndex { get; set; }`  
  Order within its category in the customiser list (-100 to 100).
- `ApsPayload Payload { get; set; }`  
  Optional: a payload of your own that goes off when the shell detonates (see `ApsPayload`). Feature: `Features.ApsPayloads`.
- `bool KeepGamePayload { get; set; }`  
  Only with `ShellPartDefinition.Payload`. False (default): the part carries none of its BehavesAs part's payload (no HE, frag, EMP, fire, smoke, flak, HEAT or HESH from it), so it only does what your payload does. True: it keeps that payload too and yours goes off as well.

## ShellPartInfo

```csharp
public sealed class ShellPartInfo
```

A registered modded shell part.

**Properties**

- `string ModId { get; }`
- `string Id { get; }`
- `int Number { get; }`  
  The number saved in blueprints for this part.
- `ShellModuleType Type { get; }`  
  Raw game enum value (outside the game's own range).
- `ShellModuleType BehavesAs { get; }`
- `ShellModuleType LooksLike { get; }`
- `ApsPayload Payload { get; }`  
  The part's own payload, or null (as registered; later changes to the definition are ignored).
- `bool KeepGamePayload { get; }`  
  Whether the part also keeps its BehavesAs part's game payload.
