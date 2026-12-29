// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Net;
using System.Net.Sockets;
using Sylphie.Network;

namespace Sylphie.Tests.Network;

public sealed class AddressRaceTests {
  private readonly static IPAddress _mute = IPAddress.Parse("2001:db8::1");
  private readonly static IPAddress _refuses = IPAddress.Parse("192.0.2.1");
  private readonly static IPAddress _answers = IPAddress.Parse("192.0.2.2");
  private readonly static TimeSpan _patience = TimeSpan.FromSeconds(10);
  private readonly List<IPAddress> _asked = [];
  private int _abandoned;

  [Fact]
  public async Task AnAddressThatDoesNotAnswerDoesNotHoldTheOthers() {
    using var socket = await RunAsync([_mute, _answers], TimeSpan.FromMilliseconds(10));
    Assert.Equal([_mute, _answers], _asked);
    Assert.Equal(1, _abandoned);
  }

  [Fact]
  public async Task ARefusalDoesNotWaitForTheHeadStart() {
    using var socket = await RunAsync([_refuses, _answers], TimeSpan.FromMinutes(1));
    Assert.Equal([_refuses, _answers], _asked);
  }

  [Fact]
  public async Task TheFirstAddressIsEnoughWhenItAnswers() {
    using var socket = await RunAsync([_answers, _mute], TimeSpan.FromMinutes(1));
    Assert.Equal([_answers], _asked);
  }

  [Fact]
  public async Task ARefusalOfTheLastOneStillWaitsForTheOthers() {
    using var stop = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
    var running = AddressRace.RunAsync([_mute, _refuses], ConnectAsync, TimeSpan.Zero, stop.Token);
    await Task.Delay(50, TestContext.Current.CancellationToken);
    Assert.False(running.IsCompleted);
    await stop.CancelAsync();
    await Assert.ThrowsAnyAsync<OperationCanceledException>(() => running);
    Assert.Equal(1, _abandoned);
  }

  [Fact]
  public async Task WithoutAnyAnswerTheErrorIsTheOneOfAnAddress() {
    var error = await Assert.ThrowsAsync<SocketException>(() => RunAsync([_refuses, _refuses], TimeSpan.Zero));
    Assert.Equal(SocketError.ConnectionRefused, error.SocketErrorCode);
    Assert.Equal(2, _asked.Count);
  }

  [Fact]
  public async Task ANameWithoutAddressesIsAnError() {
    var error = await Assert.ThrowsAsync<SocketException>(() => RunAsync([], TimeSpan.Zero));
    Assert.Equal(SocketError.HostNotFound, error.SocketErrorCode);
  }

  private Task<Socket> RunAsync(IPAddress[] addresses, TimeSpan headStart)
    => AddressRace.RunAsync(addresses, ConnectAsync, headStart, TestContext.Current.CancellationToken)
      .WaitAsync(_patience, TestContext.Current.CancellationToken);

  private async Task<Socket> ConnectAsync(IPAddress address, CancellationToken token) {
    _asked.Add(address);
    if (address.Equals(_refuses)) { throw new SocketException((int)SocketError.ConnectionRefused); }

    if (address.Equals(_answers)) { return new Socket(SocketType.Stream, ProtocolType.Tcp); }

    try { await Task.Delay(Timeout.InfiniteTimeSpan, token).ConfigureAwait(false); }
    finally { _abandoned++; }

    throw new InvalidOperationException("It never answers.");
  }
}
