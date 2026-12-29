// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Prototype.Particles.Tests;

public sealed class MeasurementsTests {
  [Fact]
  public void SummarizesEachPart() {
    var measurements = new Measurements();
    for (var frame = 1; frame <= 100; frame++)
      measurements.Add(TimeSpan.FromMilliseconds(frame), TimeSpan.FromMilliseconds(2), TimeSpan.FromMilliseconds(16),
        frame == 1 ? 50 : 0, 10, default);

    var lines = measurements.ToString().Split(Environment.NewLine);
    Assert.Equal(100, measurements.Count);
    Assert.Equal("frames=100 alive=10 allocated=0.5 (bytes per frame)", lines[0]);
    Assert.Contains("simulation p50=50.000 p95=95.000 p99=99.000 (ms)", lines, StringComparer.Ordinal);
    Assert.Contains("extraction p50=2.000 p95=2.000 p99=2.000 (ms)", lines, StringComparer.Ordinal);
    Assert.Contains("frame      p50=16.000 p95=16.000 p99=16.000 (ms)", lines, StringComparer.Ordinal);
  }

  [Fact]
  public void NeedsAFrame()
    => Assert.Throws<InvalidOperationException>(() => new Measurements().ToString());
}
