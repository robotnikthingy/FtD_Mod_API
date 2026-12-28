# Testing the API in game

The test mod checks every feature it can by itself and watches the rest while you play. It changes no gameplay:
its hooks only watch, its test values are its own and put back, and its test parts behave exactly like the game
parts they copy. Build it into the game with:

```
dotnet build -c Release -p:DeployTestMod=true
```

It writes `Mods\FtdModApiTest\FtdModApiTest_report.txt` at the main menu, every 30 s while something changes, when the
game quits, and when you press **Ctrl+Shift+T** (which also shows the summary on screen). Each line is

- `PASS`: worked (with a count of how often, for things that happen in game);
- `FAIL`: didn't work: please report it with the report file and the game log;
- `....`: not seen yet, with what to do in game to see it.

What it covers:

- **API features**: every feature is Available (Pending ones start when a game is loaded).
- **Self-tests** (at the main menu): modifier priority order and removal, a failing modifier being switched off
  while the others keep running (the two errors about "expected-failure test" in the log are this test), API events,
  tunables combining Add/Multiply/Set and limits, game values, content ids, every ModNet value type and damaged
  messages, key combos, block lookups, the APS payload formulas.
- **Every API event**: found automatically and watched at Monitor priority, so each event's game patch is applied
  and checked; each passes the first time it happens.
- **Every modifier hook** (damage, explosions, launches, APS and CRAM stats, loaders, armour, block health), with
  sanity checks on the values.
- **Craft modules and CraftData** (a probe value is set and removed at once, so player designs only gain the test
  module's few bytes), **per-save data**, **ModNet** (a message to the host; in multiplayer the host answers),
  a **Lua function** (`Mods.FtdModApiTest.Ping("hi")`), a **breadboard component** ("[API test] Echo") and an
  **APS shell part with a payload** ("[API test] HE body", identical to the HE body).

**Scenarios (test mod 1.3, Ctrl+Shift+R in the single-player designer).** Save your design first, then press the key.
The test mod runs three scenarios on craft it spawns itself, checks that the API saw what happened, and removes the craft
again (about 6 minutes; press the key again to stop):

1. **Build tools with undo:** it spawns the game's one-block example design and places 40 metal blocks next to it. Then it
   removes a block, erases two rows, replaces a block, refits the armour from metal to wood and pastes the game's
   "IR missiles" prefab, undoing each one and counting the blocks after every step. It also checks that undoing an erase
   doesn't count as a prefab paste. Then it runs a Lua box that calls `Mods.FtdModApiTest.Ping` followed by a script with
   an error, adds the test breadboard component, and changes the craft's team.
2. **A walker:** the game's "Nosey" walker is spawned on the most level land nearby and driven forward and round (the way
   the game's own walker trial does it): feet planted and lifted, the leg power hook. Then the feet on one side are taken
   away, so it falls over.
3. **Missiles against a jammer:** "Zircon" (enemy, with a Directional ECM Jammer) and "Shuriken" (missiles) fight on open
   sea at least 5 km from every craft already there: missile launches and `MissileApi.Jamming`.

Each part gets its own line in the report. A part that depends on how the AI plays (the fight, the fall) shows as not
seen rather than failed when it doesn't happen. Your craft are left alone: while a scenario runs, the AI on test craft and
on every other craft ignore each other, and only the test craft, their drones and pieces that split off them are removed
(with any missiles they fired). Nothing is saved: the test craft opt out of autosave, and a Lua box on a test craft
doesn't save its script to the Lua folder. If the game leaves the designer, the run stops.
Hacking, a fired test shell, campaign saves and multiplayer still need doing by hand.

Remove the test mod for normal play: watching every event costs a little performance. Shells or breadboards that
used its test parts keep working without it (the parts are dropped).
