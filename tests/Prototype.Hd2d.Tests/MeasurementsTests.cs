// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Prototype.Hd2d.Tests;

public sealed class MeasurementsTests {
  /// <summary>The names at the start of the lines are the ones that eng/measure.py reads.</summary>
  [Fact]
  public void SummarizesTheFrames() {
    var measurements = new Measurements();
    for (var frame = 1; frame <= 100; frame++)
      measurements.Add(new FrameSample {
        Preparation = TimeSpan.FromMilliseconds(frame), Frame = TimeSpan.FromMilliseconds(16),
        Allocated = frame == 1 ? 50 : 0, Alive = frame * 2
      });

    var lines = measurements.ToString().Split(Environment.NewLine);
    Assert.Equal(100, measurements.Count);
    Assert.Equal("frames=100 particles=101 allocated=0.5 sent=0 (bytes per frame)", lines[0]);
    Assert.Equal("draws: meshes=0 billboards=0 effects=0 overlay=0", lines[1]);
    Assert.Equal("preparation p50=50.000 p95=95.000 p99=99.000 (ms)", lines[2]);
    Assert.Equal("frame       p50=16.000 p95=16.000 p99=16.000 (ms)", lines[3]);
  }

  [Fact]
  public void NeedsAFrame()
    => Assert.Throws<InvalidOperationException>(() => new Measurements().ToString());
}
