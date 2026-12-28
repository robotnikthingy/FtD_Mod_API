# APS

Reference: [APS, CRAM and missiles](../api/weapons.md). Shell parts: [Content](../api/content.md).

## New shell parts

```csharp
ShellParts.Register("MyMod", new ShellPartDefinition
{
    Id = "MyMod.DenseSolidBody",      // permanent: becomes the number saved in blueprints
    Name = "Dense solid body",
    Description = "Heavier, slower, more kinetic damage.",
    BehavesAs = "SolidWarhead",       // any game part name from FtdModApi_content.txt
    KineticDamage = 1.3f,             // unset stats are copied from the BehavesAs part
    Speed = 0.9f,
    AmmoCost = 1.5f
});
```

A modded part copies its `BehavesAs` part: placement, category, model, settings, and every place the
game asks "is this a casing / an HE body / a timed fuse?". On top of that it has its own name and stats
(kinetic, AP, speed, health, inaccuracy, ammo cost, length, detectability). For a new kind of payload,
give the part a [`Payload`](#custom-payloads).

If a mod that added parts is removed, shells that used them load without those parts.

## Custom payloads

```csharp
public sealed class ClusterPayload : ApsPayload
{
    public override void Detonate(ApsPayloadHit hit)
    {
        float damage = ApsPayloads.HeDamage(hit.Strength / 4);       // game-equivalent HE damage
        float radius = ApsPayloads.ExplosionRadius(damage);
        for (int i = 0; i < 4; i++)
            hit.ExplosionAt(hit.Position + hit.Direction * (i * 1.5f), damage, radius);
    }

    public override IEnumerable<ApsPayloadStat> Describe(ApsPayloadShell shell)   // ammo customiser stats tab
    {
        yield return new ApsPayloadStat("Cluster blasts", $"4 x {ApsPayloads.HeDamage(shell.Strength / 4):0} damage");
    }
}

ShellParts.Register("MyMod", new ShellPartDefinition
{
    Id = "MyMod.ClusterCharge", Name = "Cluster charge",
    BehavesAs = "HeWarhead",              // placement, model and settings of an HE body
    Payload = new ClusterPayload()        // KeepGamePayload = false (default): no HE of its own
});
```

`Detonate` runs once per shell when the game would set off its own HE, frag or EMP (fuses, impact, ground hit,
shot down), on the host, on a game worker thread. A shell whose only payload is modded stops there, as an HE
shell does. `hit.Strength` uses the game's rules (gauge, number of these parts, sabot heads and `ApsApi.ShellStats`
payload multipliers), so `ApsPayloads.HeDamage/FlakDamage/EmpDamage/FragmentDamage(strength)` give what the
same number of game bodies would do. Helpers on the hit: `Explosion`, `ExplosionAt`, `HeExplosion`, `Emp`, `Fire`,
`Fragments` (all scaled by how intact the shell is, `DamageFactor`), plus `Craft`, `Block`, `Position`, `Direction`,
`Reason` and `OnMainThread` for anything else (visuals, spawning). Explosions go through the API's explosion
modifiers like any other. With `KeepGamePayload = true` the part also keeps its `BehavesAs` part's game payload.
In multiplayer only the host runs payloads; clients see what the game syncs (damage, explosions).

## Shell stats and loader timing

```csharp
// Every APS shell design: big shells reload more slowly, HE-heavy shells hit a bit harder.
ApsApi.ShellStats.Add("MyMod", ctx =>
{
    if (ctx.Diameter >= 0.3f) ctx.ReloadTime *= 1.15f;
    if (ctx.CountOf("HeWarhead") >= 3) ctx.PayloadMultiplier *= 1.1f;
});

// One loader block (guid or name, duplicated blocks included): 25% faster loading.
ApsApi.SetLoaderTimeFactor("MyMod", "Autoloader (8m shells)", 0.75f);
```

Data-only: `"apsLoaders": { "Autoloader (8m shells)": 0.75 }` in `FtdModApi.content.json`. Shell stats are worked
out when the game builds a shell design, so the ammo customiser shows the changed numbers.

## Gauge cap

```csharp
ApsGauge.RequestMaxGauge("MyMod", 1000f);   // or "apsMaxGaugeMm": 1000 in FtdModApi.content.json
```

Every gauge limit follows the cap: the firing piece's gauge slider, saved designs, gauge increaser counting,
the "can't fire" check and tooltip, and the ammo customiser's stats slider. Designs above 500 mm load clamped
to 500 mm where no mod raises the cap. Players can set the cap directly in the settings menu
(`FtdModApi.ApsMaxGaugeMm`), which overrides every mod request.
