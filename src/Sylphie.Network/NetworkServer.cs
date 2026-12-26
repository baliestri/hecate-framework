// Copyright (c) Bruno Sales <me@baliestri.dev>. All rights reserved.
// See the LICENSE file in the repository root for full license text.

using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Threading.Channels;

namespace Sylphie.Network;

/// <summary>Accepts connections in the background and delivers their events to a single reader.</summary>
public sealed class NetworkServer : IDisposable {
  private readonly Task _accepting;
  private readonly MessageCatalog _catalog;
  private readonly ConcurrentDictionary<int, Task> _connections = new();
  private readonly Channel<NetworkEvent> _events;
  private readonly TcpListener _listener;
  private readonly NetworkOptions _options;
  private readonly CancellationTokenSource _stop = new();
  private bool _isDisposed;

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
        if (_connections.Count >= _options.MaximumConnections) {
          socket.Dispose();
          continue;
        }

        _connections[id] = ServeAsync(new Connection(id, socket, _catalog, _options));
      }
      catch (SocketException) {
        // The peer gave up before being accepted. The pause avoids a busy loop if the listener itself is failing.
        await Task.Delay(100).ConfigureAwait(false);
      }
      catch (OperationCanceledException) { return; }
  }

  private async Task ServeAsync(Connection connection) {
    // Lets the caller store this task before the connection can end and remove it.
    await Task.Yield();
    await connection.RunAsync(_events.Writer, _stop.Token).ConfigureAwait(false);
    _connections.TryRemove(connection.Id, out var _);
  }
}
