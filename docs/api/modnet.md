<!-- Written by RunApiDocs.ps1 from the XML comments in FtdModApi/. Edit the comments, not this file. -->

# ModNet

Messages between the host and clients in multiplayer.

[All pages](README.md)

## Types on this page

- [`ModNet`](#modnet)
- [`ModNetChannel`](#modnetchannel)
- [`ModNetFormatException`](#modnetformatexception)
- [`ModNetMessage`](#modnetmessage)
- [`ModNetPeer`](#modnetpeer)
- [`ModNetPeerEvent`](#modnetpeerevent)
- [`ModNetReader`](#modnetreader)
- [`ModNetWriter`](#modnetwriter)

## ModNet

```csharp
public static class ModNet
```

Messages between the copies of a mod in a multiplayer game, carried by the game's own network messages. Get a channel with `ModNet.Channel`, handle what arrives with `ModNetChannel.OnReceive`, and send with `ModNetChannel.SendToHost` (from anyone) or `ModNetChannel.SendToClients` (from the host).

Only machines running FtdModApi take part: when a client joins, the API on each side tells the other which channels it has, and messages are only sent to machines that have the channel (`ModNet.Peers`). In single player this machine is the host, so `SendToHost` arrives here, through the game's own message code. Set `ModNet.LoopbackClients` to also receive here what the host sends to clients, to test both directions alone.

```csharp
var ping = ModNet.Channel("MyMod", "ping");
ping.OnReceive(m =>
{
    if (m.FromHost) log.Info("Host says " + m.Reader.ReadString());
    else if (m.Sender != null) ping.SendTo(m.Sender, new ModNetWriter().Write("pong to " + m.SenderName));
});
ping.SendToHost(new ModNetWriter().Write("ping"));
```

**Fields**

- `const uint NetworkIdentityId = 873`  
  The game network identity the API uses (game ids under 1000 are fixed; the game uses 0 and 50-55).
- `const int MaxMessageBytes = 262144`  
  Largest message contents, in bytes.

**Properties**

- `static IReadOnlyList<ModNetChannel> Channels { get; }`  
  Every channel this machine has.
- `static bool IsMultiplayer { get; }`  
  True in a multiplayer game (as host or client).
- `static bool IsHost { get; }`  
  True on the host, and in single player.
- `static bool IsClient { get; }`  
  True on a client in a multiplayer game.
- `static IReadOnlyList<ModNetPeer> Peers { get; }`  
  The other machines running FtdModApi: on the host, the clients that have it; on a client, the host (once it answered). Empty in single player.
- `static bool LoopbackClients { get; set; }`  
  For testing alone: on the host or in single player, what is sent to clients is also delivered here as if this machine were a client (`ModNetMessage.FromHost` true, `ModNetMessage.IsLoopback` true). Off by default; the tunable "FtdModApi.ModNetLoopback" turns it on too.
- `static EventChannel<ModNetPeerEvent> PeerJoined { get; }`  
  A machine running FtdModApi connected (after it said which channels it has). Every machine. On the host, this is the moment to send a new client its starting state: messages sent to a client before this are not delivered.
- `static EventChannel<ModNetPeerEvent> PeerLeft { get; }`  
  A machine running FtdModApi left (or this machine left the game). Every machine.

**Methods**

- `static ModNetChannel Channel(string modId, string name)`  
  A channel for one kind of message of a mod. Call on the main thread, ideally in OnLoad; the same mod id and name give the same channel. Every copy of the mod must use the same names.

## ModNetChannel

```csharp
public sealed class ModNetChannel
```

One kind of message of a mod. Get it with `ModNet.Channel`.

**Properties**

- `string ModId { get; }`
- `string Name { get; }`
- `string Id { get; }`  
  "ModId/Name".

**Methods**

- `void OnReceive(Action<ModNetMessage> handler)`  
  Runs the handler for every message that arrives on this channel, on the main thread. A handler that throws is logged (once) and the others still run.
- `bool SendToHost(ModNetWriter message)`  
  Sends to the host. On the host and in single player it arrives on this machine (next frame). On a client that just joined, it waits until the host answered the handshake. False when it won't be sent (the host doesn't have this channel or doesn't run FtdModApi). True means handed to the game, not delivered. Any thread (off the main thread it is queued and returns true).
- `bool SendToHost(byte[] message)`
- `int SendToClients(ModNetWriter message)`  
  Host only: sends to every client that has this channel. Returns how many clients it was handed to (0 off the main thread, where it is queued). Clients that haven't finished the handshake are skipped: send starting state from `ModNet.PeerJoined`.
- `int SendToClients(byte[] message)`
- `int SendToClientsExcept(IConnectionData except, ModNetWriter message)`  
  Host only: sends to every client that has this channel except one (e.g. the one that sent it).
- `bool SendTo(IConnectionData client, ModNetWriter message)`  
  Host only: sends to one client (e.g. `ModNetMessage.Sender`). True when sent.
- `bool SendTo(IConnectionData client, byte[] message)`  
  Host only: sends raw bytes to one client.
- `int SendToClientsExcept(IConnectionData except, byte[] message)`  
  Host only: sends raw bytes to every client that has this channel except one.

## ModNetFormatException

```csharp
public sealed class ModNetFormatException : Exception
```

Thrown when a message is shorter than what is read from it, or otherwise malformed.

**Constructors**

- `ModNetFormatException(string message)`

## ModNetMessage

```csharp
public sealed class ModNetMessage
```

A message that arrived on a channel.

**Properties**

- `ModNetChannel Channel { get; }`
- `ModNetReader Reader { get; }`  
  Reads the contents (from the start for each handler).
- `byte[] Bytes { get; }`  
  The raw contents.
- `IConnectionData Sender { get; }`  
  Who sent it: on the host, the client (use it with `ModNetChannel.SendTo` to answer); on a client, the host. Null when it came from this machine.
- `string SenderName { get; }`  
  The sender's player name, or "this machine".
- `bool FromHost { get; }`  
  True when the host sent it (it arrived on a client, or by `ModNet.LoopbackClients`).
- `bool IsLoopback { get; }`  
  True when it never left this machine (single player, the host's own SendToHost, or loopback).

## ModNetPeer

```csharp
public sealed class ModNetPeer
```

Another machine running FtdModApi.

**Properties**

- `IConnectionData Connection { get; }`  
  The game's connection for the machine. Game object.
- `bool IsHost { get; }`  
  True for the host (seen from a client).
- `string Name { get; }`
- `string ApiVersion { get; }`  
  Its FtdModApi version.
- `IReadOnlyCollection<string> Channels { get; }`  
  The channels it has ("ModId/Name").

**Methods**

- `bool Has(string channelId)`  
  True when it has the channel.
- `bool Has(ModNetChannel channel)`  
  True when it has the channel.
- `bool HasMod(string modId)`  
  True when it has any channel of the mod (a rough "has this mod" check).

## ModNetPeerEvent

```csharp
public sealed class ModNetPeerEvent : GameEvent
```

A machine running FtdModApi connected or left.

**Properties**

- `ModNetPeer Peer { get; }`

Also has everything from [`GameEvent`](events.md#gameevent).

## ModNetReader

```csharp
public sealed class ModNetReader
```

Reads the contents of a received ModNet message, in the order it was written.

**Constructors**

- `ModNetReader(byte[] data)`

**Properties**

- `int Remaining { get; }`  
  Bytes not read yet.
- `byte[] Bytes { get; }`  
  The whole message.

**Methods**

- `bool ReadBool()`
- `byte ReadByte()`
- `int ReadInt()`
- `uint ReadUInt()`
- `long ReadLong()`
- `ulong ReadULong()`
- `float ReadFloat()`
- `double ReadDouble()`
- `string ReadString()`
- `byte[] ReadBytes()`
- `Guid ReadGuid()`
- `Vector3 ReadVector3()`
- `Vector3d ReadVector3d()`
- `Quaternion ReadQuaternion()`
- `Color ReadColor()`

## ModNetWriter

```csharp
public sealed class ModNetWriter
```

Builds the contents of a ModNet message. Write values in an order, and read them back in the same order with `ModNetReader`.

**Properties**

- `int Length { get; }`  
  Bytes written so far.

**Methods**

- `ModNetWriter Write(bool v)`
- `ModNetWriter Write(byte v)`
- `ModNetWriter Write(int v)`
- `ModNetWriter Write(uint v)`
- `ModNetWriter Write(long v)`
- `ModNetWriter Write(ulong v)`
- `ModNetWriter Write(float v)`
- `ModNetWriter Write(double v)`
- `ModNetWriter Write(string v)`  
  Writes text (null is written as an empty string).
- `ModNetWriter Write(byte[] v)`  
  Writes a byte array (null is written as empty).
- `ModNetWriter Write(Guid v)`
- `ModNetWriter Write(Vector3 v)`
- `ModNetWriter Write(Vector3d v)`
- `ModNetWriter Write(Quaternion v)`
- `ModNetWriter Write(Color v)`
- `byte[] ToArray()`  
  The message contents.
