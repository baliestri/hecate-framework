// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Prototype.Particles.Tests;

public sealed class ReadingsTests {
  private readonly Readings _readings = new();

  [Fact]
  public void ShowsNothingBeforeTheFirstPeriod() {
    AddFrames(new FrameSample { Alive = 5 }, 0.05, 4);
    Assert.Equal("-", _readings.Alive.Value);
    AddFrames(new FrameSample { Alive = 5 }, 0.05, 2);
    Assert.Equal("5", _readings.Alive.Value);
  }

  [Fact]
  public void AveragesAPeriod() {
    _readings.Add(CreateSample(1, 100, 1500));
    _readings.Add(CreateSample(3, 300, 4500));
    Assert.Equal(("2.00 ms", "200 B/frame", "3.0 kB/frame"),
      (_readings.Simulation.Value, _readings.Allocated.Value, _readings.TotalAllocated.Value));
    // The next one starts from nothing.
    _readings.Add(CreateSample(5, 0, 0));
    _readings.Add(CreateSample(5, 0, 0));
    Assert.Equal(("5.00 ms", "0 B/frame", "0 B/frame"),
      (_readings.Simulation.Value, _readings.Allocated.Value, _readings.TotalAllocated.Value));

    static FrameSample CreateSample(double milliseconds, long allocated, long total) {
      return new FrameSample {
        Simulation = TimeSpan.FromMilliseconds(milliseconds), Allocated = allocated, TotalAllocated = total,
        Frame = TimeSpan.FromMilliseconds(130)
      };
    }
  }

  [Fact]
  public void NeverSaysZeroWhenSomethingWasAllocated() {
    AddFrames(default, 0.01, 24);
    AddFrames(new FrameSample { Allocated = 8 }, 0.02, 1);
    Assert.Equal("under 1 B/frame", _readings.Allocated.Value);
  }

  [Fact]
  public void TheTextOnlyChangesWithTheNumberInIt() {
    AddFrames(new FrameSample { Simulation = TimeSpan.FromMilliseconds(1.234) }, 0.3, 1);
    var text = _readings.Simulation.Value;
    AddFrames(new FrameSample { Simulation = TimeSpan.FromMilliseconds(1.231) }, 0.3, 1);
    Assert.Same(text, _readings.Simulation.Value);
    AddFrames(new FrameSample { Simulation = TimeSpan.FromMilliseconds(1.25) }, 0.3, 1);
    Assert.Equal("1.25 ms", _readings.Simulation.Value);
  }

  [Fact]
  public void AllocatesNothingWhileTheNumbersStay() {
    var sample = new FrameSample { Simulation = TimeSpan.FromMilliseconds(1), Alive = 10 };
    AddFrames(sample, 0.3, 10);
    var before = GC.GetAllocatedBytesForCurrentThread();
    AddFrames(sample, 0.3, 100);
    Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
  }

  private void AddFrames(FrameSample sample, double seconds, int count) {
    for (var frame = 0; frame < count; frame++) _readings.Add(sample with { Frame = TimeSpan.FromSeconds(seconds) });
  }
}
