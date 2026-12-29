// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Prototype.Authentication.Tests;

public sealed class AttemptsTests {
  private readonly Attempts _attempts = new();

  [Fact]
  public void BlocksANameAfterTheLimit() {
    Fail("ana", TimeSpan.Zero);
    Assert.False(_attempts.TryStart("ANA", TimeSpan.FromSeconds(1)));
    Assert.True(_attempts.TryStart("bia", TimeSpan.FromSeconds(1)));
  }

  [Fact]
  public void LetsTheNameTryAgainAfterTheBlock() {
    Fail("ana", TimeSpan.Zero);
    // A refusal does not make the block longer.
    Assert.False(_attempts.TryStart("ana", Attempts.Block - TimeSpan.FromSeconds(1)));
    Assert.True(_attempts.TryStart("ana", Attempts.Block));
  }

  [Fact]
  public void ForgetsTheErrorsOfAQuietName() {
    for (var attempt = 1; attempt < Attempts.LIMIT; attempt++) Assert.True(_attempts.TryStart("ana", TimeSpan.Zero));

    Fail("ana", Attempts.Block);
  }

  [Fact]
  public void StartsOverAfterASuccess() {
    for (var attempt = 1; attempt < Attempts.LIMIT; attempt++) Assert.True(_attempts.TryStart("ana", TimeSpan.Zero));

    _attempts.Succeed("Ana");
    Fail("ana", TimeSpan.Zero);
  }

  /// <summary>Uses every attempt that a name has.</summary>
  private void Fail(string name, TimeSpan now) {
    for (var attempt = 0; attempt < Attempts.LIMIT; attempt++) Assert.True(_attempts.TryStart(name, now));
  }
}
