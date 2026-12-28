# Block health, armour and stopping power

Reference: [Blocks](../api/blocks.md).

```csharp
BlockApi.SetHealthMultiplier("MyMod", "Metal Block", 1.25f);
BlockApi.SetArmourMultiplier("MyMod", "Metal Block", 1.1f);
BlockApi.SetStoppingPower("MyMod", "Metal Duct (3x3)", 2000f);   // -1: no limit, stops a hit up to its full health
BlockApi.StoppingPower.Add("MyMod", ctx => { if (ctx.StoppingPower > 0) ctx.StoppingPower *= 1.5f; });
```

Stopping power (game 4.4.4) is the most one piercing hit can take from a large block before it carries on through. The same as
JSON: `"blockHealth"`, `"blockArmour"` and `"blockStoppingPower"` in `FtdModApi.content.json`.
