// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Sylphie.Network;

namespace Prototype.Network.Tests;

public sealed class CounterClientTests {
  [Fact]
  public void ThePingMeasuresAndKeepsAQuietConnection() {
    using var loopback = new Loopback(new NetworkOptions { IdleTimeout = TimeSpan.FromSeconds(1) });
    var client = loopback.Join();
    var player = client.Player;
    loopback.Wait(TimeSpan.FromSeconds(1.8));
    Assert.Equal(player, client.Player);
    Assert.InRange(client.Latency!.Value, TimeSpan.Zero, TimeSpan.FromSeconds(5));
    Assert.Equal(DisconnectReason.None, client.LastReason);
  }

  [Fact]
  public void ComesBackAfterTheServerFalls() {
    using var loopback = new Loopback();
    var client = loopback.Join();
    client.Add(5);
    loopback.Until(() => client.Value == Counter.START + 5);
    loopback.Restart();
    Assert.Null(client.Value);
    Assert.Null(client.Latency);
    Assert.Equal(DisconnectReason.Closed, client.LastReason);
    Assert.False(client.Add(1));
    loopback.Until(() => client.Player is not null);
    Assert.Equal(Counter.START, client.Value);
    Assert.Equal(ConnectionFailure.None, client.LastFailure);
  }

  [Fact]
  public void SaysOnceWhyItCannotConnect() {
    using var loopback = new Loopback(new NetworkOptions { MaximumConnections = 1 });
    var first = loopback.Join();
    var second = loopback.Open();
    loopback.Until(() => second.LastFailure == ConnectionFailure.Refused);
    // Enough for more than one attempt.
    loopback.Wait(TimeSpan.FromMilliseconds(400));
    Assert.Equal([
      $"Joined as player {first.Player}. The counter is {Counter.START}.", "Could not connect: Refused. Trying again."
    ], loopback.ClientLines, StringComparer.Ordinal);
    Assert.Equal(DisconnectReason.None, second.LastReason);
  }

  [Fact]
  public void SaysThatTheServerIsGone() {
    using var loopback = new Loopback();
    var client = loopback.Join();
    loopback.Restart();
    loopback.Until(() => client.Player is not null);
    Assert.Equal(["The connection ended: Closed. Trying again.", "Could not connect: Unreachable. Trying again."],
      loopback.ClientLines[1..3], StringComparer.Ordinal);
  }

  [Fact]
  public void SaysWhatHappened() {
    using var loopback = new Loopback();
    var client = loopback.Join();
    var first = client.Player;
    client.Add(5);
    loopback.Until(() => client.Value == Counter.START + 5);
    Assert.True(loopback.Server.Kick(first!.Value));
    loopback.Until(() => client.Player is not null && client.Player != first);
    Assert.Equal([
      $"Joined as player {first}. The counter is {Counter.START}.", $"The counter is {Counter.START + 5}.",
      "The connection ended: Closed. Trying again.",
      $"Joined as player {client.Player}. The counter is {Counter.START + 5}."
    ], loopback.ClientLines, StringComparer.Ordinal);
  }
}
