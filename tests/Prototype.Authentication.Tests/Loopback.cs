// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using Sylphie.Network;

namespace Prototype.Authentication.Tests;

/// <summary>A server and its clients in this computer, updated by the test.</summary>
internal sealed class Loopback : IDisposable {
  public const string PASSWORD = "correct-horse";

  private readonly static TimeSpan _patience = TimeSpan.FromSeconds(10);
  private readonly List<AuthenticationClient> _clients = [];
  private readonly TimeSpan? _deadline;
  private readonly Func<Account, string, bool>? _matches;

  // On Linux, has the port from beginning to end and never listens, so that the system does not give the port to someone
  // else while there is no server. The server shares it there. Windows does not allow that, and only the server has it.
  private readonly Socket _port = new(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
  private readonly List<Stranger> _strangers = [];

  public Loopback(TimeSpan? deadline = null, Func<Account, string, bool>? matches = null) {
    (_deadline, _matches) = (deadline, matches);
    Accounts.Add("ana", PASSWORD);
    Accounts.Add("bia", PASSWORD);
    var endPoint = new IPEndPoint(IPAddress.Loopback, 0);
    if (OperatingSystem.IsLinux()) {
      _port.Bind(endPoint);
      endPoint = (IPEndPoint)_port.LocalEndPoint!;
    }

    Server = Listen(endPoint);
  }

  private Accounts Accounts { get; } = new(1000);

  public AuthenticationServer Server { get; private set; }

  /// <summary>What the server said.</summary>
  public List<string> Lines { get; } = [];

  /// <summary>What the clients said.</summary>
  public List<string> ClientLines { get; } = [];

  public Uri Address => new($"ws://{Server.EndPoint}");

  public void Dispose() {
    foreach (var client in _clients) client.Dispose();

    foreach (var stranger in _strangers) stranger.Dispose();

    Server.Dispose();
    _port.Dispose();
  }

  /// <summary>Opens a client that comes back quickly. It connects only when it signs in.</summary>
  public AuthenticationClient Open(uint version = AuthenticationProtocol.VERSION) {
    var options = new NetworkOptions {
      RetryDelay = TimeSpan.FromMilliseconds(50), PingInterval = TimeSpan.FromMilliseconds(50)
    };
    var client = new AuthenticationClient(Address, options, ClientLines.Add) { Version = version };
    _clients.Add(client);
    return client;
  }

  /// <summary>Opens a client and waits until it is in.</summary>
  public AuthenticationClient SignIn(string name) {
    var client = Open();
    Assert.True(client.Login(name, PASSWORD));
    Until(() => client.Name is not null);
    return client;
  }

  /// <summary>Closes a client, as a program that ends.</summary>
  public void Leave(AuthenticationClient client) {
    _clients.Remove(client);
    client.Dispose();
  }

  /// <summary>Opens a connection that says only what the test says, and does not come back.</summary>
  public Stranger Connect() {
    var stranger = new Stranger(this);
    _strangers.Add(stranger);
    stranger.Open();
    return stranger;
  }

  /// <summary>Puts another server in the same port, with the same accounts.</summary>
  public void Restart() {
    var endPoint = Server.EndPoint;
    Server.Dispose();
    Until(() => _clients.TrueForAll(client => client.LastFailure == ConnectionFailure.Unreachable), false);
    Server = Listen(endPoint);
  }

  /// <summary>Waits until the server ends a connection for a reason.</summary>
  public void UntilEnded(DisconnectReason reason)
    => Until(() => Server.LastReason == reason);

  /// <summary>Updates everything for a while.</summary>
  public void Wait(TimeSpan time) {
    var start = Stopwatch.GetTimestamp();
    Until(() => Stopwatch.GetElapsedTime(start) > time);
  }

  /// <summary>Updates everything until something happens. It has 10 seconds.</summary>
  public void Until(Func<bool> condition, bool updatesServer = true) {
    var start = Stopwatch.GetTimestamp();
    var previous = start;
    while (!condition()) {
      Assert.True(Stopwatch.GetElapsedTime(start) < _patience, "It took too long.");
      // Tests run in threads of the pool, which the connections also need. The pool replaces a thread that waits for a
      // task, and not one that sleeps.
      Task.Delay(1).Wait();
      var now = Stopwatch.GetTimestamp();
      var seconds = Stopwatch.GetElapsedTime(previous, now).TotalSeconds;
      previous = now;
      if (updatesServer) { Server.Update(seconds); }

      foreach (var client in _clients) client.Update();
    }
  }

  private AuthenticationServer Listen(IPEndPoint endPoint) {
    return new AuthenticationServer(endPoint, new NetworkOptions(), Accounts, Lines.Add) {
      Deadline = _deadline ?? AuthenticationServer.DefaultDeadline,
      Matches = _matches ?? (static (account, password) => account.Matches(password))
    };
  }
}
