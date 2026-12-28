// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Sylphie.Graphics;

namespace Sylphie.Tests.Graphics;

public sealed class UploadPlanTests {
  [Theory]
  [InlineData(4)]
  [InlineData(7)]
  [InlineData(64)]
  [InlineData(100)]
  [InlineData(1000)]
  [InlineData(int.MaxValue)]
  public void SendsEveryByteOnceWithinTheLimit(int limit) {
    int[] sizes = [120, 12, 400, 24, 40, 4];
    var sent = sizes.Select(size => new int[size]).ToArray();
    var plan = new UploadPlan(sizes, limit);
    Assert.InRange(plan.StepSize, UploadPlan.ALIGNMENT, limit);
    Assert.Equal(0, plan.Progress);
    while (!plan.IsComplete) {
      var before = plan.Progress;
      var end = 0;
      foreach (var part in plan.Next()) {
        Assert.Equal(end, part.Start);
        Assert.Equal((0, 0), (part.Offset % UploadPlan.ALIGNMENT, part.Length % UploadPlan.ALIGNMENT));
        foreach (ref var count in sent[part.Buffer].AsSpan(part.Offset, part.Length)) count++;

        end += part.Length;
      }

      Assert.InRange(end, 1, plan.StepSize);
      Assert.True(plan.Progress > before);
    }

    Assert.Equal(1, plan.Progress);
    Assert.All(sent.SelectMany(counts => counts), count => Assert.Equal(1, count));
  }

  [Fact]
  public void OnlyTheLastStepIsNotFull() {
    var plan = new UploadPlan([100, 60, 52], 50);
    List<int> steps = [];
    while (!plan.IsComplete) steps.Add(plan.Next().Sum(part => part.Length));

    Assert.Equal([48, 48, 48, 48, 20], steps);
  }

  [Fact]
  public void AStepCanHaveManyBuffers() {
    var plan = new UploadPlan([40, 12, 80], 60);
    Assert.Equal([new UploadPart(0, 0, 40, 0), new UploadPart(1, 0, 12, 40), new UploadPart(2, 0, 8, 52)], plan.Next());
    Assert.Equal([new UploadPart(2, 8, 60, 0)], plan.Next());
  }

  /// <summary>Creating a buffer takes time whatever its size, so the bytes alone do not limit a step.</summary>
  [Fact]
  public void AStepStartsFewBuffers() {
    var plan = new UploadPlan([1000, .. Enumerable.Repeat(4, 20)], 900);
    List<int> started = [];
    while (!plan.IsComplete) started.Add(plan.Next().Count(part => part.Offset == 0));

    // The second step begins with the rest of a buffer that already exists.
    Assert.Equal([1, 8, 8, 4], started);
  }

  [Fact]
  public void AnEmptyPlanIsComplete() {
    var plan = new UploadPlan([], 100);
    Assert.True(plan.IsComplete);
    Assert.Equal(1, plan.Progress);
    Assert.Empty(plan.Next());
  }

  [Fact]
  public void CountsMoreThanAnIntegerCanHold() {
    var plan = new UploadPlan([2_000_000_000, 2_000_000_000], 1_000_000_000);
    Assert.Equal(4_000_000_000, plan.Total);
    plan.Next();
    Assert.Equal(0.25f, plan.Progress);
  }

  [Fact]
  public void NeedsALimitThatAllowsAPart()
    => Assert.Throws<ArgumentOutOfRangeException>(() => new UploadPlan([40], UploadPlan.ALIGNMENT - 1));
}
