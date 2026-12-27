# Network showcase

`Prototype.Network` shares a counter between a server and its clients. The clients ask for changes, the server decides,
and everyone shows what it decided. It runs in a terminal, on Linux and on Windows.

## Where each thing is

| To learn how to | Read |
| --- | --- |
| Give numbers to the messages and a version to the protocol | `CounterProtocol.cs` |
| Write a message, read it back, and refuse data that makes no sense | `Add.cs` in `Messages/` |
| Read the events of a server and answer them | `Update` and `Handle` in `CounterServer.cs` |
| Change the state in fixed steps, whatever the speed of the loop | `Update` and `ChangeCounter` in `CounterServer.cs` |
| Refuse a client and explain why | `Join` in `CounterServer.cs` |
| Follow a server that falls and comes back | `CounterClient.cs` |
| Measure the delay and keep a quiet connection | `Update` and `Handle` in `CounterClient.cs` |
| Keep the rules apart from the connections | `Counter.cs` |
| Test a server and its clients in one process | `Loopback.cs` in the tests |

## Modules

| Module | Used for |
| --- | --- |
| [Network](../../Network.md) | The messages, the server, and the clients |
| [Core](../../Core.md) | The fixed-step clock of the server |

## Running

Open a server in a terminal and one client in each of the others:

```bash
dotnet run --project src/prototype/Prototype.Network -- server
```

```bash
dotnet run --project src/prototype/Prototype.Network -- client
```

| Command of the client | Effect |
| --- | --- |
| `add 5` | Asks to add an amount from -50 to 50. The counter stays from 0 to 100 |
| `ping` | Shows how long the last question and its answer took |
| `bad` | Sends an amount that the server refuses to read, which ends the connection |
| `quit` | Ends the client |

| Command of the server | Effect |
| --- | --- |
| `kick 1` | Closes the connection of a player, who comes back after two seconds |
| `stop` | Ends the server. The clients wait for another one |

The server applies the requests ten times in a second, and sends the value only when it changed. It answers a ping at
once.

## Options

After the mode, every option is a name followed by a value. An unknown option or an invalid value shows what was
expected and ends the program with exit code 1.

| Option | Default | Effect |
| --- | --- | --- |
| `--address 0.0.0.0` | `127.0.0.1` | Address that the server listens on, or name or address that the client connects to |
| `--port 5000` | `47800` | Port of the server. With 0, a server uses any free one and shows it |
| `--version 2` | `1` | Version that a client says to speak. The server refuses any other than its own |

> [!WARNING]
> There is no encryption and no authentication. Use another address than the default only on a network that you trust.
