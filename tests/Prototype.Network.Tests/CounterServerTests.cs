// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Net;
using Prototype.Network.Messages;
using Sylphie.Network;

namespace Prototype.Network.Tests;

public sealed class CounterServerTests {
  [Fact]
  public void WelcomesEachClientWithItsNumberAndTheValue() {
    using var loopback = new Loopback();
    var first = loopback.Join();
    var second = loopback.Join();
    Assert.NotEqual(first.Player, second.Player);
    Assert.Equal((Counter.START, Counter.START), (first.Value, second.Value));
    Assert.Equal([first.Player!.Value, second.Player!.Value], loopback.Server.Players.Order());
  }

  [Fact]
  public void EveryClientSeesTheChangesOfTheOthers() {
    using var loopback = new Loopback();
    var first = loopback.Join();
    var second = loopback.Join();
    Assert.True(first.Add(5));
    Assert.True(second.Add(-2));
    loopback.Until(() => first.Value == Counter.START + 3 && second.Value == Counter.START + 3);
    Assert.Equal(Counter.START + 3, loopback.Server.Value);
  }

  [Fact]
  public void OnlyActsWhenATickIsDue() {
    using var loopback = new Loopback();
    var client = loopback.Join();
    client.Add(5);
    for (var update = 0; update < 50; update++) {
      loopback.Server.Update(0);
      Thread.Sleep(1);
    }

    Assert.Equal(Counter.START, loopback.Server.Value);
    loopback.Server.Update(1.0 / CounterServer.TICKS_PER_SECOND);
    Assert.Equal(Counter.START + 5, loopback.Server.Value);
  }

  [Fact]
  public void RefusesAnotherVersionAndExplains() {
    using var loopback = new Loopback();
    var client = loopback.Open(CounterProtocol.VERSION + 1);
    loopback.Until(() => client.Refusal is not null);
    Assert.Contains($"{CounterProtocol.VERSION}", client.Refusal, StringComparison.Ordinal);
    Assert.Null(client.Player);
    Assert.Empty(loopback.Server.Players);
    // The client does not insist.
    loopback.Wait(TimeSpan.FromMilliseconds(400));
    Assert.Single(loopback.Lines);
  }

  [Fact]
  public void SaysNothingWhileNothingChanges() {
    using var loopback = new Loopback();
    var client = loopback.Join();
    client.Add(CounterProtocol.LARGEST_ADD);
    loopback.Until(() => client.Value == Counter.MAXIMUM);
    client.Add(1);
    loopback.Wait(TimeSpan.FromMilliseconds(400));
    Assert.Equal([
      $"Joined as player {client.Player}. The counter is {Counter.START}.",
      $"The counter is {Counter.MAXIMUM}."
    ], loopback.ClientLines, StringComparer.Ordinal);
  }

  [Fact]
  public void EndsAConnectionThatSendsInvalidData() {
    using var loopback = new Loopback();
    var client = loopback.Join();
    var player = client.Player;
    client.Add(CounterProtocol.LARGEST_ADD + 1);
    loopback.UntilEnded(DisconnectReason.InvalidData);
    Assert.Equal(Counter.START, loopback.Server.Value);
    Assert.DoesNotContain(player!.Value, loopback.Server.Players);
  }

  [Fact]
  public void EndsAConnectionThatIsNotPolite() {
    using var loopback = new Loopback();
    using var stranger = new NetworkClient(new Uri($"ws://{loopback.Server.EndPoint}"), CounterProtocol.CreateCatalog(),
      new NetworkOptions());
    loopback.Connect(stranger).Send(new Add(5));
    loopback.UntilEnded(DisconnectReason.InvalidData);
    Assert.Equal(Counter.START, loopback.Server.Value);
  }

  [Fact]
  public void EndsASilentConnection() {
    using var loopback = new Loopback(new NetworkOptions { IdleTimeout = TimeSpan.FromMilliseconds(300) });
    var silent = loopback.Open(pingInterval: Timeout.InfiniteTimeSpan);
    loopback.UntilEnded(DisconnectReason.TimedOut);
    Assert.Null(silent.Latency);
  }

  [Fact]
  public void EndsAConnectionThatNeverSaysHello() {
    using var loopback = new Loopback(new NetworkOptions { IdleTimeout = TimeSpan.FromMilliseconds(300) });
    using var stranger = new NetworkClient(new Uri($"ws://{loopback.Server.EndPoint}"), CounterProtocol.CreateCatalog(),
      new NetworkOptions { PingInterval = TimeSpan.FromMilliseconds(50), RetryDelay = TimeSpan.FromMinutes(1) });
    loopback.UntilEnded(DisconnectReason.TimedOut);
    // It was there, and the server answered it.
    Assert.True(stranger.TryRead(out var _));
    Assert.Empty(loopback.Lines);
  }

  [Fact]
  public void SaysWhoCameAndLeft() {
    using var loopback = new Loopback();
    var client = loopback.Join();
    var player = client.Player;
    loopback.Leave(client);
    loopback.UntilEnded(DisconnectReason.Closed);
    Assert.Equal([$"Player {player} joined.", $"Player {player} left: Closed."], loopback.Lines,
      StringComparer.Ordinal);
  }

  [Fact]
  public void UsesTheAddressThatWasAsked() {
    using var server = new CounterServer(new IPEndPoint(IPAddress.Loopback, 0), new NetworkOptions(), _ => { });
    Assert.Equal(IPAddress.Loopback, server.EndPoint.Address);
    Assert.NotEqual(0, server.EndPoint.Port);
  }
}
