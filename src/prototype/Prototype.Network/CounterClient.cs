// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Prototype.Network.Messages;
using Sylphie.Network;

namespace Prototype.Network;

/// <summary>Shows what the server decides. It has no thread of its own.</summary>
/// <param name="server">Address of the server, such as <c>ws://127.0.0.1:47800</c>.</param>
/// <param name="options">Limits of the connection, and how long to wait before trying again.</param>
/// <param name="write">Receives what to tell the player.</param>
public sealed class CounterClient(Uri server, NetworkOptions options, Action<string> write) : IDisposable {
  private readonly NetworkClient _network = new(server, CounterProtocol.CreateCatalog(), options);
  private Connection? _connection;
  private ConnectionFailure _explained;

  /// <summary>Version that the client says to speak.</summary>
  public uint Version { get; init; } = CounterProtocol.VERSION;

  /// <summary>Number that the server gave, or null while the client is out.</summary>
  public int? Player { get; private set; }

  /// <summary>Value of the counter, or null while the client is out.</summary>
  public int? Value { get; private set; }

  /// <summary>Time that a ping takes to go and come back, or null before the first one of a connection.</summary>
  public TimeSpan? Latency => _network.Latency;

  /// <summary>Why the server does not want this client, or null. There are no more attempts after it.</summary>
  public string? Refusal { get; private set; }

  /// <summary>Why the last connection ended, or None before the first end.</summary>
  public DisconnectReason LastReason { get; private set; }

  /// <summary>What the client is doing now.</summary>
  public ClientState State => _network.State;

  /// <summary>Why the last attempt to connect failed, or None since one that succeeded.</summary>
  public ConnectionFailure LastFailure => _network.LastFailure;

  /// <summary>Closes the connection and stops trying.</summary>
  public void Dispose()
    => _network.Dispose();

  /// <summary>Handles what arrived, and tells why there is no connection.</summary>
  public void Update() {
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

    // Every attempt may fail for the same reason, which is told once.
    var failure = LastFailure;
    if (failure == _explained) { return; }

    _explained = failure;
    if (failure != ConnectionFailure.None) { write($"Could not connect: {failure}. Trying again."); }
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
    (_connection, Player, Value) = (null, null, null);
    if (Refusal is null) { write($"The connection ended: {LastReason}. Trying again."); }
  }
}
