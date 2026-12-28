# FtdModApi documentation

Describes FtdModApi 0.30.1.

| I want to... | Read |
|---|---|
| Install the API to play with a mod that needs it | [Getting started: install](getting-started.md#install-the-api) |
| Change game values without writing code | [Getting started: a mod with no code](getting-started.md#a-mod-with-no-code) |
| Write my first code mod | [Getting started: a code mod](getting-started.md#a-code-mod) |
| See everything the API can do, with examples | [The main README](../README.md#features-v030) |
| Look up a type, method or property | [API reference](api/README.md) |
| Find an event | [All events](api/events.md#all-events) |
| Avoid breaking players' blueprints and saves | [Blueprint safety](blueprint-safety.md) |
| Know which API and game versions work together | [Compatibility](compatibility.md) |
| Find out why something doesn't work | [Troubleshooting](troubleshooting.md) |
| Read working mods | [ExampleBalanceMod](../Examples/ExampleBalanceMod) (code) and [ExampleDataOnlyMod](../Examples/ExampleDataOnlyMod) (JSON only) |

Working on the API itself? [design.md](design.md) holds the early design notes (game 4.3.4) and
[catalog.md](catalog.md) is the running development log. You don't need either to write a mod.

The pages in `api/` are generated from the XML comments in the code by `RunApiDocs.ps1`. Edit the comments, not the pages.
