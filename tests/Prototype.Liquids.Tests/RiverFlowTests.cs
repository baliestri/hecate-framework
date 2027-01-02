// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Prototype.Liquids.Tests;

public sealed class RiverFlowTests {
  private const float STEP = 1 / 60f;
  private readonly RiverFlow _flow = new(1.5f, 10);

  [Fact]
  public void StartsAtItsSpeed() {
    Assert.Equal((1.5f, 10), (_flow.Current, _flow.Shift));
    _flow.Update(2);
    Assert.Equal(13, _flow.Shift, 0.0001);
  }

  /// <summary>It slows down, stays still, and runs again, and never goes back or jumps.</summary>
  [Fact]
  public void StopsAndRunsAgainLittleByLittle() {
    _flow.IsStopped = true;
    Run(4);
    Assert.Equal(0, _flow.Current);
    var still = _flow.Shift;
    Run(1);
    Assert.Equal(still, _flow.Shift);
    Assert.InRange(still, 10.5, 13);
    _flow.IsStopped = false;
    Run(4);
    Assert.Equal(1.5f, _flow.Current);
  }

  [Fact]
  public void GoesToAnotherSpeed() {
    _flow.Speed = 3;
    Run(0.5f);
    Assert.InRange(_flow.Current, 1.6f, 2.9f);
    Run(4);
    Assert.Equal(3, _flow.Current);
    _flow.Speed = 0;
    Run(6);
    Assert.Equal(0, _flow.Current);
  }

  [Fact]
  public void StaysWhereItIsWithoutTime() {
    _flow.IsStopped = true;
    _flow.Update(0);
    Assert.Equal((1.5f, 10), (_flow.Current, _flow.Shift));
  }

  /// <summary>Two weeks later, each frame of a float would go too far or nowhere.</summary>
  [Fact]
  public void GoesAsFarAfterManyDays() {
    var late = new RiverFlow(1.5f, 2_000_000);
    late.Update(STEP);
    Assert.Equal(1.5 * STEP, late.Shift - 2_000_000, 0.000001);
  }

  private void Run(float seconds) {
    for (var step = 0; step < seconds / STEP; step++) {
      var (speed, shift) = (_flow.Current, _flow.Shift);
      _flow.Update(STEP);
      Assert.InRange(MathF.Abs(_flow.Current - speed), 0, 0.05f);
      Assert.InRange(_flow.Shift - shift, 0, 3 * STEP + 0.0001);
    }
  }
}
