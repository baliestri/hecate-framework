// Copyright (c) Bruno Sales <me@baliestri.dev>. All rights reserved.
// See the LICENSE file in the repository root for full license text.

using System.Net;
using System.Net.Sockets;
using Prototype.Network.Messages;
using Sylphie.Core;
using Sylphie.Network;

namespace Prototype.Network;

/// <summary>Keeps the counter and tells the clients about it. It has no thread of its own.</summary>
public sealed class CounterServer : IDisposable {
  /// <summary>How many times in a second the counter may change.</summary>
  public const int TICKS_PER_SECOND = 10;

  private readonly FixedStepClock _clock = new(TICKS_PER_SECOND);
  private readonly Counter _counter = new();
  private readonly int _eventLimit;
  private readonly NetworkServer _network;
  private readonly Dictionary<int, Connection> _players = [];
  private readonly Queue<int> _requests = [];
  private readonly Action<string> _write;

  /// <summary>Starts listening. Port zero uses any free port.</summary>
  /// <param name="endPoint">Address and port to listen on.</param>
  /// <param name="options">Limits of the connections.</param>
  /// <param name="write">Receives what to tell the person who runs the server.</param>
  /// <exception cref="SocketException">The address is in use or is not of this computer.</exception>
  public CounterServer(IPEndPoint endPoint, NetworkOptions options, Action<string> write) {
    ArgumentNullException.ThrowIfNull(options);
    (_write, _eventLimit) = (write, options.EventLimit);
    _network = new NetworkServer(endPoint, CounterProtocol.CreateCatalog(), options);
  }

  /// <summary>Address in use, with the real port when the requested one was zero.</summary>
  public IPEndPoint EndPoint => _network.EndPoint;

  /// <summary>Value of the counter.</summary>
  public int Value => _counter.Value;

  /// <summary>Numbers of the clients that were welcomed.</summary>
  public IReadOnlyCollection<int> Players => _players.Keys;

  /// <summary>Why the last connection ended, or None before the first end.</summary>
  public DisconnectReason LastReason { get; private set; }

  /// <summary>Closes every connection and stops listening.</summary>
  public void Dispose()
    => _network.Dispose();

  /// <summary>Handles what arrived and advances the ticks that are due.</summary>
  /// <param name="seconds">Time since the previous call.</param>
  public void Update(double seconds) {
    // The limit keeps clients that never stop sending from holding the loop forever.
    for (var read = 0; read < _eventLimit && _network.TryRead(out var item); read++)
      switch (item.Kind) {
        case NetworkEventKind.Message:
          Handle(item.Connection, item.Message!);
          break;
        case NetworkEventKind.Disconnected:
          Leave(item.Connection);
          break;
      }

    var ticks = _clock.Advance(seconds);
    for (var tick = _clock.Tick - ticks + 1; tick <= _clock.Tick; tick++) ChangeCounter(tick);
  }

  /// <summary>Closes the connection of a client, which may come back.</summary>
  /// <returns>False when there is no such client.</returns>
  public bool Kick(int player) {
    if (!_players.TryGetValue(player, out var connection)) { return false; }

    connection.Close();
    return true;
  }

  private void Handle(Connection connection, IMessage message) {
    var isPlayer = _players.ContainsKey(connection.Id);
    switch (message) {
      case Hello hello when !isPlayer:
        Join(connection, hello);
        break;
      case Add add when isPlayer:
        _requests.Enqueue(add.Amount);
        break;
      case Ping ping when isPlayer:
        connection.Send(new Pong(ping.Timestamp));
        break;
      default:
        connection.Close(DisconnectReason.InvalidData);
        break;
    }
  }

  private void Join(Connection connection, Hello hello) {
    if (hello.Version != CounterProtocol.VERSION) {
      _write($"Refused a client that speaks version {hello.Version}.");
      connection.Send(new Goodbye(
        $"This server speaks version {CounterProtocol.VERSION}, and the client speaks version {hello.Version}."));
      // Close would drop the explanation.
      connection.Finish();
      return;
    }

    _players.Add(connection.Id, connection);
    connection.Send(new Welcome(connection.Id, Value));
    _write($"Player {connection.Id} joined.");
  }

  private void Leave(Connection connection) {
    LastReason = connection.Reason;
    if (_players.Remove(connection.Id)) { _write($"Player {connection.Id} left: {connection.Reason}."); }
  }

  /// <summary>Applies every request, and tells the clients once.</summary>
  private void ChangeCounter(long tick) {
    var hasChanged = false;
    while (_requests.TryDequeue(out var amount)) hasChanged |= _counter.Add(amount);

    if (!hasChanged) { return; }

    foreach (var connection in _players.Values) connection.Send(new CounterChanged(tick, Value));
  }
}
