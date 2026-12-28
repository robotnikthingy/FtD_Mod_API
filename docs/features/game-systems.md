# Game systems

Hacking, walkers, jamming and decoys, smoke, detection, supply lines, campaign rules and the Problems tab.

Reference: [Game systems](../api/systems.md).

```csharp
// Hacking cables: harder to hack, and the captor gets more.
HackingApi.Strength.Add("MyMod", ctx => { if (!ctx.IsAttack) ctx.Strength += 20f; });
Events.Hacking.Capturing.Subscribe("MyMod", e => e.MaterialKept = 0.9f);           // or e.Cancel()
HackingApi.Limits.Add("MyMod", ctx => { if (IsBoss(ctx.Target)) ctx.MaxHealth = 0.25f; }); // game: held above 80% health

// Walkers: footsteps, falls, and cheaper legs.
Events.Walkers.FootPlanted.Subscribe("MyMod", e => PlayThud(e.Position, e.Size));
Events.Walkers.LostBalance.Subscribe("MyMod", e => log.Hud($"{e.Name} is falling over!"));
WalkerApi.SupportPower.Add("MyMod", ctx => ctx.Power *= 0.5f);

// Missiles: stronger directional jammers, and missiles that decoys fool less.
MissileApi.Jamming.Add("MyMod", ctx => { if (ctx.IsDirectional) ctx.Strength *= 1.5f; });
MissileApi.DecoyPull.Add("MyMod", ctx => ctx.Pull *= 0.5f);

// Armour piercing: less damage spread around the hole for one kind of armour. (It can only be lowered.)
DamageApi.PierceShed.Add("MyMod", ctx => { if (ctx.BlockName == "Heavy Armour") ctx.Shed *= 0.5f; });

// Quieter ships; smoke that cameras see through better; smoke from code (a payload, a missile part, ...).
DetectionApi.SignatureRange.Add("MyMod", ctx => { if (ctx.Kind == SignatureKind.Acoustic) ctx.Range *= 0.8f; });
SmokeApi.Obscuration.Add("MyMod", ctx => { if (!ctx.IsLaser) ctx.Smoke *= 0.5f; });
SmokeApi.LayCloud(position, strength: 1000f, craft);

// Campaign: supply lines, a limit on what players build from the map, and a victory rule of your own.
CampaignApi.SupplyLine.Add("MyMod", ctx => ctx.Factor = Math.Max(ctx.Factor, 0.5f));
Events.Campaign.PlayerBuilding.Subscribe("MyMod", e =>
{
    if (e.Cost > 100000f) { e.Reason = "Too big for this campaign."; e.Cancel(); }
});
Events.Campaign.VictoryAssessing.Subscribe("MyMod", e =>
{
    if (convoyDelivered) e.EndGame(playerFaction, wins: true, "Convoy delivered", "The convoy made it. You win.");
});

// Your own lines in the game's Problems tab (vehicle info screen, V).
BuildProblems.AddCheck("MyMod", p =>
{
    foreach (var drive in MyDrivesOn(p.Craft))
        if (!drive.HasFuel) p.Warning(drive, "This drive has no fuel tank connected.");
});
```

- Smoke, signature, shed, stopping power, walker power and jamming modifiers run on worker threads, several at once: keep them fast
  and free of shared state. Walker power, jamming and decoy pull run on every machine: give the same answer everywhere.
- With `HackingApi.Limits` changed, the game's own texts (cable tooltip, launcher info) still say 80% and 50 m.
- `MissileApi.DecoyPull` is not asked for missiles with a Lua receiver: the game also scales their Lua aim error by it.
- `FootPlanted` and `FootLifted` always take turns for a foot; a foot that lets go and grabs again at once counts as staying down.
- A game ended by `EndGame` no longer counts for the leaderboard.
- Don't add values to the game's own lists of gaits, cluster shapes, smoke patterns or victory conditions. The game saves those as
  bare numbers, so a design or campaign using one would break without your mod.
