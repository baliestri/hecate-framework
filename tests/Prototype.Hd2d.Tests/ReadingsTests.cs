// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Prototype.Hd2d.Tests;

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
    _readings.Add(CreateSample(1, 1500));
    _readings.Add(CreateSample(3, 4500));
    Assert.Equal(("2.00 ms", "3.0 kB/frame", "130.0 ms"),
      (_readings.Preparation.Value, _readings.Allocated.Value, _readings.Frame.Value));
    // The next one starts from nothing.
    _readings.Add(CreateSample(5, 0));
    _readings.Add(CreateSample(5, 0));
    Assert.Equal(("5.00 ms", "0 B/frame"), (_readings.Preparation.Value, _readings.Allocated.Value));

    static FrameSample CreateSample(double milliseconds, long allocated) {
      return new FrameSample {
        Preparation = TimeSpan.FromMilliseconds(milliseconds), Allocated = allocated,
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
    AddFrames(new FrameSample { Preparation = TimeSpan.FromMilliseconds(1.234) }, 0.3, 1);
    var text = _readings.Preparation.Value;
    AddFrames(new FrameSample { Preparation = TimeSpan.FromMilliseconds(1.231) }, 0.3, 1);
    Assert.Same(text, _readings.Preparation.Value);
    AddFrames(new FrameSample { Preparation = TimeSpan.FromMilliseconds(1.25) }, 0.3, 1);
    Assert.Equal("1.25 ms", _readings.Preparation.Value);
  }

  [Fact]
  public void AllocatesNothingWhileTheNumbersStay() {
    var sample = new FrameSample { Preparation = TimeSpan.FromMilliseconds(1), Alive = 10 };
    AddFrames(sample, 0.3, 10);
    var least = long.MaxValue;
    // One measurement can include an allocation that the readings did not make. Theirs would be in every round.
    for (var round = 0; round < 10; round++) {
      var before = GC.GetAllocatedBytesForCurrentThread();
      AddFrames(sample, 0.3, 100);
      least = Math.Min(least, GC.GetAllocatedBytesForCurrentThread() - before);
    }

    Assert.Equal(0, least);
  }

  private void AddFrames(FrameSample sample, double seconds, int count) {
    for (var frame = 0; frame < count; frame++) _readings.Add(sample with { Frame = TimeSpan.FromSeconds(seconds) });
  }
}
