# Content

Reference: [Content](../api/content.md).

```csharp
Content.HideShellPart("MyMod", "GravitonRam");
Content.HideItem("MyMod", "Laser Combiner");            // name or guid
Content.ReplaceItem("MyMod", "Old Block", "New Block");  // every existing copy, everywhere
Content.HideModFolder("MyMod", "Core_Laser");            // every block and prefab from one folder
Content.PreventPaste("MyMod", "Laser Combiner");        // left out of prefab pastes (v0.27)
Content.PreventPasteFromModFolder("MyMod", "Core_Laser");
```

Hiding a block only takes it out of the build menu: a player can still capture a prefab from a craft that has
it and paste it. `PreventPaste` closes that gap. When a prefab is pasted with the build tool, the blocks it
names (and their mirror variants) are left out and the player is told which were left out. The rest of the
prefab is placed as normal, with its settings. The player's prefab is not changed, and spawning blueprints,
loading saves, retrofitting and undoing an erase are not affected, so existing designs never lose blocks.
In multiplayer the filtered prefab is what gets sent, so host and clients place the same blocks. Placing a
blueprint as a subobject and spawning a whole blueprint still include the block.

`Mods/FtdModApi/FtdModApi_content.txt` lists the rules and what they matched, every shell part and prefab,
and block counts per mod folder (`Core_APS`, `Core_Laser`, ...). `FtdModApi_blocks.txt` lists every
block (guid, name, class, tab) grouped by folder. The same rules work from a
`FtdModApi.content.json` in any mod folder (see `Examples/ExampleDataOnlyMod`).

`ContentIds.Register("ApsShellPart", "MyMod.Cordite")` gives a numeric id that is identical on every
machine and launch, for content the game saves as numbers. The shell-part registry will use it.

Hiding a block also hides its mirrored version when that sits in the block's own sub menu. Armour refit can still turn existing
blocks into a hidden one; cancel `Events.Blocks.Placing` (Kind `Replace`) to stop that.
