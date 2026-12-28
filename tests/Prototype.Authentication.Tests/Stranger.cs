// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Prototype.Authentication.Messages;
using Sylphie.Network;

namespace Prototype.Authentication.Tests;

/// <summary>A client without rules of its own, to send what a real one would not.</summary>
internal sealed class Stranger(Loopback loopback) : IDisposable {
  private readonly Queue<IMessage> _received = [];
  private Connection? _connection;
  private NetworkClient? _network;

  private bool IsClosed { get; set; }

  public void Dispose()
    => _network?.Dispose();

  public void Open() {
    var options = new NetworkOptions { RetryDelay = TimeSpan.FromHours(1) };
    _network = new NetworkClient(loopback.Address, AuthenticationProtocol.CreateCatalog(), options);
    loopback.Until(() => Read() && _connection is not null);
  }

  public void Send(IMessage message)
    => _connection!.Send(message);

  /// <summary>Waits for the next message.</summary>
  public T Receive<T>() where T : IMessage {
    loopback.Until(() => Read() && _received.Count > 0);
    return Assert.IsType<T>(_received.Dequeue());
  }

  /// <summary>Signs in and returns the ticket.</summary>
  public string SignIn(string name) {
    Send(new Login(AuthenticationProtocol.VERSION, name, Loopback.PASSWORD));
    return Receive<Accepted>().Ticket;
  }

  public void UntilClosed()
    => loopback.Until(() => Read() && IsClosed);

  private bool Read() {
    while (_network!.TryRead(out var item))
      switch (item.Kind) {
        case NetworkEventKind.Connected:
          _connection = item.Connection;
          break;
        case NetworkEventKind.Message:
          _received.Enqueue(item.Message!);
          break;
        default:
          IsClosed = true;
          break;
      }

    return true;
  }
}
