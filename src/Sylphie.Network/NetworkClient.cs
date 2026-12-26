// Copyright (c) Bruno Sales <me@baliestri.dev>. All rights reserved.
// See the LICENSE file in the repository root for full license text.

using System.Net.Sockets;
using System.Threading.Channels;

namespace Sylphie.Network;

/// <summary>Keeps one connection to a server, connecting again whenever it is lost.</summary>
public sealed class NetworkClient : IDisposable {
  private readonly MessageCatalog _catalog;
  private readonly Channel<NetworkEvent> _events;
  private readonly string _host;
  private readonly NetworkOptions _options;
  private readonly int _port;
  private readonly Task _running;
  private readonly CancellationTokenSource _stop = new();
  private bool _isDisposed;

  /// <summary>Starts connecting in the background.</summary>
  public NetworkClient(string host, int port, MessageCatalog catalog, NetworkOptions options) {
    ArgumentException.ThrowIfNullOrWhiteSpace(host);
    ArgumentNullException.ThrowIfNull(catalog);
    ArgumentNullException.ThrowIfNull(options);
    _host = host;
    _port = port;
    _catalog = catalog;
    _options = options;
    _events = Channel.CreateBounded<NetworkEvent>(options.EventLimit);
    _running = RunAsync();
  }

  /// <summary>Closes the connection and stops trying to connect.</summary>
  public void Dispose() {
    if (_isDisposed) { return; }

    _isDisposed = true;
    _stop.Cancel();
    _running.GetAwaiter().GetResult();
    _stop.Dispose();
  }

  /// <summary>Takes the next event, if there is one.</summary>
  public bool TryRead(out NetworkEvent item)
    => _events.Reader.TryRead(out item);

  private async Task RunAsync() {
    try {
      for (var id = 1;; id++) {
        if (await ConnectAsync().ConfigureAwait(false) is { } socket) {
          await new Connection(id, socket, _catalog, _options).RunAsync(_events.Writer, _stop.Token)
            .ConfigureAwait(false);
        }

        await Task.Delay(_options.RetryDelay, _stop.Token).ConfigureAwait(false);
      }
    }
    catch (OperationCanceledException) {
      // Disposed.
    }
  }

  private async Task<Socket?> ConnectAsync() {
    var socket = new Socket(SocketType.Stream, ProtocolType.Tcp);
    try {
      await socket.ConnectAsync(_host, _port, _stop.Token).ConfigureAwait(false);
      return socket;
    }
    catch (SocketException) {
      socket.Dispose();
      return null;
    }
    catch {
      socket.Dispose();
      throw;
    }
  }
}
