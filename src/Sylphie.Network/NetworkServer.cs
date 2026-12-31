// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Net.WebSockets;
using System.Threading.Channels;

namespace Sylphie.Network;

/// <summary>Accepts connections in the background and delivers their events to a single reader.</summary>
/// <remarks>It has no encryption of its own. On the internet, something in front of it must provide it.</remarks>
public sealed class NetworkServer : IDisposable {
  /// <summary>Connections beyond the limit that may still ask, only to learn that there is no place.</summary>
  private const int MAXIMUM_REFUSALS = 16;

  private readonly Task _accepting;
  private readonly MessageCatalog _catalog;
  private readonly ConcurrentDictionary<int, Task> _connections = new();
  private readonly Channel<NetworkEvent> _events;
  private readonly TcpListener _listener;
  private readonly NetworkOptions _options;
  private readonly CancellationTokenSource _stop = new();
  private bool _isDisposed;
  private int _places;
  private int _refusals;

  /// <summary>Starts listening. Port zero uses any free port.</summary>
  /// <exception cref="SocketException">The address is in use or is not of this computer.</exception>
  public NetworkServer(IPEndPoint endPoint, MessageCatalog catalog, NetworkOptions options) {
    ArgumentNullException.ThrowIfNull(endPoint);
    ArgumentNullException.ThrowIfNull(catalog);
    ArgumentNullException.ThrowIfNull(options);
    _catalog = catalog;
    _options = options;
    _events = Channel.CreateBounded<NetworkEvent>(options.EventLimit);
    _listener = new TcpListener(endPoint);
    _listener.Start();
    EndPoint = (IPEndPoint)_listener.LocalEndpoint;
    _accepting = AcceptAsync();
  }

  /// <summary>Address in use, with the real port when the requested one was zero.</summary>
  public IPEndPoint EndPoint { get; }

  /// <summary>Places that are taken, by connections and by who may still become one.</summary>
  internal int Places => Volatile.Read(ref _places);

  /// <summary>Stops listening and closes every connection.</summary>
  public void Dispose() {
    if (_isDisposed) { return; }

    _isDisposed = true;
    _stop.Cancel();
    _listener.Dispose();
    _accepting.GetAwaiter().GetResult();
    Task.WhenAll(_connections.Values).GetAwaiter().GetResult();
    _stop.Dispose();
  }

  /// <summary>Takes the next event, if there is one.</summary>
  public bool TryRead(out NetworkEvent item)
    => _events.Reader.TryRead(out item);

  private async Task AcceptAsync() {
    for (var id = 1; !_stop.IsCancellationRequested; id++)
      try {
        var socket = await _listener.AcceptSocketAsync(_stop.Token).ConfigureAwait(false);
        // Only this loop takes places, so there cannot be fewer than it sees.
        var isFull = Places >= _options.MaximumConnections;
        if (isFull && Volatile.Read(ref _refusals) >= MAXIMUM_REFUSALS) {
          socket.Dispose();
          continue;
        }

        _connections[id] = ServeAsync(id, socket, isFull);
      }
      catch (SocketException) {
        // The peer gave up before being accepted. The pause avoids a busy loop if the listener itself is failing.
        await Task.Delay(100).ConfigureAwait(false);
      }
      catch (OperationCanceledException) { return; }
      // Dispose also closes the listener, which can happen between the condition of the loop and the call.
      catch (InvalidOperationException) when (_stop.IsCancellationRequested) { return; }
  }

  private async Task ServeAsync(int id, Socket socket, bool isFull) {
    Interlocked.Increment(ref isFull ? ref _refusals : ref _places);
    // Lets the caller store this task before the connection can end and remove it.
    await Task.Yield();
    if (await OpenAsync(socket, isFull).ConfigureAwait(false) is { } open) {
      await new Connection(id, open, _catalog, _options, false).RunAsync(_events.Writer, _stop.Token)
        .ConfigureAwait(false);
    }

    Interlocked.Decrement(ref isFull ? ref _refusals : ref _places);
    _connections.TryRemove(id, out var _);
  }

  private async Task<WebSocket?> OpenAsync(Socket socket, bool isFull) {
    using var limit = new CancellationTokenSource(_options.HandshakeTimeout, _options.Time);
    using var deadline = CancellationTokenSource.CreateLinkedTokenSource(_stop.Token, limit.Token);
    return await WebSocketHandshake.AcceptAsync(socket, isFull, deadline.Token).ConfigureAwait(false);
  }
}
