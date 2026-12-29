# Network showcase

`Prototype.Network` shares a counter between a server and its clients. The clients ask for changes, the server decides,
and everyone shows what it decided. It runs in a terminal, on Linux and on Windows.

## Where each thing is

| To learn how to                                                    | Read                                               |
| ------------------------------------------------------------------ | -------------------------------------------------- |
| Give numbers to the messages and a version to the protocol         | `CounterProtocol.cs`                               |
| Write a message, read it back, and refuse data that makes no sense | `Add.cs` in `Messages/`                            |
| Read the events of a server and answer them                        | `Update` and `Handle` in `CounterServer.cs`        |
| Change the state in fixed steps, whatever the speed of the loop    | `Update` and `ChangeCounter` in `CounterServer.cs` |
| Refuse a client and explain why                                    | `Join` in `CounterServer.cs`                       |
| Follow a server that falls and comes back                          | `CounterClient.cs`                                 |
| Show the delay, and why there is no connection                     | `Latency` and `Update` in `CounterClient.cs`       |
| Keep the rules apart from the connections                          | `Counter.cs`                                       |
| Run a server and its clients in one process                        | `Tour.cs`                                          |
| Set limits, such as how many clients fit                           | `OpenServer` in `Tour.cs`                          |
| Test a server and its clients                                      | `Loopback.cs` in the tests                         |
| Encrypt the connections                                            | [With encryption](#with-encryption)                |

## Modules

| Module                      | Used for                                  |
| --------------------------- | ----------------------------------------- |
| [Network](../../Network.md) | The messages, the server, and the clients |
| [Core](../../Core.md)       | The fixed-step clock of the server        |

## The tour

Without arguments, the program runs a server and its clients by itself, checks each thing that happens, and tells it:

```bash
dotnet run --project src/prototype/Prototype.Network
```

It shows how clients join, are refused, change the counter, stay when quiet, and leave for each reason, and what the
clients know when the server falls or has no place left. It takes a few seconds and always writes the same lines, so it
plays the role that `--capture` has in the other showcases. When something does not go as expected, it stops there with
`FAILED` and exit code 1.

## A server and its clients

Open a server in a terminal and one client in each of the others:

```bash
dotnet run --project src/prototype/Prototype.Network -- server
```

```bash
dotnet run --project src/prototype/Prototype.Network -- client
```

| Command of the client | Effect                                                                     |
| --------------------- | -------------------------------------------------------------------------- |
| `add 5`               | Asks to add an amount from -50 to 50. The counter stays from 0 to 100      |
| `ping`                | Shows how long the last ping took to go and come back                      |
| `bad`                 | Sends an amount that the server refuses to read, which ends the connection |
| `quit`                | Ends the client                                                            |

| Command of the server | Effect                                                              |
| --------------------- | ------------------------------------------------------------------- |
| `kick 1`              | Closes the connection of a player, who comes back after two seconds |
| `stop`                | Ends the server. The clients wait for another one                   |

The server applies the requests ten times in a second, and sends the value only when it changed.

A client that cannot connect says why, once for each reason, and keeps trying: `Unreachable` without a server, or
`Refused` when it is full. [Network](../../Network.md#client) has the complete list.

## Options

The first argument is the mode: `tour`, `server`, or `client`. The tour has no options. In the others, every option is a
name followed by a value. An unknown option or an invalid value shows what was expected and ends the program with exit
code 1.

| Option                             | Default                | Effect                                                                         |
| ---------------------------------- | ---------------------- | ------------------------------------------------------------------------------ |
| `--address 0.0.0.0`                | `127.0.0.1`            | Address that the server listens on                                             |
| `--port 5000`                      | `47800`                | Port that the server listens on. With 0, it uses any free one and shows it     |
| `--server ws://192.168.0.10:47800` | `ws://127.0.0.1:47800` | Address that the client connects to                                            |
| `--version 1`                      | `2`                    | Version that a client says to speak. The server refuses any other than its own |

## With encryption

The server has none, so it needs a proxy in front of it, as [Network](../../Network.md#on-the-internet) explains. To see
one working on the same computer, open the server of the showcase, and [Caddy](https://caddyserver.com) with
the `Caddyfile` of the showcase, which makes a certificate for itself:

```bash
podman run --rm --network host --name caddy \
  --volume ./src/prototype/Prototype.Network/Caddyfile:/etc/caddy/Caddyfile:ro docker.io/library/caddy:2
```

Nobody trusts that certificate yet, so a client that connects now says `Untrusted` and keeps trying. Copy the
certificate of who issued it, and tell only this client to trust it, which works on Linux:

```bash
podman cp caddy:/data/caddy/pki/authorities/local/root.crt artifacts/caddy.crt
```

```bash
SSL_CERT_FILE=artifacts/caddy.crt dotnet run --project src/prototype/Prototype.Network -- client --server wss://localhost:8443
```

On the internet, the proxy has a certificate that every computer trusts, and the client needs only `--server`.

> [!WARNING]
> There is no authentication, and `ws://` has no encryption. Use another address than the default only on a network that
> you trust.
