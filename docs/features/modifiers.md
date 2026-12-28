# Modifiers and priorities

Reference: [Core](../api/core.md).

## Registering modifiers

1. Reference `FtdModApi.dll` (`Private=false`, so it is not copied), plus the game DLLs as usual.
2. In `plugin.json`, set `"depends": ["FtdModApi"]`. FtD then loads the API first.
3. Don't ship `0Harmony.dll`. If you need your own patches, reference the API's copy.
4. Register in `OnLoad`:

```csharp
FtdApi.Require(new Version(0, 30, 0), "MyMod");

DamageApi.ProjectileLaunch.Add("MyMod", ctx =>
{
    if (ctx.Source == ProjectileSource.AdvancedCannon) ctx.KineticDamage *= 1.2f;
});

DamageApi.Explosion.Add("MyMod", ctx => ctx.Radius *= 1.1f);

DamageApi.Block.Add("MyMod", ctx =>
{
    if (ctx.DamageType == ApiDamageType.Laser) ctx.Damage *= 0.8f;
});
```

See [Getting started](../getting-started.md) for the project file and a full first mod, and `Examples/ExampleBalanceMod` for a larger one.

## Priorities

Modifiers run in priority order. When two modifiers share a priority, they run in mod-id order, so
the load order of mods never changes the result.

| Priority | Use for |
|---|---|
| `Priority.Add` (100) | flat additions |
| `Priority.Multiply` (200) | percentage changes; these stack multiplicatively |
| `Priority.Override` (300) | replacing a value outright |
| `Priority.Clamp` (400) | limits applied after everything else |
| `Priority.Observe` (1000) | reading the final value without changing it |

A modifier that throws is logged. After 5 failures it is switched off for the session, and the
rest keep running.

## Threading and multiplayer

- `Block` modifiers and `BlockDamaged` handlers can run on the game's worker threads. Don't touch Unity
  objects there, and don't keep the context object (it is reused to avoid garbage).
- Since 4.4.4 shells in flight are spread over the processor cores, so the same modifier, handler or APS payload can run on several
  threads **at the same time**. Use `Interlocked` or a lock for anything shared.
- Block damage and explosions are decided by the server. Projectile launch modifiers run on every machine.
  In multiplayer, every player needs the same mods and settings.
