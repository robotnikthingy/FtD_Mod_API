# Blueprint safety

Players keep designs for years. These rules keep them loading after your mod is updated or removed.

## Rules

1. **Never change an id once players have it.** What blueprints save is worked out from your ids, so a renamed id is a different
   part. This covers:
   - shell part and missile part ids (`"MyMod.HeavyHe"`);
   - block Guids, including the blocks of CRAM pellets;
   - breadboard component ids, and the keys of their settings;
   - craft data keys and craft module ids;
   - your mod id, which is part of several of these.

   Names and descriptions shown to the player can change freely.
2. **Never delete a part you have released.** Keep it registered and hide it (`Content.HideItem`, `Content.HideShellPart`), or turn
   every copy of a block into another with `Content.ReplaceItem`.
3. **Prefix every id with your mod id**, so two mods can't pick the same one.
4. **Give every new block its own Guid**, and never reuse one.
5. **Don't invent values for game enums that are saved in designs.** The game stores them as numbers and can't read them back without
   your mod. Use the API's registries.
6. **Keep reading your old data.** If you change what your craft data or module holds, still accept the old format.
7. **Try it on a copy.** Save a design that uses your part, restart, load it, then load it again with your mod removed.

`Content.ReplaceItem` changes the design itself: once the player saves it, removing your mod doesn't bring the old block back.

## What happens when a mod is missing

| What the design uses | Without your mod |
|---|---|
| APS shell part | The part is dropped from the shell. |
| Missile part | With FtdModApi installed it loads as a plain body, so the missile isn't broken. |
| Breadboard component | With FtdModApi installed it shows as "Missing", outputs nothing, and keeps its settings and links. It works again when the mod is back. |
| Craft data and modules | Kept as long as FtdModApi is installed. The plain game drops them when it saves the craft. |
| APS gauge above 500 mm | Goes back to 500 mm when no mod raises the cap. |
| Balance changes, modifiers, events | Nothing is saved in the design. The game's own values apply. |

So tell players to keep FtdModApi installed even if they remove your mod, and to keep a backup of designs they care about.

## More detail

[Content](../README.md#content), [Breadboard components](../README.md#breadboard-components) and
[Craft data and craft modules](../README.md#craft-data-and-craft-modules) in the README.
