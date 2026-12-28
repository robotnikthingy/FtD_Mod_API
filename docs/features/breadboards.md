# Breadboard components

Reference: [Breadboards, Lua and keybinds](../api/breadboards-lua-input.md).

Mods can add their own components to players' breadboards (vehicle, AI and missile). Derive from
`ModBreadboardComponent`, declare pins and settings in the constructor, compute in `Compute`, and register in `OnLoad`:

```csharp
public class Scale : ModBreadboardComponent
{
    private readonly NumberSetting _factor;

    public Scale()
    {
        AddInput("Value");
        AddOutput("Scaled");
        _factor = AddNumberSetting("factor", "Factor", 2, -10, 10, 0.1);
    }

    protected override string Label => $"x{_factor.Value:0.##}";   // text on the component

    protected override void Compute() => Out(0, InNumber(0) * _factor.Value);
}

BreadboardComponents.Register<Scale>("MyMod", "scale", "Scale", "Multiplies the input by a factor.",
    BreadboardKinds.All);   // default: VehicleAndAi
```

- **Inputs:** `InNumber`, `InBool` (above 0), `InVector`, `InRotation`, `InText`, `IsConnected`. **Outputs:** `Out(i, double/bool/Vector3/Quaternion/string)`, `OutInteger`.
- **Settings:** `AddNumberSetting` (slider), `AddToggleSetting`, `AddTextSetting`. They appear in the component's editor, are saved with the craft, copied in prefabs and synced in multiplayer. Keep every player choice in settings; don't add your own game `Var` properties.
- **Context:** `Construct` (the craft; for a missile breadboard, the launching craft), `BreadboardBlock`, `Missile` (missile breadboards), `Kind`, `Board`.
- **Memory:** `Remember(slot, value)` / `Recall(slot)` (slots 0-4). A missile breadboard runs one component once per missile, and this memory is kept per missile, so use it rather than fields for values that change while running.
- **Threads:** `Compute` runs on the game's worker threads like the game's own components. Reading the craft is fine; don't create or destroy objects or touch the UI. An exception is logged once and the component keeps running.
- **Ids:** saved crafts refer to the component by mod id + component id. Never change them; the name, description, settings and pins can change. A newer version can add pins at the end (older crafts get them), and setting keys must stay the same to keep players' values.
- **Missing mods:** if a craft is loaded without the mod, each of its components shows as "Missing: <name>" and outputs nothing, but keeps its position, settings and links, so saving the craft loses nothing and the component works again once the mod is back.
- Register in `OnLoad`: the AI breadboard copies the list of components when the block is placed.
