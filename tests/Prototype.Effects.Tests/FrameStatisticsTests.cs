// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Prototype.Effects.Tests;

public sealed class FrameStatisticsTests {
  [Fact]
  public void UsesTheNearestRank() {
    var statistics = new FrameStatistics();
    for (var value = 100; value >= 1; value--) statistics.Add(TimeSpan.FromMilliseconds(value));

    Assert.Equal(100, statistics.Count);
    Assert.Equal((50, 95, 99), statistics.GetPercentiles());
  }

  [Fact]
  public void RejectsEmptySamples()
    => Assert.Throws<InvalidOperationException>(() => new FrameStatistics().GetPercentiles());
}
