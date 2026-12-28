// Copyright (c) Bruno Sales <me@baliestri.dev>. All rights reserved.
// See the LICENSE file in the repository root for full license text.

using System.Threading.Channels;
using Sylphie.Network;

namespace Sylphie.Tests.Network;

public sealed class ConnectionTests {
  [Theory]
  [InlineData(false)]
  [InlineData(true)]
  public async Task ClosingInTheMiddleOfSomethingIsNotAnError(bool isFinishing) {
    var events = Channel.CreateUnbounded<NetworkEvent>();
    var catalog = new MessageCatalog().Register<Note>(7);
    var connection = new Connection(1, new FragileSocket(), catalog, new NetworkOptions());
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
}
