// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Prototype.Authentication.Messages;
using Sylphie.Network;

namespace Prototype.Authentication.Tests;

/// <summary>What happens while a password is checked, which the test holds for as long as it needs.</summary>
public sealed class CheckTests : IDisposable {
  private readonly Loopback _loopback;
  private int _checks;

  // The checks wait for a task because the pool replaces the threads that do, and the connections need them.
  private TaskCompletionSource _gate = new();

  public CheckTests() {
    _gate.SetResult();
    _loopback = new Loopback(matches: (account, password) =>
    {
      Interlocked.Increment(ref _checks);
      _gate.Task.Wait(TimeSpan.FromSeconds(30));
      return account.Matches(password);
    });
  }

  public void Dispose() {
    _gate.TrySetResult();
    _loopback.Dispose();
  }

  [Fact]
  public void AnswersTheOthersMeanwhile() {
    var ana = _loopback.SignIn("ana");
    Hold("bia");
    Assert.True(ana.AskWho());
    _loopback.Until(() => ana.LastSignedIn is not null);
    Assert.Equal(["ana"], ana.LastSignedIn!, StringComparer.Ordinal);
  }

  [Fact]
  public void ClosesWhoSaysAnythingElse() {
    var stranger = Hold("ana");
    stranger.Send(new AskWho());
    stranger.UntilClosed();
    _loopback.UntilEnded(DisconnectReason.InvalidData);
    _gate.TrySetResult();
    _loopback.Wait(TimeSpan.FromMilliseconds(200));
    Assert.Empty(_loopback.Server.SignedIn);
  }

  [Fact]
  public void DropsTheResultOfAConnectionThatLeft() {
    var stranger = Hold("ana");
    stranger.Dispose();
    _loopback.UntilEnded(DisconnectReason.Closed);
    _gate.TrySetResult();
    _loopback.Wait(TimeSpan.FromMilliseconds(200));
    Assert.Empty(_loopback.Server.SignedIn);
    Assert.DoesNotContain("ana signed in.", _loopback.Lines, StringComparer.Ordinal);
  }

  [Fact]
  public void RefusesAnAccountThatWasRemovedMeanwhile() {
    var stranger = Hold("ana");
    _loopback.Server.Remove("ana");
    _gate.TrySetResult();
    Assert.Equal(RefusalReason.WrongCredentials, stranger.Receive<Refused>().Reason);
  }

  [Fact]
  public void ChecksOnlyAFewAtTheSameTime() {
    _gate = new TaskCompletionSource();
    var strangers = Enumerable.Range(0, AuthenticationServer.MAXIMUM_CHECKS + 2).Select(index =>
    {
      var stranger = _loopback.Connect();
      stranger.Send(new Login(AuthenticationProtocol.VERSION, $"name{index}", Loopback.PASSWORD));
      return stranger;
    }).ToArray();
    _loopback.Until(() => Volatile.Read(ref _checks) == AuthenticationServer.MAXIMUM_CHECKS);
    _loopback.Wait(TimeSpan.FromMilliseconds(200));
    Assert.Equal(AuthenticationServer.MAXIMUM_CHECKS, Volatile.Read(ref _checks));
    _gate.TrySetResult();
    foreach (var stranger in strangers)
      Assert.Equal(RefusalReason.WrongCredentials, stranger.Receive<Refused>().Reason);
  }

  /// <summary>Sends a password whose check stays on hold.</summary>
  private Stranger Hold(string name) {
    _gate = new TaskCompletionSource();
    var before = Volatile.Read(ref _checks);
    var stranger = _loopback.Connect();
    stranger.Send(new Login(AuthenticationProtocol.VERSION, name, Loopback.PASSWORD));
    _loopback.Until(() => Volatile.Read(ref _checks) > before);
    return stranger;
  }
}
