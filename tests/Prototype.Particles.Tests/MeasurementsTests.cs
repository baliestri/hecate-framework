// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Prototype.Particles.Tests;

public sealed class MeasurementsTests {
  [Fact]
  public void SummarizesEachPart() {
    var measurements = new Measurements();
    for (var frame = 1; frame <= 100; frame++)
      measurements.Add(new FrameSample {
        Simulation = TimeSpan.FromMilliseconds(frame), Extraction = TimeSpan.FromMilliseconds(2),
        Interface = TimeSpan.FromMilliseconds(3), Frame = TimeSpan.FromMilliseconds(16),
        Allocated = frame == 1 ? 50 : 0, TotalAllocated = 40, Alive = 10
      });

    var lines = measurements.ToString().Split(Environment.NewLine);
    Assert.Equal(100, measurements.Count);
    Assert.Equal("frames=100 alive=10", lines[0]);
    Assert.Equal("allocated: without the interface=0.5 total=40.0 (bytes per frame)", lines[1]);
    Assert.Contains("simulation p50=50.000 p95=95.000 p99=99.000 (ms)", lines, StringComparer.Ordinal);
    Assert.Contains("extraction p50=2.000 p95=2.000 p99=2.000 (ms)", lines, StringComparer.Ordinal);
    Assert.Contains("interface  p50=3.000 p95=3.000 p99=3.000 (ms)", lines, StringComparer.Ordinal);
    Assert.Contains("frame      p50=16.000 p95=16.000 p99=16.000 (ms)", lines, StringComparer.Ordinal);
  }

  [Fact]
  public void NeedsAFrame()
    => Assert.Throws<InvalidOperationException>(() => new Measurements().ToString());
}
