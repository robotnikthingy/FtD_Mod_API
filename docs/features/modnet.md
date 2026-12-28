# ModNet

Reference: [ModNet](../api/modnet.md).

Mods can send their own messages between the host and clients. Get a channel, handle what arrives, and send:

```csharp
var sync = ModNet.Channel("MyMod", "sync");          // same names on every machine
sync.OnReceive(m =>
{
    var value = m.Reader.ReadFloat();                // read in the order it was written
    if (m.FromHost) Apply(value);                    // on a client: the host's answer
    else sync.SendToClientsExcept(m.Sender, new ModNetWriter().Write(value)); // on the host: pass it on
});
sync.SendToHost(new ModNetWriter().Write(1.5f));     // from any machine
```

- **Who sends what:** anyone can `SendToHost`; only the host can `SendToClients`, `SendTo(client)` and `SendToClientsExcept(client)`. `m.Sender` is the client (on the host) or the host (on a client), and is what `SendTo` takes.
- **Only machines with the API:** when a client joins, the API on both sides says which channels it has. Messages only go to machines that have the channel, so a player without your mod gets nothing. `ModNet.Peers` lists the other machines (version, channels, `HasMod`); `ModNet.PeerJoined` / `PeerLeft` say when they come and go.
- **Single player and hosting:** this machine is the host, so `SendToHost` arrives here (next frame), going through the game's own message code. Your mod works the same without a second player.
- **Testing alone:** turn on `ModNetLoopback` (FtdModApi settings, or `"FtdModApi.ModNetLoopback": true` in a tunables file). Messages the host sends to clients are then also delivered here, with `m.FromHost` and `m.IsLoopback` true, so both directions of your code run on one machine. The example mod's Ctrl+L sends a ping and shows the pong.
- **Limits:** up to 256 KB per message, delivered reliably and in order. Handlers run on the main thread; sending works from any thread (it is queued to the main thread).
- **Values:** `ModNetWriter` / `ModNetReader` handle bool, byte, int, uint, long, ulong, float, double, string, byte[], Guid, Vector3, Vector3d, Quaternion and Color. Reading past the end throws `ModNetFormatException`, logged once per handler.
- **Not covered yet:** testing with a real second player. Everything up to the Steam connection itself runs in single player; the handshake and peer list are only exercised in a real multiplayer game. With verbose logging on, the API logs each connection and handshake, so testers' logs show what happened.
