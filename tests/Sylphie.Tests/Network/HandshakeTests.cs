// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Net;
using System.Net.Sockets;
using System.Net.WebSockets;
using System.Text;
using Sylphie.Network;

namespace Sylphie.Tests.Network;

/// <summary>What a server answers to who asks to connect.</summary>
public sealed class HandshakeTests {
  // The key and its answer are the example of RFC 6455.
  private const string KEY = "Sec-WebSocket-Key: dGhlIHNhbXBsZSBub25jZQ==\r\n";
  private const string ACCEPT = "Sec-WebSocket-Accept: s3pPLMBiTxaQ9kYGzzhZRbK+xOo=\r\n";
  private const string UPGRADE = "Connection: Upgrade\r\nUpgrade: websocket\r\n";
  private const string VERSION = "Sec-WebSocket-Version: 13\r\n";
  private const string START = "GET /play HTTP/1.1\r\nHost: example.org\r\n";
  private readonly static MessageCatalog _catalog = new MessageCatalog().Register<Note>(7);
  private readonly static NetworkOptions _options = new() { RetryDelay = TimeSpan.FromMilliseconds(20) };

  public static TheoryData<string> GoodRequests
    => [
      $"{START}{UPGRADE}{KEY}{VERSION}\r\n",
      // What proxies change: the case, the order, the spaces, and more than one value.
      $"{START}sec-websocket-version:13\r\nX-Forwarded-For: 10.0.0.1\r\nconnection: keep-alive, upgrade\r\n{KEY}UPGRADE:  WebSocket \r\n\r\n",
      $"{START}Connection: keep-alive\r\n{UPGRADE}{KEY}{VERSION}Sec-WebSocket-Extensions: permessage-deflate\r\n\r\n"
    ];

  public static TheoryData<int, string> BadRequests
    => new() {
      { 426, $"{START}\r\n" },
      { 426, "GET / HTTP/1.0\r\n\r\n" },
      { 426, "POST / HTTP/1.1\r\nContent-Length: 0\r\n\r\n" },
      { 426, $"{START}{UPGRADE}{KEY}Sec-WebSocket-Version: 8\r\n\r\n" },
      { 426, $"{START}{UPGRADE}{KEY}\r\n" },
      { 426, $"{START}Upgrade: websocket\r\n{KEY}{VERSION}\r\n" },
      { 426, $"{START}Connection: Upgrade\r\nUpgrade: h2c\r\n{KEY}{VERSION}\r\n" },
      { 400, $"POST / HTTP/1.1\r\n{UPGRADE}{KEY}{VERSION}\r\n" },
      { 400, $"GET / HTTP/1.0\r\n{UPGRADE}{KEY}{VERSION}\r\n" },
      { 400, $"{START}{UPGRADE}{VERSION}\r\n" },
      { 400, $"{START}{UPGRADE}{KEY}{KEY}{VERSION}\r\n" },
      { 400, $"{START}{UPGRADE}{VERSION}Sec-WebSocket-Key: c2hvcnQ=\r\n\r\n" },
      { 400, $"{START}{UPGRADE}{VERSION}Sec-WebSocket-Key: not base64, but 24 by\r\n\r\n" },
      { 400, $"{START}{UPGRADE}{KEY}{VERSION}no colon\r\n\r\n" },
      { 400, $"{START}{UPGRADE}{KEY}{VERSION}: no name\r\n\r\n" },
      { 400, $"{START}{UPGRADE}{KEY}{VERSION}Sp ace: x\r\n\r\n" },
      { 400, $"{START}{UPGRADE}{KEY}{VERSION}\r\nearly" },
      { 400, $"{START}{UPGRADE}{KEY}{VERSION}\r\n{START}\r\n" },
      { 400, "GET /\r\n\r\n" },
      { 400, "GET / FTP/1.1\r\n\r\n" },
      { 400, "\r\n\r\n" },
      // The beginning of TLS, from who uses wss:// without a proxy. There is no end of the request to wait for.
      { 400, "\u0016\u0003\u0001" }
    };

  [Theory]
  [MemberData(nameof(GoodRequests))]
  public async Task AcceptsAWebSocket(string request) {
    using var server = Open(_options);
    var answer = await AskAsync(server, request);
    Assert.StartsWith("HTTP/1.1 101 ", answer, StringComparison.Ordinal);
    Assert.Contains(ACCEPT, answer, StringComparison.Ordinal);
    Assert.DoesNotContain("Extensions", answer, StringComparison.OrdinalIgnoreCase);
    Assert.EndsWith("\r\n\r\n", answer, StringComparison.Ordinal);
    Assert.Equal(NetworkEventKind.Connected, (await WaitAsync(server)).Kind);
  }

  [Theory]
  [MemberData(nameof(BadRequests))]
  public async Task RefusesAnythingElseWithoutAnEvent(int status, string request) {
    using var server = Open(_options);
    var answer = await AskAsync(server, request);
    Assert.StartsWith($"HTTP/1.1 {status} ", answer, StringComparison.Ordinal);
    Assert.Equal(status == 426, answer.Contains("Sec-WebSocket-Version: 13\r\n", StringComparison.Ordinal));
    Assert.Contains("Content-Length: 0\r\n", answer, StringComparison.Ordinal);
    await AssertOnlyTheNextConnectsAsync(server);
  }

  [Fact]
  public async Task ARequestMayArriveInParts() {
    using var server = Open(_options);
    using var peer = await ConnectAsync(server);
    foreach (var part in $"{START}{UPGRADE}{KEY}{VERSION}\r\n".Chunk(50)) {
      await peer.SendAsync(Encoding.Latin1.GetBytes(part), TestContext.Current.CancellationToken);
      await Task.Delay(1, TestContext.Current.CancellationToken);
    }

    Assert.Equal(NetworkEventKind.Connected, (await WaitAsync(server)).Kind);
  }

  [Fact]
  public async Task RefusesARequestThatIsTooLarge() {
    using var server = Open(_options);
    // It does not end, and there is more of it than the server reads before answering.
    var answer = await AskAsync(server, $"{START}X-Large: {new string('x', 100_000)}");
    Assert.StartsWith("HTTP/1.1 400 ", answer, StringComparison.Ordinal);
    await AssertOnlyTheNextConnectsAsync(server);
  }

  [Fact]
  public async Task WhoIsRefusedSeesTheEndAndNotAnError() {
    using var server = Open(_options);
    using var peer = await ConnectAsync(server);
    // The server answers before reading all of this, and a connection closed with something to read ends in an error.
    await peer.SendAsync(new byte[100_000], TestContext.Current.CancellationToken);
    Assert.StartsWith("HTTP/1.1 400 ", await ReadToEndAsync(peer), StringComparison.Ordinal);
    using var limit = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
    limit.CancelAfter(TimeSpan.FromSeconds(4));
    Assert.Equal(0, await peer.ReceiveAsync(new byte[1], limit.Token));
    // The server still takes what was on its way.
    for (var count = 0; count < 5; count++) {
      await Task.Delay(20, limit.Token);
      await peer.SendAsync(new byte[1000], limit.Token);
    }
  }

  [Fact]
  public async Task ASlowRequestEndsAndDoesNotDelayTheOthers() {
    var time = new ManualTime();
    var options = _options with { Time = time };
    using var server = Open(options);
    using var slow = await ConnectAsync(server);
    await slow.SendAsync("GET "u8.ToArray(), TestContext.Current.CancellationToken);
    await UntilAsync(() => time.CountDueIn(options.HandshakeTimeout) == 1);
    await AssertOnlyTheNextConnectsAsync(server);
    Assert.Equal(1, time.CountDueIn(options.HandshakeTimeout));
    time.Advance(options.HandshakeTimeout);
    Assert.Equal("", await ReadToEndAsync(slow));
  }

  [Fact]
  public async Task AFullServerSaysSo() {
    using var server = Open(_options with { MaximumConnections = 1 });
    var first = new NetworkClient(new Uri($"ws://{server.EndPoint}"), _catalog, _options);
    await WaitAsync(server);
    Assert.StartsWith("HTTP/1.1 503 ", await AskAsync(server, $"{START}{UPGRADE}{KEY}{VERSION}\r\n"),
      StringComparison.Ordinal);
    first.Dispose();
    Assert.Equal(NetworkEventKind.Disconnected, (await WaitAsync(server)).Kind);
    // This one insists, because the place may take a moment to be free.
    using var second = new NetworkClient(new Uri($"ws://{server.EndPoint}"), _catalog, _options);
    Assert.Equal(NetworkEventKind.Connected, (await WaitAsync(server)).Kind);
  }

  [Fact]
  public async Task WhoIsStillAskingAlreadyHasAPlace() {
    using var server = Open(_options with { MaximumConnections = 1 });
    using var asking = await ConnectAsync(server);
    await UntilItHasAPlaceAsync(server);
    Assert.StartsWith("HTTP/1.1 503 ", await AskAsync(server, $"{START}{UPGRADE}{KEY}{VERSION}\r\n"),
      StringComparison.Ordinal);
    await asking.SendAsync(Encoding.Latin1.GetBytes($"{START}{UPGRADE}{KEY}{VERSION}\r\n"),
      TestContext.Current.CancellationToken);
    Assert.Equal(NetworkEventKind.Connected, (await WaitAsync(server)).Kind);
  }

  [Fact]
  public async Task AFullServerDoesNotKeepEveryoneThatItRefuses() {
    using var server = Open(_options with { MaximumConnections = 1 });
    var peers = new List<Socket>();
    try {
      // Nobody asks for anything. After the ones that may still ask, the server closes at once.
      for (var count = 0; count < 50; count++) peers.Add(await ConnectAsync(server));

      Assert.Equal("", await ReadToEndAsync(peers[^1]));
    }
    finally {
      foreach (var peer in peers) peer.Dispose();
    }
  }

  [Fact]
  public async Task AServerStopsWhileSomeoneAsks() {
    var server = Open(_options with { MaximumConnections = 1, HandshakeTimeout = TimeSpan.FromMinutes(1) });
    using var asking = await ConnectAsync(server);
    await UntilItHasAPlaceAsync(server);
    await Task.Run(server.Dispose, TestContext.Current.CancellationToken)
      .WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);
  }

  private static NetworkServer Open(NetworkOptions options)
    => new(new IPEndPoint(IPAddress.Loopback, 0), _catalog, options);

  /// <summary>Checks that the next event of the server is about someone who connects correctly.</summary>
  private static async Task AssertOnlyTheNextConnectsAsync(NetworkServer server) {
    using var peer = new ClientWebSocket();
    await peer.ConnectAsync(new Uri($"ws://{server.EndPoint}"), TestContext.Current.CancellationToken)
      .ConfigureAwait(false);
    Assert.Equal(NetworkEventKind.Connected, (await WaitAsync(server).ConfigureAwait(false)).Kind);
    Assert.False(server.TryRead(out var _));
  }

  private static async Task<Socket> ConnectAsync(NetworkServer server) {
    var peer = new Socket(SocketType.Stream, ProtocolType.Tcp);
    await peer.ConnectAsync(server.EndPoint, TestContext.Current.CancellationToken).ConfigureAwait(false);
    return peer;
  }

  /// <summary>
  ///   Waits for the server to accept who connected. The system may connect one peer first and deliver another first.
  /// </summary>
  private static Task UntilItHasAPlaceAsync(NetworkServer server)
    => UntilAsync(() => server.Places > 0);

  private static async Task UntilAsync(Func<bool> condition) {
    using var limit = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
    limit.CancelAfter(TimeSpan.FromSeconds(10));
    while (!condition()) await Task.Delay(1, limit.Token).ConfigureAwait(false);
  }

  /// <summary>Sends a request and returns the answer, up to the empty line that ends it.</summary>
  private static async Task<string> AskAsync(NetworkServer server, string request) {
    using var peer = await ConnectAsync(server).ConfigureAwait(false);
    await peer.SendAsync(Encoding.Latin1.GetBytes(request), TestContext.Current.CancellationToken)
      .ConfigureAwait(false);
    return await ReadToEndAsync(peer).ConfigureAwait(false);
  }

  private static async Task<string> ReadToEndAsync(Socket peer) {
    using var limit = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
    // Less than the time that a server waits for a request, so that an answer that waits for it is an error.
    limit.CancelAfter(TimeSpan.FromSeconds(4));
    var answer = new StringBuilder();
    var buffer = new byte[1024];
    while (!answer.ToString().Contains("\r\n\r\n", StringComparison.Ordinal)) {
      var count = await peer.ReceiveAsync(buffer, limit.Token).ConfigureAwait(false);
      if (count == 0) { break; }

      answer.Append(Encoding.Latin1.GetString(buffer, 0, count));
    }

    return answer.ToString();
  }

  private static async Task<NetworkEvent> WaitAsync(NetworkServer server) {
    using var limit = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
    limit.CancelAfter(TimeSpan.FromSeconds(10));
    NetworkEvent item;
    while (!server.TryRead(out item)) await Task.Delay(5, limit.Token).ConfigureAwait(false);

    return item;
  }
}
