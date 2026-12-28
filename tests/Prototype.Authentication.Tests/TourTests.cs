// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Prototype.Authentication.Tests;

public sealed class TourTests {
  private readonly List<string> _lines = [];

  [Fact]
  public void EverythingGoesAsExpectedAndIsSaidInTheSameWay() {
    Assert.True(new Tour(_lines.Add, TimeSpan.FromSeconds(20)).Run(), string.Join('\n', _lines));
    var again = new List<string>();
    Assert.True(new Tour(again.Add, TimeSpan.FromSeconds(20)).Run(), string.Join('\n', again));
    Assert.Equal(_lines, again, StringComparer.Ordinal);
    Assert.DoesNotContain(_lines, line => line.Contains("FAILED", StringComparison.Ordinal));
    Assert.Equal("Everything went as expected.", _lines[^1]);
  }

  [Fact]
  public void StopsAtTheFirstProblem() {
    Assert.False(new Tour(_lines.Add, TimeSpan.Zero).Run());
    Assert.Contains("FAILED", _lines[^1], StringComparison.Ordinal);
    Assert.Single(_lines, line => line.Contains("FAILED", StringComparison.Ordinal));
  }
}
