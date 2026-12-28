# Network

`Sylphie.Network` exchanges binary messages over TCP. It knows nothing about games: a protocol registers its own
messages, and the module takes care of connections, framing, queues, and limits. It depends on no other module.

The [network showcase](prototypes/network/Home.md) shows this page working, with a server that decides.

## Example

This complete `Program.cs` runs a server and a client in the same process. The server answers in capitals:

```csharp
using System;
using System.Net;
using System.Threading;
using Sylphie.Network;

var catalog = new MessageCatalog().Register<Text>(1);
using var server = new NetworkServer(new IPEndPoint(IPAddress.Loopback, 0), catalog, new NetworkOptions());
using var client = new NetworkClient("127.0.0.1", server.EndPoint.Port, catalog, new NetworkOptions());

for (var isRunning = true; isRunning; Thread.Sleep(5)) {
  while (server.TryRead(out var received))
    if (received.Message is Text text) { received.Connection.Send(new Text(text.Value.ToUpperInvariant())); }

  while (client.TryRead(out var item))
    switch (item.Kind) {
      case NetworkEventKind.Connected:
        item.Connection.Send(new Text("hello"));
        break;
      case NetworkEventKind.Message:
        Console.WriteLine(((Text)item.Message!).Value); // HELLO
        isRunning = false;
        break;
    }
}

public sealed record Text(string Value) : IReadableMessage<Text> {
  public void Write(PacketWriter writer)
    => writer.WriteString(Value);

  public static Text Read(ref PacketReader reader)
    => new(reader.ReadString());
}
```

## Messages

- A message implements `IReadableMessage<T>`: `Write` puts its values in order and `Read` takes them back in the same
  order.
- `PacketWriter` and `PacketReader` handle bytes, integers of 16, 32, and 64 bits, and text. Integers are little-endian,
  and text is its size in bytes (`uint16`) followed by UTF-8.
- A `MessageCatalog` gives a number from 0 to 255 to each type. Both sides need the same catalog, complete before the
  first connection opens. Repeating a number or a type throws `ArgumentException`.
- On the wire, a frame is the size of what follows (`uint16`), the number of the type (`uint8`), and the content.
- `Read` should throw `ProtocolException` for values that make no sense, such as an unknown option. The reader already
  does it for data that ends too early, is left over, or is not valid UTF-8.

The module has no version number. A protocol that will change should send one in its first message.

## Events

- `TryRead` of `NetworkServer` and `NetworkClient` takes the next event and never waits. Call it in the loop of the
  game, until it returns false.
- The events of a connection come in order: `Connected`, any number of `Message`, and `Disconnected`.
- Sockets run in the background and only touch the queues, so the code that reads the events needs no locks.

## Connections

- `Send` queues a message and returns at once. After the end of the connection, it does nothing.
- `Finish` closes after sending what is queued, which lets a refusal reach the other side.
- `Close` closes at once and drops the queue.
- `Id` is unique among the connections of the same server or client.
- `Reason` tells why the connection ended:

| Reason | When |
| --- | --- |
| `Closed` | One of the sides closed it, or it was lost |
| `TimedOut` | The other side was silent for longer than `IdleTimeout` |
| `InvalidData` | The other side sent something outside the protocol |
| `SlowPeer` | The queue to the other side was full |

`Close` keeps the first reason, so a game can also close a connection with one of these.

## Client

- The client connects by itself when created and again whenever it is lost, waiting `RetryDelay` between attempts. Each
  attempt that succeeds produces a new `Connected`, with another connection.
- A failed attempt produces no event.
- `IdleTimeout` also applies to a healthy connection. Protocols without constant traffic need a message sent from time
  to time in both directions, such as a ping and its answer.

## Server

- Port 0 asks the system for a free one, and `EndPoint` has the port in use. This suits tests.
- A connection beyond `MaximumConnections` is closed without an event.
- `Dispose` closes every connection and waits for the background work to end.

## Limits

| Option | Default | Meaning |
| --- | --- | --- |
| `MaximumFrame` | 16 KiB | Largest message that is sent or accepted: its type and content |
| `OutgoingLimit` | 256 | Messages waiting to be sent before the peer counts as slow |
| `EventLimit` | 1024 | Events waiting to be read; when full, connections stop receiving until there is room |
| `MaximumConnections` | 32 | Connections open at the same time in a server |
| `IdleTimeout` | 15 s | Longest time without a complete message |
| `RetryDelay` | 2 s | How long a client waits before connecting again |

`Send` throws `ArgumentException` for a message larger than `MaximumFrame`, and the connection stays open. Both sides
need the same limit: one that is accepted here and not there ends the connection with `InvalidData`.

> [!WARNING]
> There is no encryption and no authentication. Use it on a network that you trust.
