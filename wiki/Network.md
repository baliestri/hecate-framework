# Network

`Sylphie.Network` exchanges binary messages over WebSocket. It knows nothing about games: a protocol registers its own
messages, and the module takes care of connections, queues, and limits. It depends on no other module.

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
using var client = new NetworkClient(new Uri($"ws://{server.EndPoint}"), catalog, new NetworkOptions());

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
- A `MessageCatalog` gives a number from 1 to 255 to each type. Both sides need the same catalog, complete before the
  first connection opens. Repeating a number or a type throws `ArgumentException`, and so does the number 0, which is of
  the [pings](#pings).
- On the wire, each message is a binary message of the WebSocket: the number of the type (`uint8`) and the content.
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
- The connections of a server that is full, or who asks for something else, never become a `Connection`. See
  [Server](#server).
- `Id` is unique among the connections of the same server or client.
- `Reason` tells why the connection ended:

| Reason        | When                                                    |
| ------------- | ------------------------------------------------------- |
| `Closed`      | One of the sides closed it, or it was lost              |
| `TimedOut`    | The other side was silent for longer than `IdleTimeout` |
| `InvalidData` | The other side sent something outside the protocol      |
| `SlowPeer`    | The queue to the other side was full                    |

`Close` keeps the first reason, so a game can also close a connection with one of these.

## Client

- The address starts with `wss://`, which is encrypted, or with `ws://`, which is not. Anything else throws
  `ArgumentException`.
- With `wss://`, the certificate must be valid for the name in the address, and the system must trust who issued it.
  There is no option to ignore a certificate.
- The client connects by itself when created and again whenever it is lost, waiting `RetryDelay` between attempts. Each
  attempt that succeeds produces a new `Connected`, with another connection.
- When the name has more than one address, the client tries the next one after 250 ms without giving up on the others,
  and stays with the first that answers.
- An attempt takes `ConnectTimeout` at most. A failed one produces no event, and `LastFailure` tells why.

`State` and `LastFailure` can be read at any time, such as to draw the screen of who is waiting:

| `State`      | When                                                        |
| ------------ | ----------------------------------------------------------- |
| `Connecting` | An attempt is in progress                                   |
| `Connected`  | The connection is open                                      |
| `Waiting`    | There is no connection, and the next attempt is not due yet |

| `LastFailure` | When                                                                                |
| ------------- | ----------------------------------------------------------------------------------- |
| `None`        | The last attempt succeeded, or none has ended yet                                   |
| `Unreachable` | The name does not exist, or nobody answered in time                                 |
| `Untrusted`   | The encryption could not start, such as with a certificate that expired             |
| `Refused`     | Something is there and opened no WebSocket, such as a full server, or a proxy alone |

Losing a connection is not a failure: `Reason` of the connection tells about it, and `LastFailure` changes only if the
next attempt fails.

## Pings

- The client sends a ping when it connects and then at each `PingInterval`, and the server returns it. Neither reaches
  the events.
- `Latency` of the client is the time that the last one took to go and come back. It is null before the first answer and
  without a connection.
- The answer does not wait for the loop of the game, so `Latency` measures the network and not the time of a tick. It
  does wait for the messages that are already in the queue.
- Pings count for `IdleTimeout`, so a protocol needs no message of its own to keep a quiet connection.
- In a server, they only count after the first message. Who connects and never says anything leaves after `IdleTimeout`.
- A game that stopped responding stays connected, until its events fill the queue. A protocol that needs to notice it has
  to use a message of its own.
- On the wire, both are the number 0 followed by the same 8 bytes, which only the client understands.

`PingInterval` must be shorter than the `IdleTimeout` of both sides. With `Timeout.InfiniteTimeSpan`, there are no pings,
and the protocol has to keep the connection by itself.

## Server

- Port 0 asks the system for a free one, and `EndPoint` has the port in use. This suits tests.
- Who connects has `HandshakeTimeout` to ask for a WebSocket, and already counts in `MaximumConnections`. `Connected`
  comes after the server accepts.
- The server refuses without an event, and answers why:

| Answer | When                                                        |
| ------ | ----------------------------------------------------------- |
| `400`  | The request is not valid, or is larger than 8 KiB           |
| `426`  | It is valid, but does not ask for a WebSocket of version 13 |
| `503`  | There is no place for another connection                    |

- The path of the address and the `Origin` header are not verified.
- `Dispose` closes every connection and waits for the background work to end.

## Limits

| Option               | Default | Meaning                                                                              |
| -------------------- | ------- | ------------------------------------------------------------------------------------ |
| `MaximumFrame`       | 16 KiB  | Largest message that is sent or accepted: its type and content                       |
| `OutgoingLimit`      | 256     | Messages waiting to be sent before the peer counts as slow                           |
| `EventLimit`         | 1024    | Events waiting to be read; when full, connections stop receiving until there is room |
| `MaximumConnections` | 32      | Connections open at the same time in a server                                        |
| `IdleTimeout`        | 15 s    | Longest time without a complete message or a ping                                    |
| `PingInterval`       | 5 s     | Time between two pings of a client                                                   |
| `RetryDelay`         | 2 s     | How long a client waits before connecting again                                      |
| `HandshakeTimeout`   | 5 s     | Longest time that a server waits for the request that opens a connection             |
| `ConnectTimeout`     | 10 s    | Longest time of one attempt of a client                                              |

`Send` throws `ArgumentException` for a message larger than `MaximumFrame`, and the connection stays open. Both sides
need the same limit: one that is accepted here and not there ends the connection with `InvalidData`.

## Authentication

The module does not know who is on the other side. Accounts, passwords, tokens, and bans depend on each game and on
where it is published, so the game authenticates, with messages of its own:

- The client sends its credential in its first message, at each `Connected`, because every new connection starts
  unknown.
- The server takes no other message from a connection that it has not accepted.
- To refuse, the server sends why and calls `Finish`. The client keeps connecting by itself, so a game that has no other
  credential to try disposes it.
- The server gives each connection a deadline to authenticate, and calls `Close` on the ones that miss it. `IdleTimeout`
  is not enough: after the first message, pings keep the connection, and it holds one of the `MaximumConnections`.
- Outside a network that you trust, a credential only travels with `wss://`.

The server does not tell the address of who connected, nor the path and headers of the request that opened the
WebSocket. A limit of attempts by address belongs to the proxy, which sees it.

The [authentication showcase](prototypes/authentication/Home.md) does all of this with accounts that its server keeps.

## On the internet

The server has no encryption. On the internet, it stays behind a reverse proxy, which must:

- Have a certificate for the name that the clients use, and receive them with `wss://`.
- Pass on the request that opens a WebSocket. Some proxies only do it when configured.
- Be on the same computer as the server, or on a private network with it, because nothing is encrypted between them.
- Allow connections with little traffic. The time that it accepts without any must be longer than the time between two
  pings, which is `PingInterval`.

Listen on `IPAddress.Loopback` when the proxy is on the same computer, so that nobody goes around it. A proxy may end
the connections when it restarts, and the clients come back by themselves.

> [!WARNING]
> The module does no [authentication](#authentication), and `ws://` has no encryption. Without the two, use it only on a
> network that you trust.
