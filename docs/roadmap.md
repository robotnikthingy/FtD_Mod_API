# Roadmap

The API is shaped around three planned mods: content packs (new APS shell parts, missile parts and
CRAM shell types). The last step is a test mod that exercises the API and reports what works.

1. **Balance hooks**: armour class and tunables are done (v0.2). Still to do:
   - block health (v0.11: `BlockApi.MaxHealth`, plus per-block health and armour multipliers);
   - **mod-registered systems and tunables** (done, v0.9): a mod that adds its own weapon or mechanic (its own "system",
     the way APS, CRAM and lasers are separate systems in the game) registers it and its constants, e.g. a
     Bulldozers mod publishing `Bulldozers.BaseDamage` and `Bulldozers.DesignSpeedModifier`. Other mods,
     JSON files and players can then change them like the game's own tunables, and they show in the
     reports and the "Modded values" screen;
   - **read-only constants** (v0.10): Explosion, Detection, SharedWeapon and FuelRefinery (57 values, 69 since v0.29) are tunable;
     Game/Fuel (resource conversions, read in ~50 classes) can follow the same way if needed.
2. **Content registry core** (v0.3: stable ids, hide/replace blocks, prefabs and shell parts). Still to do:
   stopping hidden blocks being pasted in from prefabs (done, v0.27: `Content.PreventPaste`). Missile parts and CRAM
   pellets are ordinary blocks, so HideItem/ReplaceItem already cover disabling them.
3. **Content registries**: APS shell parts (v0.4: new parts that copy a game part's behaviour), CRAM pellets
   and the CRAM shell stats hook (v0.5), missile parts (v0.6: data copies and code parts).
4. **APS hooks** (v0.7): `ApsApi.ShellStats` (reload, cooldown, speed, kinetic, AP, payload, health per shell design) and `ApsApi.LoaderTiming` (per loader block).
5. **APS gauge cap** (v0.8, `ApsGauge.RequestMaxGauge`): one setting, applied
   everywhere the game hard-codes 500 mm (about 8 places, see the design notes), each place as its
   own verified patch. Blueprints that use more than 500 mm are clamped back to 500 mm when loaded
   without the mod.
6. **In-game settings menu** (v0.13): every game and mod value with Default / Current / Player Value columns. A Player Value
   overrides everything and is saved to `FtdModApi.player.json` in the game's player folder. v0.14: plain-language
   descriptions for all game values in the tooltips, and the APS gauge cap as a menu value.
6b. **Event system** (v0.15): framework (pre/post events, priorities, sides, lazy patching) plus craft, block, tick and
   build-mode events; v0.16-v0.19 add weapons, projectiles, session and player (with mod save data), resources and campaign; v0.20 AI and detection; v0.21 mod keybinds and Lua (events and mod functions); v0.22 UI windows; v0.23 mod breadboard components; v0.24 ModNet (mod multiplayer messages); v0.25 craft data and craft modules.
6c. **Before release (to do):**
   - **Offline patch checker** (v0.26, `RunPatchChecker.cmd`): see [Building the API](building-the-api.md).
   - **API test mod** (done, `TestMod/FtdModApiTest`): see [Testing the API in game](testing-in-game.md).
6d. **Game 4.4.4** (v0.29): ported, with hacking, stopping power, pierce shed, smoke, signatures, supply lines, player builds, victory rules,
   walker steps and the Problems tab; v0.30 walker feet, balance and leg power, hacking limits, missile jamming and decoys.
   Later candidates: ring shield strength, CRAM cluster splitting, smoke cloud events. Custom walker gaits stay out (saved as a number).
7. **Steam Workshop release**: publish only the API. Example mods stay out of the upload (and never
   deploy by default), so installing the API alone never changes gameplay.

## After the first release

- **Custom APS payloads**: done in v0.28 (`ShellPartDefinition.Payload`).
