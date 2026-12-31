// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Net.WebSockets;
using Sylphie.Network;

namespace Sylphie.Tests.Network;

public sealed class NetworkTests {
  private readonly static MessageCatalog _catalog = new MessageCatalog().Register<Note>(7);
  private readonly static IPEndPoint _anyPort = new(IPAddress.Loopback, 0);

  private readonly static NetworkOptions _options = new() { RetryDelay = TimeSpan.FromMilliseconds(20) };

  [Fact]
  public async Task MessagesArriveInOrderOnBothSides() {
    using var server = new NetworkServer(_anyPort, _catalog, _options);
    using var client = new NetworkClient(GetUri(server), _catalog, _options);
    var toServer = await WaitAsync(client.TryRead, NetworkEventKind.Connected);
    var toClient = await WaitAsync(server.TryRead, NetworkEventKind.Connected);
    for (var number = 0; number < 100; number++) {
      toServer.Connection.Send(new Note(number, "client"));
      toClient.Connection.Send(new Note(number, "server"));
    }

    for (var number = 0; number < 100; number++) {
      Assert.Equal(new Note(number, "client"), (await WaitAsync(server.TryRead, NetworkEventKind.Message)).Message);
      Assert.Equal(new Note(number, "server"), (await WaitAsync(client.TryRead, NetworkEventKind.Message)).Message);
    }
  }

  [Fact]
  public async Task FinishDeliversWhatWasQueued() {
    using var server = new NetworkServer(_anyPort, _catalog, _options);
    using var client = new NetworkClient(GetUri(server), _catalog, _options);
    var accepted = await WaitAsync(server.TryRead, NetworkEventKind.Connected);
    accepted.Connection.Send(new Note(1, "bye"));
    accepted.Connection.Finish();
    Assert.Equal(new Note(1, "bye"), (await WaitAsync(client.TryRead, NetworkEventKind.Message)).Message);
    var ended = await WaitAsync(server.TryRead, NetworkEventKind.Disconnected);
    Assert.Equal(DisconnectReason.Closed, ended.Connection.Reason);
  }

  [Fact]
  public async Task ClientConnectsAgainAfterTheServerRestarts() {
    var server = new NetworkServer(_anyPort, _catalog, _options);
    var endPoint = server.EndPoint;
    using var client = new NetworkClient(GetUri(server), _catalog, _options);
    var first = await WaitAsync(client.TryRead, NetworkEventKind.Connected);
    await WaitAsync(server.TryRead, NetworkEventKind.Connected);
    server.Dispose();
    await WaitAsync(client.TryRead, NetworkEventKind.Disconnected);
    using var restarted = new NetworkServer(endPoint, _catalog, _options);
    var second = await WaitAsync(client.TryRead, NetworkEventKind.Connected);
    Assert.NotEqual(first.Connection.Id, second.Connection.Id);
  }

  [Theory]
  [InlineData(new byte[] { }, WebSocketMessageType.Binary)]
  [InlineData(new byte[] { 99 }, WebSocketMessageType.Binary)]
  [InlineData(new byte[] { 7, 1, 0, 0, 0, 1, 0, (byte)'a' }, WebSocketMessageType.Text)]
  public async Task InvalidDataClosesOnlyThatConnection(byte[] data, WebSocketMessageType type) {
    using var server = new NetworkServer(_anyPort, _catalog, _options);
    using var good = new NetworkClient(GetUri(server), _catalog, _options);
    var goodSide = await WaitAsync(good.TryRead, NetworkEventKind.Connected);
    using var bad = await OpenAsync(server);
    await bad.SendAsync(data, type, true, TestContext.Current.CancellationToken);
    var ended = await WaitAsync(server.TryRead, NetworkEventKind.Disconnected);
    Assert.Equal(DisconnectReason.InvalidData, ended.Connection.Reason);
    goodSide.Connection.Send(new Note(1, "still here"));
    Assert.Equal(new Note(1, "still here"), (await WaitAsync(server.TryRead, NetworkEventKind.Message)).Message);
  }

  [Fact]
  public async Task AMessageMayArriveInParts() {
    using var server = new NetworkServer(_anyPort, _catalog, _options);
    using var peer = await OpenAsync(server);
    var note = new Note(1, "in three parts");
    var frame = _catalog.Encode(note);
    await SendAsync(peer, frame[..1], false);
    await SendAsync(peer, frame[1..9], false);
    await SendAsync(peer, frame[9..], true);
    Assert.Equal(note, (await WaitAsync(server.TryRead, NetworkEventKind.Message)).Message);
  }

  [Theory]
  [InlineData(true)]
  [InlineData(false)]
  public async Task TheLimitOfAMessageIsForAllOfItsParts(bool isInParts) {
    using var server = new NetworkServer(_anyPort, _catalog, _options with { MaximumFrame = 107 });
    using var peer = await OpenAsync(server);
    var largest = new Note(1, new string('x', 100));
    await SendAsync(peer, _catalog.Encode(largest), true);
    Assert.Equal(largest, (await WaitAsync(server.TryRead, NetworkEventKind.Message)).Message);
    var frame = _catalog.Encode(new Note(2, new string('x', 101)));
    if (isInParts) {
      // It never says that the message is complete.
      await SendAsync(peer, frame[..60], false);
      await SendAsync(peer, frame[60..], false);
    }
    else { await SendAsync(peer, frame, true); }

    var ended = await WaitAsync(server.TryRead, NetworkEventKind.Disconnected);
    Assert.Equal(DisconnectReason.InvalidData, ended.Connection.Reason);
  }

  [Fact]
  public async Task SilentPeersTimeOut() {
    var options = _options with { IdleTimeout = TimeSpan.FromMilliseconds(100) };
    using var server = new NetworkServer(_anyPort, _catalog, options);
    using var silent = await OpenAsync(server);
    var ended = await WaitAsync(server.TryRead, NetworkEventKind.Disconnected);
    Assert.Equal(DisconnectReason.TimedOut, ended.Connection.Reason);
  }

  [Fact]
  public async Task FinishDoesNotWaitForeverForThePeer() {
    using var server = new NetworkServer(_anyPort, _catalog,
      _options with { IdleTimeout = TimeSpan.FromMilliseconds(200) });
    using var peer = await OpenAsync(server);
    var accepted = await WaitAsync(server.TryRead, NetworkEventKind.Connected);
    accepted.Connection.Finish();
    var ended = await WaitAsync(server.TryRead, NetworkEventKind.Disconnected);
    Assert.Equal(DisconnectReason.TimedOut, ended.Connection.Reason);
  }

  [Fact]
  public async Task NothingArrivesAfterFinish() {
    using var server = new NetworkServer(_anyPort, _catalog, _options);
    using var peer = await OpenAsync(server);
    var accepted = await WaitAsync(server.TryRead, NetworkEventKind.Connected);
    accepted.Connection.Finish();
    await SendAsync(peer, _catalog.Encode(new Note(1, "too late")), true);
    await peer.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, null, TestContext.Current.CancellationToken);
    Assert.Equal(NetworkEventKind.Disconnected, (await NextAsync(server.TryRead)).Kind);
  }

  [Fact]
  public async Task PeersThatDoNotReadAreDisconnected() {
    using var server = new NetworkServer(_anyPort, _catalog, _options with { OutgoingLimit = 4 });
    using var slow = await OpenAsync(server);
    var accepted = await WaitAsync(server.TryRead, NetworkEventKind.Connected);
    var note = new Note(1, new string('x', 16_000));
    for (var count = 0; count < 10_000 && accepted.Connection.Reason == DisconnectReason.None; count++)
      accepted.Connection.Send(note);

    Assert.Equal(DisconnectReason.SlowPeer, accepted.Connection.Reason);
    await WaitAsync(server.TryRead, NetworkEventKind.Disconnected);
  }

  [Theory]
  [InlineData("http://127.0.0.1:7777")]
  [InlineData("127.0.0.1:7777")]
  [InlineData("/play")]
  public void AClientOnlyConnectsToAWebSocket(string address)
    => Assert.Throws<ArgumentException>(() =>
      new NetworkClient(new Uri(address, UriKind.RelativeOrAbsolute), _catalog, _options));

  [Fact]
  public async Task AClientGivesUpOnAServerThatDoesNotAnswer() {
    var time = new ManualTime();
    var options = _options with { RetryDelay = TimeSpan.Zero, Time = time };
    using var mute = new TcpListener(_anyPort);
    mute.Start();
    using var client = new NetworkClient(new Uri($"ws://{mute.LocalEndpoint}"), _catalog, options);
    using var limit = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
    limit.CancelAfter(TimeSpan.FromSeconds(10));
    using var first = await mute.AcceptSocketAsync(limit.Token);
    // Without a request, the connection would not end with the attempt, and the next one would use it.
    Assert.NotEqual(0, await first.ReceiveAsync(new byte[4096], limit.Token));
    Assert.Equal(1, time.CountDueIn(options.ConnectTimeout));
    time.Advance(options.ConnectTimeout);
    using var second = await mute.AcceptSocketAsync(limit.Token);
    Assert.False(client.TryRead(out var _));
  }

  [Fact]
  public async Task AClientStopsWhileItConnects() {
    using var mute = new TcpListener(_anyPort);
    mute.Start();
    var client = new NetworkClient(new Uri($"ws://{mute.LocalEndpoint}"), _catalog, _options);
    using var accepted = await mute.AcceptSocketAsync(TestContext.Current.CancellationToken);
    var start = Stopwatch.GetTimestamp();
    client.Dispose();
    Assert.InRange(Stopwatch.GetElapsedTime(start), TimeSpan.Zero, TimeSpan.FromSeconds(5));
  }

  [Fact]
  public async Task AMessageThatIsTooLargeIsNotSent() {
    // The number of the type, the number of the note, and the size of the text take 7 bytes.
    var options = _options with { MaximumFrame = 107 };
    using var server = new NetworkServer(_anyPort, _catalog, options);
    using var client = new NetworkClient(GetUri(server), _catalog, options);
    var toServer = await WaitAsync(client.TryRead, NetworkEventKind.Connected);
    Assert.Throws<ArgumentException>(() => toServer.Connection.Send(new Note(1, new string('x', 101))));
    var largest = new Note(2, new string('x', 100));
    toServer.Connection.Send(largest);
    Assert.Equal(largest, (await WaitAsync(server.TryRead, NetworkEventKind.Message)).Message);
  }

  private static Uri GetUri(NetworkServer server)
    => new($"ws://{server.EndPoint}");

  /// <summary>Connects something that is not a <see cref="NetworkClient" />, to send whatever it wants.</summary>
  private static async Task<ClientWebSocket> OpenAsync(NetworkServer server) {
    var peer = new ClientWebSocket();
    await peer.ConnectAsync(GetUri(server), TestContext.Current.CancellationToken).ConfigureAwait(false);
    return peer;
  }

  private static Task SendAsync(ClientWebSocket peer, byte[] part, bool isLast)
    => peer.SendAsync(part, WebSocketMessageType.Binary, isLast, TestContext.Current.CancellationToken);

  /// <summary>Reads events until one of the given kind arrives.</summary>
  private static async Task<NetworkEvent> WaitAsync(TryRead read, NetworkEventKind kind) {
    while (true) {
      var item = await NextAsync(read).ConfigureAwait(false);
      if (item.Kind == kind) { return item; }
    }
  }

  private static async Task<NetworkEvent> NextAsync(TryRead read) {
    using var limit = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
    limit.CancelAfter(TimeSpan.FromSeconds(10));
    NetworkEvent item;
    while (!read(out item)) await Task.Delay(5, limit.Token).ConfigureAwait(false);

    return item;
  }

  private delegate bool TryRead(out NetworkEvent item);
}
