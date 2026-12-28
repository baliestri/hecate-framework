// Copyright (c) Bruno Sales <me@baliestri.dev>. All rights reserved.
// See the LICENSE file in the repository root for full license text.

using System.Net;
using System.Net.Sockets;
using Sylphie.Network;

namespace Sylphie.Tests.Network;

public sealed class NetworkTests {
  private readonly static MessageCatalog _catalog = new MessageCatalog().Register<Note>(7);
  private readonly static IPEndPoint _anyPort = new(IPAddress.Loopback, 0);

  private readonly static NetworkOptions _options = new() { RetryDelay = TimeSpan.FromMilliseconds(20) };

  [Fact]
  public async Task MessagesArriveInOrderOnBothSides() {
    using var server = new NetworkServer(_anyPort, _catalog, _options);
    using var client = new NetworkClient("127.0.0.1", server.EndPoint.Port, _catalog, _options);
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
    using var client = new NetworkClient("127.0.0.1", server.EndPoint.Port, _catalog, _options);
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
    using var client = new NetworkClient("127.0.0.1", endPoint.Port, _catalog, _options);
    var first = await WaitAsync(client.TryRead, NetworkEventKind.Connected);
    await WaitAsync(server.TryRead, NetworkEventKind.Connected);
    server.Dispose();
    await WaitAsync(client.TryRead, NetworkEventKind.Disconnected);
    using var restarted = new NetworkServer(endPoint, _catalog, _options);
    var second = await WaitAsync(client.TryRead, NetworkEventKind.Connected);
    Assert.NotEqual(first.Connection.Id, second.Connection.Id);
  }

  [Theory]
  [InlineData(new byte[] { 0, 0 })]
  [InlineData(new byte[] { 0xFF, 0xFF })]
  [InlineData(new byte[] { 1, 0, 99 })]
  public async Task InvalidDataClosesOnlyThatConnection(byte[] data) {
    using var server = new NetworkServer(_anyPort, _catalog, _options);
    using var good = new NetworkClient("127.0.0.1", server.EndPoint.Port, _catalog, _options);
    var goodSide = await WaitAsync(good.TryRead, NetworkEventKind.Connected);
    using var bad = new TcpClient();
    await bad.ConnectAsync(server.EndPoint, TestContext.Current.CancellationToken);
    await bad.GetStream().WriteAsync(data, TestContext.Current.CancellationToken);
    var ended = await WaitAsync(server.TryRead, NetworkEventKind.Disconnected);
    Assert.Equal(DisconnectReason.InvalidData, ended.Connection.Reason);
    goodSide.Connection.Send(new Note(1, "still here"));
    Assert.Equal(new Note(1, "still here"), (await WaitAsync(server.TryRead, NetworkEventKind.Message)).Message);
  }

  [Fact]
  public async Task SilentPeersTimeOut() {
    var options = _options with { IdleTimeout = TimeSpan.FromMilliseconds(100) };
    using var server = new NetworkServer(_anyPort, _catalog, options);
    using var silent = new TcpClient();
    await silent.ConnectAsync(server.EndPoint, TestContext.Current.CancellationToken);
    var ended = await WaitAsync(server.TryRead, NetworkEventKind.Disconnected);
    Assert.Equal(DisconnectReason.TimedOut, ended.Connection.Reason);
  }

  [Fact]
  public async Task PeersThatDoNotReadAreDisconnected() {
    using var server = new NetworkServer(_anyPort, _catalog, _options with { OutgoingLimit = 4 });
    using var slow = new TcpClient();
    await slow.ConnectAsync(server.EndPoint, TestContext.Current.CancellationToken);
    var accepted = await WaitAsync(server.TryRead, NetworkEventKind.Connected);
    var note = new Note(1, new string('x', 16_000));
    for (var count = 0; count < 10_000 && accepted.Connection.Reason == DisconnectReason.None; count++)
      accepted.Connection.Send(note);

    Assert.Equal(DisconnectReason.SlowPeer, accepted.Connection.Reason);
    await WaitAsync(server.TryRead, NetworkEventKind.Disconnected);
  }

  [Fact]
  public async Task ExtraConnectionsAreRefused() {
    using var server = new NetworkServer(_anyPort, _catalog, _options with { MaximumConnections = 1 });
    using var first = new TcpClient();
    await first.ConnectAsync(server.EndPoint, TestContext.Current.CancellationToken);
    await WaitAsync(server.TryRead, NetworkEventKind.Connected);
    using var second = new TcpClient();
    await second.ConnectAsync(server.EndPoint, TestContext.Current.CancellationToken);
    Assert.Equal(0, await second.GetStream().ReadAsync(new byte[1], TestContext.Current.CancellationToken));
  }

  [Fact]
  public async Task AMessageThatIsTooLargeIsNotSent() {
    // The number of the type, the number of the note, and the size of the text take 7 bytes.
    var options = _options with { MaximumFrame = 107 };
    using var server = new NetworkServer(_anyPort, _catalog, options);
    using var client = new NetworkClient("127.0.0.1", server.EndPoint.Port, _catalog, options);
    var toServer = await WaitAsync(client.TryRead, NetworkEventKind.Connected);
    Assert.Throws<ArgumentException>(() => toServer.Connection.Send(new Note(1, new string('x', 101))));
    var largest = new Note(2, new string('x', 100));
    toServer.Connection.Send(largest);
    Assert.Equal(largest, (await WaitAsync(server.TryRead, NetworkEventKind.Message)).Message);
  }

  /// <summary>Reads events until one of the given kind arrives.</summary>
  private static async Task<NetworkEvent> WaitAsync(TryRead read, NetworkEventKind kind) {
    using var limit = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
    limit.CancelAfter(TimeSpan.FromSeconds(10));
    while (true) {
      while (read(out var item))
        if (item.Kind == kind) { return item; }

      await Task.Delay(5, limit.Token).ConfigureAwait(false);
    }
  }

  private delegate bool TryRead(out NetworkEvent item);
}
