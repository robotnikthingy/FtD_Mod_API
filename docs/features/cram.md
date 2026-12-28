# CRAM pellets

Reference: [APS, CRAM and missiles](../api/weapons.md).

A CRAM pellet is an ordinary block, so the block itself is made with the game's own content files: an
`.itemduplicateandmodify` file in your mod's `ItemDup` folder that copies a game pellet (for example
"High Explosive Pellets") under a new guid, name and look. It keeps the game's pellet class, so it
connects, packs and shows in tooltips like the pellet it copies. Then tell the API how it differs:

```csharp
CramPellets.Register("MyMod", new CramPelletDefinition
{
    Id = "MyMod.DenseHePellets",
    Block = "07e074c0-24cb-4e2e-b65b-8e3c2cc8c60c",   // the duplicated block's guid (or name)
    Payload = 1.3f,                                   // +30% HE power per pellet
    Health = 0.8f                                     // -20% of its share of shell health
});
```

Multipliers: `Payload` (HE / frag / EMP / fire strength), `KineticDamage`, `ArmourPiercing` (hardener-based
pellets) and `Health`. Each is per pellet, relative to the pellet it copies. Data-only mods can do the
same with `"cramPellets": [{ "id": ..., "block": ..., "payload": 1.3, "health": 0.8 }]` in
`FtdModApi.content.json`. Blueprints save the block guid, so pellets survive saving like any block.

For changes to every CRAM shell (or effects that depend on which modded pellets are connected), use
`CramApi.ShellStats`; `ctx.ModdedPelletCount("MyMod.DenseHePellets")` tells you how many are on the gun.
