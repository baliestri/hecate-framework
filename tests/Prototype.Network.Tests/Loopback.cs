// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using Sylphie.Network;

namespace Prototype.Network.Tests;

/// <summary>A server and its clients in this computer, updated by the test.</summary>
internal sealed class Loopback : IDisposable {
  private readonly static TimeSpan _patience = TimeSpan.FromSeconds(10);
  private readonly List<CounterClient> _clients = [];

  // Has the port from beginning to end and never listens. Without it, the system may give the port to someone else while
  // there is no server. Linux lets the server share it.
  private readonly Socket _port = new(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);

  public Loopback(NetworkOptions? options = null) {
    _port.Bind(new IPEndPoint(IPAddress.Loopback, 0));
    Server = new CounterServer((IPEndPoint)_port.LocalEndPoint!, options ?? new NetworkOptions(), Lines.Add);
  }

  public CounterServer Server { get; private set; }

  /// <summary>What the server said.</summary>
  public List<string> Lines { get; } = [];

  /// <summary>What the clients said.</summary>
  public List<string> ClientLines { get; } = [];

  public void Dispose() {
    foreach (var client in _clients) client.Dispose();

    Server.Dispose();
    _port.Dispose();
  }

  /// <summary>Opens a client that comes back quickly.</summary>
  public CounterClient Open(uint version = CounterProtocol.VERSION, TimeSpan? pingInterval = null) {
    var options = new NetworkOptions {
      RetryDelay = TimeSpan.FromMilliseconds(50), PingInterval = pingInterval ?? TimeSpan.FromMilliseconds(50)
    };
    var client = new CounterClient(new Uri($"ws://{Server.EndPoint}"), options, ClientLines.Add) { Version = version };
    _clients.Add(client);
    return client;
  }

  /// <summary>Opens a client and waits until it is in.</summary>
  public CounterClient Join() {
    var client = Open();
    Until(() => client.Player is not null);
    return client;
  }

  /// <summary>Closes a client.</summary>
  public void Leave(CounterClient client) {
    _clients.Remove(client);
    client.Dispose();
  }

  /// <summary>Puts another server in the same port, after every client knows that there is none.</summary>
  public void Restart() {
    var endPoint = Server.EndPoint;
    Server.Dispose();
    Until(() => _clients.TrueForAll(client => client.LastFailure == ConnectionFailure.Unreachable), false);
    Server = new CounterServer(endPoint, new NetworkOptions(), Lines.Add);
  }

  /// <summary>Waits until the server ends a connection for a reason.</summary>
  public void UntilEnded(DisconnectReason reason)
    => Until(() => Server.LastReason == reason);

  /// <summary>Waits until a client that knows nothing of the counter is connected.</summary>
  public Connection Connect(NetworkClient stranger) {
    Connection? connection = null;
    Until(() =>
    {
      if (stranger.TryRead(out var item)) { connection = item.Connection; }

      return connection is not null;
    });
    return connection!;
  }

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
      Thread.Sleep(1);
      var now = Stopwatch.GetTimestamp();
      var seconds = Stopwatch.GetElapsedTime(previous, now).TotalSeconds;
      previous = now;
      if (updatesServer) { Server.Update(seconds); }

      foreach (var client in _clients) client.Update();
    }
  }
}
