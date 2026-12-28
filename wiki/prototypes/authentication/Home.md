# Authentication showcase

`Prototype.Authentication` keeps accounts in a server, and lets in only who knows the password of one. A client that was
in comes back with a ticket, without the password. It runs in a terminal, on Linux and on Windows.

The [Network module](../../Network.md#authentication) does not authenticate. This showcase does it with messages of its
own, as a game would.

## Where each thing is

| To learn how to                                      | Read                                                          |
| ---------------------------------------------------- | ------------------------------------------------------------- |
| Send a password once, and then a ticket              | `Update` and `Handle` in `AuthenticationClient.cs`            |
| Take no message from who is not in                   | `Handle` in `AuthenticationServer.cs`                         |
| Close who does not sign in in time                   | `CloseLate` in `AuthenticationServer.cs`                      |
| Check a slow hash without stopping the loop          | `StartChecks` and `FinishChecks` in `AuthenticationServer.cs` |
| Keep a hash and not the password                     | `Account.cs`                                                  |
| Answer the same to a wrong password and no account   | `FindOrDecoy` in `Accounts.cs`                                |
| Block who guesses                                    | `Attempts.cs`                                                 |
| Give, take back, and expire tickets                  | `Sessions.cs`                                                 |
| Save the accounts without losing them                | `AccountFile.cs`                                              |
| Refuse data that makes no sense, and hide secrets    | `Messages/`                                                   |
| Keep a password out of a connection that is not safe | `Explain` in `AuthenticationClient.cs`                        |
| Test what happens while a password is checked        | `CheckTests.cs` in the tests                                  |
| Encrypt the connections                              | [With encryption](#with-encryption)                           |

## Modules

| Module                      | Used for                                  |
| --------------------------- | ----------------------------------------- |
| [Network](../../Network.md) | The messages, the server, and the clients |

## The tour

Without arguments, the program runs a server and its clients by itself, checks each thing that happens, and tells it:

```bash
dotnet run --project src/prototype/Prototype.Authentication
```

It shows a sign in, guesses that block a name, who is closed for saying nothing or asking too early, a ticket that works
and one that is taken back, a second sign in, and a restart of the server. It takes a few seconds and always writes the
same lines. When something does not go as expected, it stops there with `FAILED` and exit code 1.

## A server and its clients

Open a server in a terminal and one client in each of the others:

```bash
dotnet run --project src/prototype/Prototype.Authentication -- server
```

```bash
dotnet run --project src/prototype/Prototype.Authentication -- client
```

Only the server creates accounts. Write `add ana correct-horse` in it, and then `login ana correct-horse` in a client.
What is typed, passwords included, stays on the screen.

| Command of the client | Effect                                                   |
| --------------------- | -------------------------------------------------------- |
| `login NAME PASSWORD` | Signs in. Who is already in leaves first                 |
| `who`                 | Asks who is in, which only who signed in may             |
| `logout`              | Ends the session and its ticket                          |
| `quit`                | Ends the client. The server keeps its session for a time |

| Command of the server | Effect                                                                  |
| --------------------- | ----------------------------------------------------------------------- |
| `add NAME PASSWORD`   | Creates an account                                                      |
| `remove NAME`         | Removes it, and ends its session                                        |
| `list`                | Shows the accounts and who is in                                        |
| `kick NAME`           | Closes the connection. The client comes back with its ticket            |
| `revoke NAME`         | Ends the session. The client needs the password again                   |
| `stop`                | Ends the server. The clients wait for another one, which asks passwords |

## The rules

- A name has 1 to 16 letters or digits, and ignores case. A password has 8 to 128 characters, without spaces.
- A connection has 5 seconds to send a password or a ticket. Any other message closes it, also while the password is
  checked.
- Five attempts in a row with a name block it for 30 seconds, whether the account exists or not.
- A ticket works while its connection lasts, and for 10 minutes after it drops. It ends when the server stops.
- An account is in one place at a time. A second sign in closes the first, which does not try again.
- At most four passwords are checked at the same time. The others wait.

> [!WARNING]
> Who knows a name can keep its account blocked by guessing wrong passwords on purpose. Who is already in, or has a
> ticket, is not affected.

## Options

The first argument is the mode: `tour`, `server`, or `client`. The tour has no options. In the others, every option is a
name followed by a value. An unknown option or an invalid value shows what was expected and ends the program with exit
code 1.

| Option                       | Default                   | Effect                                                     |
| ---------------------------- | ------------------------- | ---------------------------------------------------------- |
| `--address 0.0.0.0`          | `127.0.0.1`               | Address that the server listens on                         |
| `--port 5000`                | `47801`                   | Port that the server listens on. With 0, it uses any free  |
| `--accounts ana.json`        | `artifacts/accounts.json` | File of the accounts, relative to where the program starts |
| `--server wss://example.org` | `ws://127.0.0.1:47801`    | Address that the client signs in to                        |

The file has the salt and the hash of each password, made with PBKDF2 and SHA-256, and how many iterations it took. A
server does not start with a file that it cannot read, and does not overwrite it.

## With encryption

A client sends a password over `ws://` only to its own computer. To another one, the address starts with `wss://`, which
needs a proxy in front of the server, as [Network](../../Network.md#on-the-internet) explains. To see one working on the
same computer, open the server of the showcase, and [Caddy](https://caddyserver.com) with the `Caddyfile` of the
showcase, which makes a certificate for itself:

```bash
podman run --rm --network host --name caddy \
  --volume ./src/prototype/Prototype.Authentication/Caddyfile:/etc/caddy/Caddyfile:ro docker.io/library/caddy:2
```

Copy the certificate of who issued it, and tell only this client to trust it, which works on Linux:

```bash
podman cp caddy:/data/caddy/pki/authorities/local/root.crt artifacts/caddy.crt
```

```bash
SSL_CERT_FILE=artifacts/caddy.crt dotnet run --project src/prototype/Prototype.Authentication -- client --server wss://localhost:8443
```

## What it does not do

A game would likely need more: creating accounts over the network, changing and recovering passwords, permissions, a
limit of attempts by address at the proxy, sessions that survive a restart, and hiding what is typed.
