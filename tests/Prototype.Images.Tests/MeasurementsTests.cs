// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Prototype.Images.Tests;

public sealed class MeasurementsTests {
  [Fact]
  public void SummarizesEachPart() {
    var measurements = new Measurements();
    for (var frame = 1; frame <= 100; frame++)
      measurements.Add(new FrameSample {
        Preparation = TimeSpan.FromMilliseconds(frame), Frame = TimeSpan.FromMilliseconds(16),
        Allocated = frame == 1 ? 50 : 0, Images = 10
      });

    var lines = measurements.ToString().Split(Environment.NewLine);
    Assert.Equal(100, measurements.Count);
    Assert.Equal("frames=100 images=10 allocated=0.5 (bytes per frame)", lines[0]);
    Assert.Contains("preparation p50=50.000 p95=95.000 p99=99.000 (ms)", lines, StringComparer.Ordinal);
    Assert.Contains("frame       p50=16.000 p95=16.000 p99=16.000 (ms)", lines, StringComparer.Ordinal);
  }

  [Fact]
  public void NeedsAFrame()
    => Assert.Throws<InvalidOperationException>(() => new Measurements().ToString());
}
