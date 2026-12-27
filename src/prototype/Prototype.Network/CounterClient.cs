// Copyright (c) Bruno Sales <me@baliestri.dev>. All rights reserved.
// See the LICENSE file in the repository root for full license text.

using System.Diagnostics;
using Prototype.Network.Messages;
using Sylphie.Network;

namespace Prototype.Network;

/// <summary>Shows what the server decides. It has no thread of its own.</summary>
/// <param name="host">Name or address of the server.</param>
/// <param name="port">Port of the server.</param>
/// <param name="options">Limits of the connection, and how long to wait before trying again.</param>
/// <param name="write">Receives what to tell the player.</param>
public sealed class CounterClient(string host, int port, NetworkOptions options, Action<string> write) : IDisposable {
  private readonly NetworkClient _network = new(host, port, CounterProtocol.CreateCatalog(), options);
  private Connection? _connection;
  private double _sincePing;

  /// <summary>Version that the client says to speak.</summary>
  public uint Version { get; init; } = CounterProtocol.VERSION;

  /// <summary>Time between two pings, or <see cref="Timeout.InfiniteTimeSpan" /> for none.</summary>
  public TimeSpan PingInterval { get; init; } = TimeSpan.FromSeconds(2);

  /// <summary>Number that the server gave, or null while the client is out.</summary>
  public int? Player { get; private set; }

  /// <summary>Value of the counter, or null while the client is out.</summary>
  public int? Value { get; private set; }

  /// <summary>Time of the last question and its answer, or null before the first one of a connection.</summary>
  public TimeSpan? Latency { get; private set; }

  /// <summary>Why the server does not want this client, or null. There are no more attempts after it.</summary>
  public string? Refusal { get; private set; }

  /// <summary>Why the last connection ended, or None before the first end.</summary>
  public DisconnectReason LastReason { get; private set; }

  /// <summary>Closes the connection and stops trying.</summary>
  public void Dispose()
    => _network.Dispose();

  /// <summary>Handles what arrived and asks for a ping when it is time.</summary>
  /// <param name="seconds">Time since the previous call.</param>
  public void Update(double seconds) {
    while (_network.TryRead(out var item))
      switch (item.Kind) {
        case NetworkEventKind.Connected:
          item.Connection.Send(new Hello(Version));
          break;
        case NetworkEventKind.Message:
          Handle(item.Connection, item.Message!);
          break;
        case NetworkEventKind.Disconnected:
          Leave(item.Connection);
          break;
      }

    _sincePing += seconds;
    if (_connection is null ||
        PingInterval == Timeout.InfiniteTimeSpan ||
        _sincePing < PingInterval.TotalSeconds) { return; }

    _sincePing = 0;
    _connection.Send(new Ping(Stopwatch.GetTimestamp()));
  }

  /// <summary>Asks for a change. It appears in <see cref="Value" /> only if the server agrees.</summary>
  /// <returns>False when there is no one to ask.</returns>
  public bool Add(int amount) {
    if (_connection is null) { return false; }

    _connection.Send(new Add(amount));
    return true;
  }

  private void Handle(Connection connection, IMessage message) {
    switch (message) {
      case Welcome welcome:
        (_connection, Player, Value) = (connection, welcome.Player, welcome.Value);
        write($"Joined as player {Player}. The counter is {Value}.");
        break;
      case CounterChanged changed:
        Value = changed.Value;
        write($"The counter is {Value}.");
        break;
      case Pong pong:
        Latency = Stopwatch.GetElapsedTime(pong.Timestamp);
        break;
      case Goodbye goodbye:
        Refusal = goodbye.Explanation;
        write(Refusal);
        // Another attempt would have the same answer.
        _network.Dispose();
        break;
      default:
        connection.Close(DisconnectReason.InvalidData);
        break;
    }
  }

  private void Leave(Connection connection) {
    LastReason = connection.Reason;
    (_connection, Player, Value, Latency) = (null, null, null, null);
    if (Refusal is null) { write($"The connection ended: {LastReason}. Trying again."); }
  }
}
