# FtdModApi documentation

FtdModApi is a shared modding API for From The Depths. Mods register modifiers and event handlers instead of patching the game
themselves, so several mods can change the same thing, and a game update only has to be fixed in one place.

These pages describe FtdModApi 0.30.1, made for game 4.4.4. It was also checked offline against 4.4.5, but hasn't been played on it yet.

## Start here

| I want to... | Read |
|---|---|
| Install the API to play with a mod that needs it | [Getting started: install](getting-started.md#install-the-api) |
| Change game values without writing code | [Getting started: a mod with no code](getting-started.md#a-mod-with-no-code) |
| Write my first code mod | [Getting started: a code mod](getting-started.md#a-code-mod) |
| Avoid breaking players' blueprints and saves | [Blueprint safety](blueprint-safety.md) |
| Know which API and game versions work together | [Compatibility](compatibility.md) |
| Find out why something doesn't work | [Troubleshooting](troubleshooting.md) |
| Look up a type, method or property | [API reference](api/README.md) |
| Read working mods | [ExampleBalanceMod](../Examples/ExampleBalanceMod) (code) and [ExampleDataOnlyMod](../Examples/ExampleDataOnlyMod) (JSON only) |

## Features

| Page | What it covers |
|---|---|
| [Modifiers and priorities](features/modifiers.md) | Changing damage and other values, the order mods run in, threads and multiplayer |
| [Events](features/events.md) | Being told what happens in game, cancelling it, and keeping data in a save |
| [Tunables](features/tunables.md) | The game's balance values, and publishing your own |
| [Settings menu](features/settings-menu.md) | The in-game window where players change values |
| [Content](features/content.md) | Hiding and replacing blocks, prefabs and shell parts |
| [Block health, armour and stopping power](features/blocks.md) | Per-block strength |
| [APS](features/aps.md) | Shell parts, payloads, shell stats, loaders and the gauge cap |
| [CRAM pellets](features/cram.md) | New pellet blocks |
| [Missile parts](features/missiles.md) | New missile parts |
| [Game systems](features/game-systems.md) | Hacking, walkers, jamming, smoke, detection, campaign rules, Problems tab |
| [Breadboard components](features/breadboards.md) | New breadboard components |
| [Craft data and craft modules](features/craft-data.md) | Data saved with a craft |
| [ModNet](features/modnet.md) | Multiplayer messages |
| [Logging](features/logging.md) | Your mod's log lines and verbose mode |
| [Feature list](features/feature-list.md) | Every feature id and what it hooks |

## The project

[Building the API](building-the-api.md) · [Testing the API in game](testing-in-game.md) · [Licence](licence.md)
