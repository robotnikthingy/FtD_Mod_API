# Logging

Reference: [Core](../api/core.md).

`FtdApi.GetLog("MyMod")` gives a logger that prefixes every line with your mod id. Besides Info/Warning/Error
it has `Verbose(...)`: extra detail written only when verbose logging is on. One switch covers the API and every
mod using it:

```json
{ "FtdModApi.VerboseLogging": true }      // in any enabled mod's FtdModApi.tunables.json
```

With it on, the API logs every patch target, modifier registration, first run of each hook, tunable change
(including waiting ones), content rule outcome, modded part and pellet resolution, gauge cap changes, and the
first loader-timing and block-health change per block type. Use `log.Verbose(() => ...)` on hot paths so the
message is only built when needed, and `VerboseOnce(key, ...)` for things that happen thousands of times.
