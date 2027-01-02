// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Hecate.Graphics;

namespace Hecate.Tests.Graphics;

public sealed class SetupPlanTests {
  private readonly List<int> _done = [];
  private TimeSpan _now;

  [Fact]
  public void StopsWhenTheTimeIsOver() {
    var plan = Create(4, 5);
    Assert.True(plan.Advance(TimeSpan.FromMilliseconds(8)));
    Assert.Equal([0, 1], _done);
    Assert.Equal(0.5f, plan.Progress);
  }

  [Fact]
  public void DoesOneStepWhenThereIsNoTime() {
    var plan = Create(3, 5);
    Assert.True(plan.Advance(TimeSpan.Zero));
    Assert.Equal([0], _done);
  }

  [Fact]
  public void DoesEveryStepOnceAndInOrder() {
    var plan = Create(3, 5);
    while (plan.Advance(TimeSpan.Zero)) Assert.False(plan.IsComplete);

    Assert.True(plan.IsComplete);
    Assert.Equal(1, plan.Progress);
    Assert.False(plan.Advance(TimeSpan.MaxValue));
    Assert.Equal([0, 1, 2], _done);
  }

  [Fact]
  public void DoesEverythingAtOnceWithoutALimit() {
    Assert.False(Create(20, 1000).Advance(TimeSpan.MaxValue));
    Assert.Equal(20, _done.Count);
  }

  [Fact]
  public void DoesNotGoOnAfterAStepFails() {
    var plan = new SetupPlan([() => throw new InvalidOperationException("Broken."), () => _done.Add(1)], () => _now);
    Assert.Throws<InvalidOperationException>(() => plan.Advance(TimeSpan.MaxValue));
    Assert.False(plan.IsComplete);
    Assert.Throws<InvalidOperationException>(() => plan.Advance(TimeSpan.MaxValue));
    Assert.Empty(_done);
  }

  private SetupPlan Create(int steps, int milliseconds)
    => new([
      .. Enumerable.Range(0, steps).Select(step => (Action)(() =>
      {
        _done.Add(step);
        _now += TimeSpan.FromMilliseconds(milliseconds);
      }))
    ], () => _now);
}
