// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Prototype.Authentication.Tests;

public sealed class SessionsTests {
  private readonly Sessions _sessions = new();

  [Fact]
  public void GivesATicketOfRandomBytes() {
    var (ana, bia) = (_sessions.Open("ana"), _sessions.Open("bia"));
    Assert.NotEqual(ana, bia, StringComparer.Ordinal);
    Assert.Equal(32, Convert.FromBase64String(ana).Length);
  }

  [Fact]
  public void TellsWhoseATicketIs() {
    var ticket = _sessions.Open("Ana");
    Assert.Equal("Ana", _sessions.Resume(ticket, TimeSpan.Zero), StringComparer.Ordinal);
    Assert.Null(_sessions.Resume("AAAA", TimeSpan.Zero));
  }

  [Fact]
  public void KeepsATicketWhileTheConnectionLasts() {
    var ticket = _sessions.Open("ana");
    Assert.Equal("ana", _sessions.Resume(ticket, TimeSpan.FromDays(1)), StringComparer.Ordinal);
  }

  [Fact]
  public void ForgetsATicketSomeTimeAfterTheConnectionDrops() {
    var ticket = _sessions.Open("ana");
    var start = TimeSpan.FromHours(1);
    _sessions.Disconnect("ANA", start);
    Assert.Equal("ana", _sessions.Resume(ticket, start + Sessions.Grace - TimeSpan.FromSeconds(1)),
      StringComparer.Ordinal);
    _sessions.Disconnect("ana", start);
    Assert.Null(_sessions.Resume(ticket, start + Sessions.Grace));
    Assert.Null(_sessions.Resume(ticket, start));
  }

  [Fact]
  public void CountsAgainAfterTheTicketComesBack() {
    var ticket = _sessions.Open("ana");
    _sessions.Disconnect("ana", TimeSpan.Zero);
    _sessions.Resume(ticket, TimeSpan.FromMinutes(1));
    Assert.Equal("ana", _sessions.Resume(ticket, TimeSpan.FromDays(1)), StringComparer.Ordinal);
  }

  [Fact]
  public void KeepsOneTicketForEachName() {
    var first = _sessions.Open("ana");
    var second = _sessions.Open("ANA");
    Assert.Null(_sessions.Resume(first, TimeSpan.Zero));
    Assert.NotNull(_sessions.Resume(second, TimeSpan.Zero));
  }

  [Fact]
  public void EndsASession() {
    var ticket = _sessions.Open("ana");
    Assert.True(_sessions.Close("Ana"));
    Assert.False(_sessions.Close("ana"));
    Assert.Null(_sessions.Resume(ticket, TimeSpan.Zero));
  }
}
