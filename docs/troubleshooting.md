# Troubleshooting

## Look here first

**The mod list** in the game shows a problem next to each mod that failed.

**The reports** are written to `Mods\FtdModApi` in the [player folder](getting-started.md#install-the-api) on every launch:

| File | What it tells you |
|---|---|
| `FtdModApi_status.txt` | API and game version, every feature and its state, every patch, and other mods patching the same code |
| `FtdModApi_tunables.txt` | Every value, its default, its current value and which mod changed it |
| `FtdModApi_content.txt` | Content rules and what each one matched, shell part and prefab names |
| `FtdModApi_blocks.txt` | Every block: guid, name, class and tab |

**The game's log** is in the `Logs` folder of the player folder.

## Common problems

| What you see | Likely cause |
|---|---|
| No `FtdModApi_status.txt` | The API didn't load. Check that `Mods\FtdModApi` holds `FtdModApi.dll`, `0Harmony.dll`, `plugin.json` and `header.header`, and that the mod is enabled. |
| "Dependencies not met" | FtdModApi is missing, disabled, or failed to load. |
| The mod is "too recent" | `gameversion` in its `plugin.json` is newer than your game. Update the game. |
| "Fatal error while initializing" | The mod's `OnLoad` threw an error. The log says what. Often it needs a newer FtdModApi. |
| A feature is `Unavailable` | A game update moved the code it uses. Look for a newer FtdModApi. |
| A tunable has no effect | Look for the key in `FtdModApi_tunables.txt`. Under WAITING means the key is misspelled or the mod that owns it is missing. Another mod, or a Player Value in the settings window, may also override it. |
| A changed value doesn't affect a craft | The game works out many stats when a design loads or changes. Reload the craft. |
| A content rule does nothing | `FtdModApi_content.txt` shows what each rule matched. Use the guid if the name isn't unique. |
| A modifier stops working mid-game | It threw 5 errors and was switched off for the session. The log has the errors. |
| The build can't copy the DLL | The game is running and has the file open. Close it. |
| "No .NET SDKs were found" | Only the .NET runtime is installed. Install the SDK. |

## More detail in the log

Turn on verbose logging in any enabled mod's `FtdModApi.tunables.json`, or in the settings window (Ctrl+Shift+M):

```json
{ "FtdModApi.VerboseLogging": true }
```

The API then logs each patch, each modifier and event handler, and each value change. Turn it off for normal play.

## Undoing settings

Values you set in the settings window are in `FtdModApi.player.json` in the player folder, and key bindings in
`FtdModApi.keybinds.json`. Close the game and move a file out of the folder to go back to the defaults.

## Reporting a problem

[Open an issue](https://github.com/robotnikthingy/FtD_Mod_API/issues) with:

- what you did, what you expected and what happened;
- the game version, the FtdModApi version and your other mods;
- `FtdModApi_status.txt` and the part of the game log with the error.

**Check the files before you post them.** They can contain folder paths with your Windows user name.
