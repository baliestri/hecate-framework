// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Net;
using System.Net.Sockets;
using System.Net.WebSockets;
using Sylphie.Network;

namespace Sylphie.Tests.Network;

public sealed class PingTests {
  private readonly static MessageCatalog _catalog = new MessageCatalog().Register<Note>(7);
  private readonly static IPEndPoint _anyPort = new(IPAddress.Loopback, 0);

  private readonly static NetworkOptions _options = new() {
    PingInterval = TimeSpan.FromMilliseconds(50), RetryDelay = TimeSpan.FromMinutes(1)
  };

  // A ping is the type 0 and 8 bytes that only who sent them understands.
  private readonly static byte[] _ping = [0, 1, 2, 3, 4, 5, 6, 7, 8];

  private static CancellationToken Token => TestContext.Current.CancellationToken;

  [Fact]
  public async Task MeasuresWithoutTheGameOfEitherSide() {
    // Nobody reads the events of the server, as when a game is busy.
    using var server = new NetworkServer(_anyPort, _catalog, _options);
    using var client = Connect(server, _options);
    Assert.Null(client.Latency);
    await UntilAsync(() => client.Latency is not null);
    Assert.InRange(client.Latency!.Value, TimeSpan.FromTicks(1), TimeSpan.FromSeconds(5));
    await Task.Delay(TimeSpan.FromMilliseconds(200), Token);
    Assert.Equal([NetworkEventKind.Connected], Drain(server.TryRead));
    Assert.Equal([NetworkEventKind.Connected], Drain(client.TryRead));
  }

  [Fact]
  public async Task TheFirstPingDoesNotWait() {
    using var server = new NetworkServer(_anyPort, _catalog, _options);
    using var client = Connect(server, _options with { PingInterval = TimeSpan.FromMinutes(1) });
    await UntilAsync(() => client.Latency is not null);
  }

  [Fact]
  public async Task NothingIsMeasuredWhenThePingIsOff() {
    using var server = new NetworkServer(_anyPort, _catalog, _options);
    using var client = Connect(server, _options with { PingInterval = Timeout.InfiniteTimeSpan });
    await UntilAsync(() => client.State == ClientState.Connected);
    await Task.Delay(TimeSpan.FromMilliseconds(200), Token);
    Assert.Null(client.Latency);
  }

  [Fact]
  public async Task TheLatencyEndsWithTheConnection() {
    using var server = new NetworkServer(_anyPort, _catalog, _options);
    using var client = Connect(server, _options);
    var connection = await ReadConnectionAsync(server.TryRead);
    await UntilAsync(() => client.Latency is not null);
    connection.Close();
    await UntilAsync(() => client.State != ClientState.Connected);
    Assert.Null(client.Latency);
  }

  [Fact]
  public async Task TheLatencyIsTheTimeOfTheAnswer() {
    var time = new ManualTime();
    using var listener = new TcpListener(_anyPort);
    listener.Start();
    using var client = new NetworkClient(new Uri($"ws://{listener.LocalEndpoint}"), _catalog,
      _options with { PingInterval = TimeSpan.FromMinutes(1), Time = time });
    using var peer = await AcceptAsync(listener);
    var ping = await ReceiveAsync(peer);
    Assert.Equal((0, _ping.Length), (ping[0], ping.Length));
    time.Advance(TimeSpan.FromMilliseconds(300));
    await SendAsync(peer, ping);
    await UntilAsync(() => client.Latency is not null);
    Assert.Equal(TimeSpan.FromMilliseconds(300), client.Latency);
  }

  [Theory]
  [InlineData(new byte[] { 0, 0, 0, 0, 0, 0, 0, 0, 0x80 })]
  [InlineData(new byte[] { 0, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0x7F })]
  public async Task AnAnswerToNoPingIsInvalid(byte[] answer) {
    using var listener = new TcpListener(_anyPort);
    listener.Start();
    using var client = new NetworkClient(new Uri($"ws://{listener.LocalEndpoint}"), _catalog, _options);
    using var peer = await AcceptAsync(listener);
    await SendAsync(peer, answer);
    Assert.Equal(DisconnectReason.InvalidData, await ReadReasonAsync(client.TryRead));
    Assert.Null(client.Latency);
  }

  [Fact]
  public async Task AServerReturnsTheSameBytes() {
    using var server = new NetworkServer(_anyPort, _catalog, _options);
    using var peer = await OpenAsync(server);
    await SendAsync(peer, _ping);
    Assert.Equal(_ping, await ReceiveAsync(peer));
  }

  [Theory]
  [InlineData(new byte[] { 0 })]
  [InlineData(new byte[] { 0, 1, 2, 3, 4, 5, 6, 7 })]
  [InlineData(new byte[] { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9 })]
  public async Task APingOfAnotherSizeIsInvalid(byte[] ping) {
    using var server = new NetworkServer(_anyPort, _catalog, _options);
    using var peer = await OpenAsync(server);
    await SendAsync(peer, ping);
    Assert.Equal(DisconnectReason.InvalidData, await ReadReasonAsync(server.TryRead));
  }

  [Fact]
  public async Task PingsKeepBothSidesOfAQuietConnection() {
    // With the time of the computer, a pause of this process would be a silence of both sides, which ends connections.
    var time = new ManualTime();
    var options = _options with { IdleTimeout = TimeSpan.FromMilliseconds(400), Time = time };
    using var server = new NetworkServer(_anyPort, _catalog, options);
    using var client = Connect(server, options);
    (await ReadConnectionAsync(client.TryRead)).Send(new Note(1, "hello"));
    await ReadConnectionAsync(server.TryRead);
    NetworkEvent message = default;
    await UntilAsync(() => server.TryRead(out message));
    Assert.Equal(NetworkEventKind.Message, message.Kind);
    await UntilAsync(() => time.CountDueIn(options.IdleTimeout) == 2);
    for (var passed = TimeSpan.Zero; passed < options.IdleTimeout * 3; passed += options.PingInterval) {
      time.Advance(options.PingInterval);
      // The ping and its answer start the deadlines of both sides again.
      await UntilAsync(() => time.CountDueIn(options.IdleTimeout) == 2);
    }

    Assert.Empty(Drain(server.TryRead));
    Assert.Empty(Drain(client.TryRead));
    Assert.Equal(ClientState.Connected, client.State);
  }

  [Fact]
  public async Task PingsAloneDoNotKeepAPlaceInAServer() {
    var time = new ManualTime();
    var options = _options with { IdleTimeout = TimeSpan.FromMilliseconds(400), Time = time };
    using var server = new NetworkServer(_anyPort, _catalog, options);
    using var client = Connect(server, options);
    var connection = await ReadConnectionAsync(server.TryRead);
    await UntilAsync(() => time.CountDueIn(options.IdleTimeout) == 2);
    for (var passed = options.PingInterval; passed < options.IdleTimeout; passed += options.PingInterval) {
      time.Advance(options.PingInterval);
      // The answer starts the deadline of the client again, and the ping does not start the one of the server.
      await UntilAsync(() => time.CountDueIn(options.IdleTimeout) == 1);
    }

    Assert.Equal(DisconnectReason.None, connection.Reason);
    time.Advance(options.PingInterval);
    Assert.Equal(DisconnectReason.TimedOut, connection.Reason);
  }

  [Fact]
  public async Task PingsDoNotHoldAConnectionThatIsFinishing() {
    var time = new ManualTime();
    var options = _options with { IdleTimeout = TimeSpan.FromMilliseconds(400), Time = time };
    using var server = new NetworkServer(_anyPort, _catalog, options);
    using var peer = await OpenAsync(server);
    var connection = await ReadConnectionAsync(server.TryRead);
    await SendAsync(peer, _catalog.Encode(new Note(1, "hello")));
    await ReadConnectionAsync(server.TryRead);
    connection.Finish();
    for (var count = 0; count < 4; count++) {
      Assert.Equal(DisconnectReason.None, connection.Reason);
      await SendAsync(peer, _ping);
      // Nothing tells that the ping arrived. If it is late, the test only sees less than it could.
      await Task.Delay(20, Token);
      time.Advance(options.IdleTimeout / 4);
    }

    Assert.Equal(DisconnectReason.TimedOut, connection.Reason);
  }

  [Fact]
  public async Task APingAfterTheEndDoesNothing() {
    using var server = new NetworkServer(_anyPort, _catalog, _options);
    using var peer = await OpenAsync(server);
    var connection = await ReadConnectionAsync(server.TryRead);
    connection.Finish();
    await SendAsync(peer, _ping);
    using var limit = CancellationTokenSource.CreateLinkedTokenSource(Token);
    limit.CancelAfter(TimeSpan.FromSeconds(10));
    var end = await peer.ReceiveAsync(new byte[16].AsMemory(), limit.Token);
    Assert.Equal(WebSocketMessageType.Close, end.MessageType);
    Assert.Equal(DisconnectReason.None, connection.Reason);
  }

  private static NetworkClient Connect(NetworkServer server, NetworkOptions options)
    => new(new Uri($"ws://{server.EndPoint}"), _catalog, options);

  /// <summary>Connects something that is not a <see cref="NetworkClient" />, to send whatever it wants.</summary>
  private static async Task<ClientWebSocket> OpenAsync(NetworkServer server) {
    var peer = new ClientWebSocket();
    await peer.ConnectAsync(new Uri($"ws://{server.EndPoint}"), Token).ConfigureAwait(false);
    return peer;
  }

  /// <summary>Accepts a client without being a <see cref="NetworkServer" />, to answer whatever it wants.</summary>
  private static async Task<WebSocket> AcceptAsync(TcpListener listener) {
    var socket = await listener.AcceptSocketAsync(Token).ConfigureAwait(false);
    return (await WebSocketHandshake.AcceptAsync(socket, false, Token).ConfigureAwait(false))!;
  }

  private static Task SendAsync(WebSocket peer, byte[] data)
    => peer.SendAsync(data, WebSocketMessageType.Binary, true, Token);

  private static async Task<byte[]> ReceiveAsync(WebSocket peer) {
    using var limit = CancellationTokenSource.CreateLinkedTokenSource(Token);
    limit.CancelAfter(TimeSpan.FromSeconds(10));
    var buffer = new byte[64];
    var received = await peer.ReceiveAsync(buffer.AsMemory(), limit.Token).ConfigureAwait(false);
    return buffer[..received.Count];
  }

  private static async Task<Connection> ReadConnectionAsync(TryRead read) {
    NetworkEvent item = default;
    await UntilAsync(() => read(out item)).ConfigureAwait(false);
    return item.Connection;
  }

  /// <summary>Reads events until the connection ends, and tells why it did.</summary>
  private static async Task<DisconnectReason> ReadReasonAsync(TryRead read) {
    NetworkEvent item = default;
    await UntilAsync(() => read(out item) && item.Kind == NetworkEventKind.Disconnected).ConfigureAwait(false);
    return item.Connection.Reason;
  }

  private static List<NetworkEventKind> Drain(TryRead read) {
    var kinds = new List<NetworkEventKind>();
    while (read(out var item)) kinds.Add(item.Kind);

    return kinds;
  }

  private static async Task UntilAsync(Func<bool> condition) {
    using var limit = CancellationTokenSource.CreateLinkedTokenSource(Token);
    limit.CancelAfter(TimeSpan.FromSeconds(10));
    while (!condition()) await Task.Delay(1, limit.Token).ConfigureAwait(false);
  }

  private delegate bool TryRead(out NetworkEvent item);
}
