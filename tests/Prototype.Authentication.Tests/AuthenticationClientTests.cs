// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Sylphie.Network;

namespace Prototype.Authentication.Tests;

public sealed class AuthenticationClientTests : IDisposable {
  private const string PASSWORD = Loopback.PASSWORD;
  private readonly List<string> _lines = [];

  private readonly Loopback _loopback = new();

  public void Dispose()
    => _loopback.Dispose();

  [Theory]
  [InlineData("ws://example.org", false)]
  [InlineData("ws://192.0.2.1:47801", false)]
  [InlineData("wss://example.org", true)]
  [InlineData("ws://localhost:1", true)]
  [InlineData("ws://[::1]:1", true)]
  public void SendsAPasswordInTheClearOnlyToThisComputer(string server, bool expected) {
    using var client = new AuthenticationClient(new Uri(server), new NetworkOptions(), _lines.Add);
    Assert.Equal(expected, client.Login("ana", PASSWORD));
    Assert.Equal(expected, client.HasCredential);
    if (!expected) { Assert.Contains("wss://", Assert.Single(_lines), StringComparison.Ordinal); }
  }

  [Theory]
  [InlineData("an a", PASSWORD)]
  [InlineData("ana", "short")]
  public void DoesNotTryWhatCouldNotBeAnAccount(string name, string password) {
    var client = _loopback.Open();
    Assert.False(client.Login(name, password));
    Assert.False(client.HasCredential);
    Assert.Single(_loopback.ClientLines);
  }

  [Fact]
  public void SignsInOnlyOnceAtATime() {
    var client = _loopback.SignIn("ana");
    Assert.False(client.Login("bia", PASSWORD));
    Assert.Equal("ana", client.Name, StringComparer.Ordinal);
  }

  [Fact]
  public void KeepsThePasswordWhileThereIsNoServer() {
    _loopback.Server.Dispose();
    var client = _loopback.Open();
    Assert.True(client.Login("ana", PASSWORD));
    _loopback.Until(() => client.LastFailure == ConnectionFailure.Unreachable, false);
    Assert.True(client.HoldsPassword);
    Assert.Contains("Could not connect: Unreachable. Trying again.", _loopback.ClientLines, StringComparer.Ordinal);
    Assert.True(client.Logout());
    Assert.False(client.HoldsPassword);
    Assert.False(client.HasCredential);
  }

  [Fact]
  public void LogsOut() {
    var client = _loopback.SignIn("ana");
    Assert.True(client.Logout());
    _loopback.Until(() => !client.HasCredential);
    _loopback.Until(() => _loopback.Server.SignedIn.Count == 0);
    Assert.Null(client.Name);
    Assert.Contains("You left.", _loopback.ClientLines, StringComparer.Ordinal);
    Assert.False(client.Logout());
  }

  [Fact]
  public void CanSignInAgainAfterARefusal() {
    var client = _loopback.Open();
    client.Login("ana", "wrong-password");
    _loopback.Until(() => client.LastRefusal is not null);
    Assert.True(client.Login("ana", PASSWORD));
    _loopback.Until(() => client.Name is not null);
    Assert.Null(client.LastRefusal);
  }

  [Fact]
  public void HasNothingToAskBeforeSigningIn() {
    var client = _loopback.Open();
    Assert.False(client.AskWho());
    Assert.Single(_loopback.ClientLines);
  }
}
