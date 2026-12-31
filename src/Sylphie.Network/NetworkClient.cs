// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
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
  private volatile Connection? _connection;
  private volatile ConnectionFailure _failure;
  private volatile bool _isConnecting = true;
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

  /// <summary>What the client is doing now.</summary>
  public ClientState State {
    get
    {
      // The connection is there before this changes, so the order of the two readings matters.
      var isConnecting = _isConnecting;
      if (_connection is { Reason: DisconnectReason.None }) { return ClientState.Connected; }

      return isConnecting ? ClientState.Connecting : ClientState.Waiting;
    }
  }

  /// <summary>Why the last attempt to connect failed, or None since one that succeeded.</summary>
  public ConnectionFailure LastFailure => _failure;

  /// <summary>Time that the last ping took to go and come back, or null while no answer came in this connection.</summary>
  public TimeSpan? Latency => _connection?.Latency;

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

  /// <summary>Tells what an attempt that ended in an error means to who plays.</summary>
  internal static ConnectionFailure Classify(Exception error)
    => error switch {
      OperationCanceledException => ConnectionFailure.Unreachable,
      WebSocketException { InnerException: HttpRequestException request } => request.HttpRequestError switch {
        HttpRequestError.NameResolutionError or HttpRequestError.ConnectionError => ConnectionFailure.Unreachable,
        HttpRequestError.SecureConnectionError => ConnectionFailure.Untrusted,
        var _ => ConnectionFailure.Refused
      },
      var _ => ConnectionFailure.Refused
    };

  private async Task RunAsync() {
    using var handler = new SocketsHttpHandler();
    handler.AllowAutoRedirect = false;
    handler.UseCookies = false;
    handler.ConnectCallback = static async (context, token)
      => new NetworkStream(await AddressRace.ConnectAsync(context.DnsEndPoint, token).ConfigureAwait(false), true);
    using var http = new HttpMessageInvoker(handler, false);
    try {
      for (var id = 1;; id++) {
        _isConnecting = true;
        var socket = await ConnectAsync(http).ConfigureAwait(false);
        var connection = socket is null ? null : new Connection(id, socket, _catalog, _options, true);
        _connection = connection;
        _isConnecting = false;
        if (connection is not null) {
          await connection.RunAsync(_events.Writer, _stop.Token).ConfigureAwait(false);
        }

        await Task.Delay(_options.RetryDelay, _options.Time, _stop.Token).ConfigureAwait(false);
      }
    }
    catch (OperationCanceledException) {
      // Disposed.
    }
  }

  private async Task<WebSocket?> ConnectAsync(HttpMessageInvoker http) {
    using var limit = new CancellationTokenSource(_options.ConnectTimeout, _options.Time);
    using var deadline = CancellationTokenSource.CreateLinkedTokenSource(_stop.Token, limit.Token);
    var socket = new ClientWebSocket();
    try {
      await socket.ConnectAsync(_server, http, deadline.Token).ConfigureAwait(false);
      _failure = ConnectionFailure.None;
      return socket;
    }
    catch (Exception error) when (error is WebSocketException or OperationCanceledException) {
      socket.Dispose();
      _failure = Classify(error);
      return null;
    }
  }
}
