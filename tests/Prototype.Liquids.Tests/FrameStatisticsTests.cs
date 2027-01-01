// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Prototype.Liquids.Tests;

public sealed class FrameStatisticsTests {
  [Fact]
  public void SummarizesTheFrames() {
    var statistics = new FrameStatistics();
    for (var frame = 1; frame <= 100; frame++) statistics.Add(TimeSpan.FromMilliseconds(frame), 40);

    Assert.Equal("frames=100 p50=50.000 p95=95.000 p99=99.000 (ms) allocated=40 (bytes per frame)",
      statistics.ToString());
  }

  [Fact]
  public void NeedsAFrame()
    => Assert.Throws<InvalidOperationException>(() => new FrameStatistics().GetPercentile(0.5));
}
