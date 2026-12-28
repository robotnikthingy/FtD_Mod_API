<!-- Written by RunApiDocs.ps1 from the XML comments in FtdModApi/. Edit the comments, not this file. -->

# Game systems

Hacking, walkers, smoke, detection, supply lines and the Problems tab.

[All pages](README.md)

## Types on this page

- [`BuildProblems`](#buildproblems)
- [`CampaignApi`](#campaignapi)
- [`DetectionApi`](#detectionapi)
- [`HackingApi`](#hackingapi)
- [`SmokeApi`](#smokeapi)
- [`WalkerApi`](#walkerapi)
- [`BuildProblemReport`](#buildproblemreport)
- [`HackLimitsContext`](#hacklimitscontext)
- [`HackStrengthContext`](#hackstrengthcontext)
- [`HackTimeContext`](#hacktimecontext)
- [`SignatureContext`](#signaturecontext)
- [`SignatureKind`](#signaturekind)
- [`SmokeContext`](#smokecontext)
- [`SupplyLineContext`](#supplylinecontext)
- [`WalkerPowerContext`](#walkerpowercontext)

## BuildProblems

```csharp
public static class BuildProblems
```

Adds a mod's own warnings and errors to the game's Problems tab (vehicle info screen, V). Picking one takes the player to the block, like the game's own. Nothing is saved with the craft. Feature id: `Features.BuildProblems`.

```csharp
BuildProblems.AddCheck("MyMod", p =>
{
    foreach (var drive in MyDrivesOn(p.Craft))
        if (!drive.HasFuel) p.Warning(drive, "This drive has no fuel tank connected.");
});
```

**Methods**

- `static Registration AddCheck(string modId, Action<BuildProblemReport> check, string name = null)`  
  Adds a check. It runs about once a second for a craft a player is building on (or whose Problems tab is open), on a worker thread: read the craft, don't change it, and don't touch Unity objects. A check that throws 5 times is switched off.

## CampaignApi

```csharp
public static class CampaignApi
```

Campaign rules mods can change. For what happens in a campaign, see `Campaign`.

**Properties**

- `static ModifierPipeline<SupplyLineContext> SupplyLine { get; }`  
  How much each resource zone delivers (the game's "Supply lines" option: far from home delivers less). Change `SupplyLineContext.Factor`, 0 to 1. Asked once a second per zone, also when the option is off (the factor is then 1). Runs on a worker thread and on every machine, so a modifier must be thread-safe and give the same answer everywhere. Nothing is saved. Feature id: `Features.SupplyLines`.

## DetectionApi

```csharp
public static class DetectionApi
```

How far away craft can be noticed. Feature id: `Features.DetectionSignatures`.

**Properties**

- `static ModifierPipeline<SignatureContext> SignatureRange { get; }`  
  The range at which one craft can be noticed by one kind of sensor. Change `SignatureContext.Range`. Runs on the detection thread (and for the detection view in build mode), a few times a second per sensor and target: keep modifiers fast and thread-safe, and don't touch Unity objects.

  ```csharp
  DetectionApi.SignatureRange.Add("MyMod", ctx => { if (ctx.Kind == SignatureKind.Acoustic) ctx.Range *= 0.8f; });
  ```

## HackingApi

```csharp
public static class HackingApi
```

The rules of hacking cables. The game's own numbers are fixed in its code, so tunables can't reach them. For what happens during a hack, see `Hacking`. Feature id: `Features.HackingRules`.

**Properties**

- `static ModifierPipeline<HackStrengthContext> Strength { get; }`  
  How strong a craft is at hacking, or at defending against it: the processing power its AI mainframes commit to it. Asked once a second for both craft of every hack. Main thread. Host.

  ```csharp
  HackingApi.Strength.Add("MyMod", ctx => { if (!ctx.IsAttack) ctx.Strength += 20f; }); // everyone is harder to hack
  ```
- `static ModifierPipeline<HackTimeContext> CaptureTime { get; }`  
  How long a whole capture takes, in seconds. The game also asks this for tooltips, on every machine, so a modifier must give the same answer for the same input: change the number, keep no state. Use `HackingApi.Strength` for rules about one craft.
- `static ModifierPipeline<HackLimitsContext> Limits { get; }`  
  When a hack is held up and makes no progress. The game holds it while the target is above 80% health (`HackLimitsContext.MaxHealth` 0.8) or the two craft are closer than 50 m (`HackLimitsContext.MinRange`). Asked twice a second for each hack. Main thread. Host. The game's texts (cable tooltip, launcher info) still say 80% and 50 m; `Hacking.Progressed` reports what was decided.

  ```csharp
  HackingApi.Limits.Add("MyMod", ctx => { if (IsBoss(ctx.Target)) ctx.MaxHealth = 0.25f; }); // a boss must be beaten down first
  ```

**Methods**

- `static bool IsBeingHacked(MainConstruct craft)`  
  True while the craft is being hacked. Works on every machine.
- `static float ProgressOf(MainConstruct craft)`  
  How far the hack on a craft is, 0 to 1 (0 when it isn't being hacked). Works on every machine.

## SmokeApi

```csharp
public static class SmokeApi
```

Smoke clouds: what they hide, and laying them from code. Feature id: `Features.SmokeObscuration`.

**Properties**

- `static ModifierPipeline<SmokeContext> Obscuration { get; }`  
  How much smoke lies between two points, for lasers, LAMS, cameras and laser trackers alike. Change `SmokeContext.Smoke`: 0 is clear. Called very often and on several worker threads at once, so modifiers must be fast, thread-safe and keep no state.

**Methods**

- `static bool LayCloud(Vector3 position, float strength, MainConstruct craft, float radius = 50f)`  
  Lays a smoke cloud, as a smoke shell does: it thins over time, counts towards the 12 clouds a craft can have, and shows for every player. Any thread. Host only (does nothing on a client).

  - `position`: World position. Nothing is laid below the water.
  - `strength`: Smoke strength; 2500 is as thick as smoke gets.
  - `craft`: The craft that lays it. Required: the game ties every cloud to one.
  - `radius`: Metres, 50 to 75.

  Returns: False when nothing can be laid here.

## WalkerApi

```csharp
public static class WalkerApi
```

Walker rules mods can change. For feet and balance, see `Walkers`. Feature id: `Features.WalkerPower`.

**Properties**

- `static ModifierPipeline<WalkerPowerContext> SupportPower { get; }`  
  The power a walker's legs draw to hold the craft up while it walks, for the whole craft. The game shares it out between the legs with a foot down, and slows the walk when the craft can't supply it. The game's figure is half the craft's mass. Asked for each leg in every power step, on a worker thread and on every machine: keep a modifier fast and thread-safe, give the same answer for every leg of one craft, and the same answer on every machine. The gait driver's window still shows the game's figure. Nothing is saved.

  ```csharp
  WalkerApi.SupportPower.Add("MyMod", ctx => ctx.Power *= 0.5f); // walkers cost half as much to keep upright
  ```

## BuildProblemReport

```csharp
public sealed class BuildProblemReport
```

One run of the problem checks on a craft. Valid only while the check runs.

**Properties**

- `MainConstruct Craft { get; }`  
  The craft being checked, with everything on it. Game object: read only.

**Methods**

- `void Warning(Block block, string text)`  
  Lists a warning for a block ("works, but ...").
- `void Error(Block block, string text)`  
  Lists an error for a block ("doesn't work because ...").

## HackLimitsContext

```csharp
public sealed class HackLimitsContext
```

When a hack is held up. Change `HackLimitsContext.MaxHealth` and `HackLimitsContext.MinRange`.

**Properties**

- `MainConstruct Attacker { get; }`  
  The craft doing the hacking. Game object. Null if the game asks outside a hack's update (it doesn't in 4.4.4).
- `MainConstruct Target { get; }`  
  The craft being hacked. Game object. Null if the game asks outside a hack's update (it doesn't in 4.4.4).
- `float TargetHealth { get; }`  
  Fraction of the target's blocks alive (0 to 1).
- `float Range { get; }`  
  How long the cable is now, in metres.
- `float MaxHealth { get; set; }`  
  The hack is held while the target's health is above this (game: 0.8). 1 or more never holds it for health.
- `float MinRange { get; set; }`  
  The hack is held while the cable is shorter than this, in metres (game: 50). 0 never holds it for range.

## HackStrengthContext

```csharp
public sealed class HackStrengthContext
```

One craft's hacking strength. Change `HackStrengthContext.Strength`.

**Properties**

- `MainConstruct Craft { get; }`  
  The craft. Game object.
- `bool IsAttack { get; }`  
  True for the craft doing the hacking, false for the one defending.
- `float Strength { get; set; }`  
  Processing power. In the game's formula each point takes 10 s off (attack) or adds 20 s (defence).
- `float OriginalStrength { get; }`

## HackTimeContext

```csharp
public sealed class HackTimeContext
```

The length of a capture. Change `HackTimeContext.Seconds`.

**Properties**

- `float AttackStrength { get; }`
- `float DefenceStrength { get; }`
- `float TargetHealth { get; }`  
  Fraction of the target's blocks alive (0 to 1).
- `float Seconds { get; set; }`  
  Seconds from 0% to 100%.
- `float OriginalSeconds { get; }`

## SignatureContext

```csharp
public sealed class SignatureContext
```

One craft's signature. Reused: don't keep it.

**Properties**

- `MainConstruct Craft { get; }`  
  The craft that may be noticed. Game object.
- `SignatureKind Kind { get; }`
- `Vector3 Direction { get; }`  
  The direction the sensor points (world). Zero for `SignatureKind.Acoustic`, which hears all round.
- `float Range { get; set; }`  
  The range in metres the game uses for its detection chance: more is easier to notice.
- `float OriginalRange { get; }`

## SignatureKind

```csharp
public enum SignatureKind
```

The ways a craft can be noticed.

| Value | Number | Meaning |
|---|---|---|
| `Acoustic` | 0 | Noise, as an Acoustic Sensor hears it (from any side, above and below water). |
| `PassiveSonar` | 1 | Noise and pings, as passive sonar hears them. |
| `ActiveSonar` | 2 |  |
| `Radar` | 3 | Radar cross-section, with decoys and chaff. |
| `PassiveRadar` | 4 | Radar emissions, as passive radar picks them up. |
| `Infrared` | 5 | Heat. |
| `Visual` | 6 |  |
| `WirelessSnooping` | 7 | Wireless traffic, as a wireless snooper picks it up. |

## SmokeContext

```csharp
public sealed class SmokeContext
```

The smoke on one line of sight. Reused: don't keep it.

**Properties**

- `Vector3 From { get; }`  
  Where the laser or sensor is.
- `Vector3 To { get; }`
- `ObjectId Team { get; }`  
  The team looking (or firing) through the smoke. May be null.
- `bool IsLaser { get; }`  
  True for lasers and laser sensors, false for cameras.
- `float Smoke { get; set; }`  
  Smoke strength in the way, 0 (clear) to 2500.
- `float OriginalSmoke { get; }`

## SupplyLineContext

```csharp
public sealed class SupplyLineContext
```

One resource zone's supply line. Change `SupplyLineContext.Factor`.

**Properties**

- `MapResourceZone Zone { get; }`  
  The resource zone. Game object.
- `ObjectId Owner { get; }`  
  The faction that owns the zone's map square, or null.
- `int DistanceFromHome { get; }`  
  Map squares from the owner's home territory, or -1 when supply lines don't apply to the zone (option off, or an AI faction's).
- `float Factor { get; set; }`  
  The share of its resources the zone delivers, 0 to 1.
- `float OriginalFactor { get; }`

## WalkerPowerContext

```csharp
public sealed class WalkerPowerContext
```

The power a walker needs to hold itself up. Change `WalkerPowerContext.Power`.

**Properties**

- `Spinners Joint { get; }`  
  The joint at the top of the leg that asks (a spin block or ball joint). Game object: read only.
- `MainConstruct Craft { get; }`  
  The walking craft. Game object: read only.
- `float Power { get; set; }`  
  Power for the whole craft, before it is shared between the legs (0 or more).
- `float OriginalPower { get; }`
