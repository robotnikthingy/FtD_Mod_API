# Missile parts

Reference: [APS, CRAM and missiles](../api/weapons.md). Jamming and decoys: [Game systems](game-systems.md).

The game builds its missile part list from every `MissileComponent` class it finds, including in plugin DLLs,
so missile parts are classes. The API adds stable numbers, data-only parts and the "behaves as" redirection.

Data part (a copy of a game part with new numbers):

```csharp
MissileParts.Register("MyMod", new MissilePartDefinition
{
    Id = "MyMod.HeavyHeWarhead",          // permanent: becomes the number saved in missile designs
    Name = "Heavy HE warhead",            // must be unique in its category
    BehavesAs = "ExplosiveWarhead",       // class name (with or without "Missile") or number; see FtdModApi_content.txt
    PayloadVolume = 1.25f,                // counts as 1.25 warheads of HE
    HealthModifier = 0.07f                // unset values come from the BehavesAs part
});
```

Code part (your own class, full control):

```csharp
public class MyLightBody : MissileBody
{
    public new const enumMissileComponentType ComponentType = enumMissileComponentType.None; // the game's scan skips it
    public MyLightBody(MissileSize size, UIParameterBag bag) : base(size, bag) { }
    public override string Name => "Light reinforced body";
    protected override float MassModifier => 0.6f;
}

MissileParts.Register<MyLightBody>("MyMod", "MyMod.LightBody");
```

A code part behaves as the closest game class it derives from. Parts are added when the main menu first opens.
