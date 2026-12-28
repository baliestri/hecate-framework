// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Prototype.Lighting.Tests;

public sealed class FrameStatisticsTests {
  [Fact]
  public void UsesTheNearestRank() {
    var statistics = new FrameStatistics();
    for (var value = 100; value >= 1; value--) statistics.Add(TimeSpan.FromMilliseconds(value));

    Assert.Equal(100, statistics.Count);
    Assert.Equal(TimeSpan.FromMilliseconds(50), statistics.GetPercentile(0.5));
    Assert.Equal(TimeSpan.FromMilliseconds(95), statistics.GetPercentile(0.95));
    Assert.Equal(TimeSpan.FromMilliseconds(100), statistics.GetPercentile(1));
  }

  [Fact]
  public void RejectsEmptySamples()
    => Assert.Throws<InvalidOperationException>(() => new FrameStatistics().GetPercentile(0.95));
}
