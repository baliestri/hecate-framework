// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Prototype.Authentication.Messages;
using Sylphie.Network;

namespace Prototype.Authentication.Tests;

public sealed class AuthenticationServerTests : IDisposable {
  private const uint VERSION = AuthenticationProtocol.VERSION;
  private const string PASSWORD = Loopback.PASSWORD;

  private readonly Loopback _loopback = new();

  public void Dispose()
    => _loopback.Dispose();

  [Fact]
  public void LetsInWhoKnowsThePassword() {
    var client = _loopback.SignIn("ANA");
    Assert.Equal("ana", client.Name, StringComparer.Ordinal);
    Assert.Equal(["ana"], _loopback.Server.SignedIn, StringComparer.Ordinal);
    Assert.False(client.HoldsPassword);
    Assert.Contains("ana signed in.", _loopback.Lines, StringComparer.Ordinal);
  }

  [Theory]
  [InlineData("ana", "correct-mule")]
  [InlineData("nobody", PASSWORD)]
  public void RefusesAWrongPasswordAndAnUnknownNameInTheSameWay(string name, string password) {
    var client = _loopback.Open();
    client.Login(name, password);
    _loopback.Until(() => client.LastRefusal is not null);
    Assert.Equal(RefusalReason.WrongCredentials, client.LastRefusal);
    Assert.False(client.HasCredential);
    Assert.Empty(_loopback.Server.SignedIn);
  }

  [Fact]
  public void BlocksANameThatIsGuessedAt() {
    for (var attempt = 0; attempt < Attempts.LIMIT; attempt++)
      Assert.Equal(RefusalReason.WrongCredentials, Try("ana", "wrong-password"));

    Assert.Equal(RefusalReason.Blocked, Try("ana", PASSWORD));
    _loopback.Server.Update(Attempts.Block.TotalSeconds);
    Assert.Null(Try("ana", PASSWORD));
  }

  [Fact]
  public void RefusesAnotherVersion() {
    var client = _loopback.Open(VERSION + 1);
    client.Login("ana", PASSWORD);
    _loopback.Until(() => client.LastRefusal is not null);
    Assert.Equal(RefusalReason.WrongVersion, client.LastRefusal);
  }

  [Fact]
  public void ClosesWhoDoesNotSignInInTime() {
    using var loopback = new Loopback(TimeSpan.FromMilliseconds(200));
    var stranger = loopback.Connect();
    stranger.UntilClosed();
    loopback.UntilEnded(DisconnectReason.TimedOut);
  }

  [Fact]
  public void ClosesWhoAsksBeforeSigningIn() {
    var stranger = _loopback.Connect();
    stranger.Send(new AskWho());
    stranger.UntilClosed();
    _loopback.UntilEnded(DisconnectReason.InvalidData);
  }

  [Fact]
  public void TellsWhoIsIn() {
    _loopback.SignIn("bia");
    var ana = _loopback.SignIn("ana");
    Assert.True(ana.AskWho());
    _loopback.Until(() => ana.LastSignedIn is not null);
    Assert.Equal(["ana", "bia"], ana.LastSignedIn!, StringComparer.Ordinal);
  }

  [Fact]
  public void ComesBackWithTheTicketAfterAKick() {
    var client = _loopback.SignIn("ana");
    Assert.True(_loopback.Server.Kick("Ana"));
    Assert.False(_loopback.Server.Kick("ana"));
    _loopback.Until(() => client.Name is null);
    _loopback.Until(() => client.Name is not null);
    Assert.False(client.HoldsPassword);
    Assert.Contains("ana came back.", _loopback.Lines, StringComparer.Ordinal);
  }

  [Fact]
  public void AsksForThePasswordAfterARevoke() {
    var client = _loopback.SignIn("ana");
    Assert.True(_loopback.Server.Revoke("Ana"));
    _loopback.Until(() => client.LastRefusal is not null);
    Assert.Equal(RefusalReason.InvalidTicket, client.LastRefusal);
    Assert.False(client.HasCredential);
    Assert.False(_loopback.Server.Revoke("ana"));
  }

  [Fact]
  public void EndsTheSessionOfARemovedAccount() {
    var client = _loopback.SignIn("ana");
    Assert.True(_loopback.Server.Remove("ana"));
    Assert.False(_loopback.Server.Remove("ana"));
    _loopback.Until(() => client.LastRefusal == RefusalReason.InvalidTicket);
    Assert.Equal(RefusalReason.WrongCredentials, Try("ana", PASSWORD));
  }

  [Fact]
  public void AsksForThePasswordAfterARestart() {
    var client = _loopback.SignIn("ana");
    _loopback.Restart();
    _loopback.Until(() => client.LastRefusal is not null);
    Assert.Equal(RefusalReason.InvalidTicket, client.LastRefusal);
  }

  [Fact]
  public void LetsTheSecondSignInReplaceTheFirst() {
    var first = _loopback.SignIn("ana");
    var second = _loopback.SignIn("ana");
    _loopback.Until(() => first.LastRefusal is not null);
    Assert.Equal(RefusalReason.Replaced, first.LastRefusal);
    Assert.False(first.HasCredential);
    _loopback.Wait(TimeSpan.FromMilliseconds(200));
    Assert.NotNull(second.Name);
    Assert.Equal(["ana"], _loopback.Server.SignedIn, StringComparer.Ordinal);
  }

  [Fact]
  public void GivesTheSessionToATicketWhoseOldConnectionLooksAlive() {
    var first = _loopback.Connect();
    var ticket = first.SignIn("ana");
    var second = Resume(ticket);
    Assert.Equal(ticket, second.Receive<Accepted>().Ticket, StringComparer.Ordinal);
    first.UntilClosed();
    // The new connection holds the session: the time of the old one does not count.
    _loopback.Server.Update(Sessions.Grace.TotalSeconds);
    Assert.Equal(ticket, Resume(ticket).Receive<Accepted>().Ticket, StringComparer.Ordinal);
  }

  [Fact]
  public void ForgetsTheTicketSomeTimeAfterTheConnectionDrops() {
    var first = _loopback.Connect();
    var ticket = first.SignIn("ana");
    first.Dispose();
    _loopback.Until(() => _loopback.Server.SignedIn.Count == 0);
    _loopback.Server.Update(Sessions.Grace.TotalSeconds);
    Assert.Equal(RefusalReason.InvalidTicket, Resume(ticket).Receive<Refused>().Reason);
  }

  [Fact]
  public void ForgetsTheTicketOfWhoLogsOut() {
    var first = _loopback.Connect();
    var ticket = first.SignIn("ana");
    first.Send(new Logout());
    first.UntilClosed();
    Assert.Empty(_loopback.Server.SignedIn);
    Assert.Equal(RefusalReason.InvalidTicket, Resume(ticket).Receive<Refused>().Reason);
  }

  [Fact]
  public void ClosesWhoSignsInTwiceInOneConnection() {
    var stranger = _loopback.Connect();
    stranger.SignIn("ana");
    stranger.Send(new Login(VERSION, "bia", PASSWORD));
    stranger.UntilClosed();
    _loopback.UntilEnded(DisconnectReason.InvalidData);
    Assert.Empty(_loopback.Server.SignedIn);
  }

  private Stranger Resume(string ticket) {
    var stranger = _loopback.Connect();
    stranger.Send(new Resume(VERSION, ticket));
    return stranger;
  }

  /// <summary>Signs in once and leaves. Returns why it was refused, or null when it was let in.</summary>
  private RefusalReason? Try(string name, string password) {
    var client = _loopback.Open();
    client.Login(name, password);
    _loopback.Until(() => client.Name is not null || client.LastRefusal is not null);
    var refusal = client.LastRefusal;
    _loopback.Leave(client);
    return refusal;
  }
}
