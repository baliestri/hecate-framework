// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Threading.Channels;
using Sylphie.Network;

namespace Sylphie.Tests.Network;

public sealed class ConnectionTests {
  private readonly static MessageCatalog _catalog = new MessageCatalog().Register<Note>(7);

  [Theory]
  [InlineData(false)]
  [InlineData(true)]
  public async Task ClosingInTheMiddleOfSomethingIsNotAnError(bool isFinishing) {
    var events = Channel.CreateUnbounded<NetworkEvent>();
    var connection = new Connection(1, new FragileSocket(), _catalog, new NetworkOptions(), false);
    connection.Send(new Note(1, "never leaves"));
    if (isFinishing) { connection.Finish(); }

    var running = connection.RunAsync(events.Writer, TestContext.Current.CancellationToken);
    connection.Close(DisconnectReason.SlowPeer);
    await running.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);
    Assert.True(events.Reader.TryRead(out var first));
    Assert.True(events.Reader.TryRead(out var second));
    Assert.Equal((NetworkEventKind.Connected, NetworkEventKind.Disconnected), (first.Kind, second.Kind));
    Assert.Equal(DisconnectReason.SlowPeer, connection.Reason);
  }

  [Fact]
  public async Task FinishingBeforeItStartsDoesNotWaitForever() {
    var events = Channel.CreateUnbounded<NetworkEvent>();
    var options = new NetworkOptions { IdleTimeout = TimeSpan.FromMilliseconds(100) };
    var connection = new Connection(1, new FragileSocket(), _catalog, options, false);
    connection.Finish();
    await connection.RunAsync(events.Writer, TestContext.Current.CancellationToken)
      .WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);
    Assert.Equal(DisconnectReason.TimedOut, connection.Reason);
  }

  [Theory]
  // A ping, which is answered, and a message.
  [InlineData(new byte[] { 0, 1, 2, 3, 4, 5, 6, 7, 8 })]
  [InlineData(new byte[] { 7, 1, 0, 0, 0, 0, 0 })]
  public async Task TheDeadlineIsTheReasonEvenWhenSomethingArrivesAsItPasses(byte[] incoming) {
    var events = Channel.CreateUnbounded<NetworkEvent>();
    var options = new NetworkOptions { IdleTimeout = TimeSpan.FromMilliseconds(100) };
    var connection = new Connection(1, new LateSocket(incoming), _catalog, options, false);
    await connection.RunAsync(events.Writer, TestContext.Current.CancellationToken)
      .WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);
    Assert.Equal(DisconnectReason.TimedOut, connection.Reason);
  }

  [Fact]
  public async Task WhoAsksForPingsWithoutReadingTheAnswersIsDisconnected() {
    var events = Channel.CreateUnbounded<NetworkEvent>();
    var options = new NetworkOptions { OutgoingLimit = 4, IdleTimeout = TimeSpan.FromSeconds(5) };
    var connection = new Connection(1, new FragileSocket(new byte[9]), _catalog, options, false);
    await connection.RunAsync(events.Writer, TestContext.Current.CancellationToken)
      .WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);
    Assert.Equal(DisconnectReason.SlowPeer, connection.Reason);
  }
}
