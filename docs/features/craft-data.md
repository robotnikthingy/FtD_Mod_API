# Craft data and craft modules

Reference: [Craft data and modules](../api/craft-data.md).

Mods can keep their own data on each craft (any MainConstruct: ship, plane, fortress, structure). It is saved with the
craft, in its blueprint file, in campaign saves, and when a craft goes out of play and comes back.

```csharp
// Simple values:
CraftData.Set(craft, "MyMod", "kills", "3");
var kills = CraftData.Get(craft, "MyMod", "kills");          // null when not set
CraftData.SetJson(craft, "MyMod", "stats", new Stats { Kills = 3 });
var stats = CraftData.GetJson(craft, "MyMod", "stats", new Stats());

// Or an object attached to every craft:
public class Veterancy : CraftModule
{
    private int _kills;
    protected override void OnSpawned(string saved) => int.TryParse(saved, out _kills);
    protected override string OnSave() => _kills.ToString();
    protected override void OnUpdate() { /* every frame, main thread (only if overridden) */ }
    protected override void OnRemoved() { }
    public void AddKill() => _kills++;
}
CraftModules.Register<Veterancy>("MyMod", "veterancy", c => !(c is Fortress));   // the filter is optional
CraftModules.Get<Veterancy>(craft)?.AddKill();
```

- **Saved:** with the craft whenever the game saves it: blueprint files, campaign saves, craft pulled out of play. Prefabs (block selections) don't carry it.
- **Belongs to the saved design:** every craft spawned from a saved blueprint file starts with the values saved in it (copies, and other players who download it, too). Retrofitting to another design takes that design's values. Each craft then keeps its own values from there (campaign saves, out of play and back).
- **Timing:** `OnSpawned` runs once the spawn is complete (blocks, force, name, position). `OnRemoved` runs while the craft is still intact; it is not called when the game quits.
- **Moved designs:** when the player moves a vehicle's origin or rotates a design in the loader, every block gets new coordinates. If your data holds block positions, convert them in `OnSpawned` with the module's `FrameChange` (null when nothing moved).
- **Kept without the mod:** a craft saved while your mod is missing keeps your values (as long as FtdModApi itself is installed: the plain game drops them when it saves the craft), and your module's data comes back when the mod is installed again. Keep the mod id, keys and module ids the same between versions.
- **Multiplayer:** every machine loads the data the craft spawned with, and each machine has its own module. Later changes are not synced; send them with ModNet when clients need them.
- **Threads:** `CraftData` works from any thread. `OnSave` can run off the main thread, so only read your own fields there. `OnSpawned`, `OnUpdate` and `OnRemoved` run on the main thread.
- **Errors:** a module that throws is logged once. A failing `OnSave` keeps the previous save, and `OnUpdate` stops for that craft after 5 failures.
