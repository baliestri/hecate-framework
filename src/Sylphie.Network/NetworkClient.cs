// Copyright (c) Bruno Sales <me@baliestri.dev>. All rights reserved.
// See the LICENSE file in the repository root for full license text.

using System.Net.Sockets;
using System.Net.WebSockets;
using System.Threading.Channels;

namespace Sylphie.Network;

/// <summary>Keeps one connection to a server, connecting again whenever it is lost.</summary>
public sealed class NetworkClient : IDisposable {
  private readonly MessageCatalog _catalog;
  private readonly Channel<NetworkEvent> _events;
  private readonly NetworkOptions _options;
  private readonly Task _running;
  private readonly Uri _server;
  private readonly CancellationTokenSource _stop = new();
  private bool _isDisposed;

  /// <summary>Starts connecting in the background.</summary>
  /// <param name="server">Address that starts with <c>wss://</c>, which is encrypted, or <c>ws://</c>, which is not.</param>
  /// <param name="catalog">Messages of the protocol.</param>
  /// <param name="options">Limits of the connection.</param>
  /// <exception cref="ArgumentException">The address is not complete, or starts with something else.</exception>
  public NetworkClient(Uri server, MessageCatalog catalog, NetworkOptions options) {
    ArgumentNullException.ThrowIfNull(server);
    ArgumentNullException.ThrowIfNull(catalog);
    ArgumentNullException.ThrowIfNull(options);
    if (!server.IsAbsoluteUri ||
        !string.Equals(server.Scheme, Uri.UriSchemeWs, StringComparison.Ordinal) &&
        !string.Equals(server.Scheme, Uri.UriSchemeWss, StringComparison.Ordinal)) {
      throw new ArgumentException($"{server} does not start with ws:// or wss://.", nameof(server));
    }

    _server = server;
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
    using var handler = new SocketsHttpHandler();
    handler.AllowAutoRedirect = false;
    handler.UseCookies = false;
    handler.ConnectCallback = static async (context, token)
      => new NetworkStream(await AddressRace.ConnectAsync(context.DnsEndPoint, token).ConfigureAwait(false), true);
    using var http = new HttpMessageInvoker(handler, false);
    try {
      for (var id = 1;; id++) {
        if (await ConnectAsync(http).ConfigureAwait(false) is { } socket) {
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

  private async Task<WebSocket?> ConnectAsync(HttpMessageInvoker http) {
    using var limit = CancellationTokenSource.CreateLinkedTokenSource(_stop.Token);
    limit.CancelAfter(_options.ConnectTimeout);
    var socket = new ClientWebSocket();
    try {
      await socket.ConnectAsync(_server, http, limit.Token).ConfigureAwait(false);
      return socket;
    }
    catch (Exception error) when (error is WebSocketException or OperationCanceledException) {
      socket.Dispose();
      return null;
    }
  }
}
