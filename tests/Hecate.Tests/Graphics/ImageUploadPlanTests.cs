// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Hecate.Graphics;

namespace Hecate.Tests.Graphics;

public sealed class ImageUploadPlanTests {
  private const int LEAST = ImageUploadPlan.LEAST_LIMIT;

  /// <summary>One pixel, odd sizes, rows that are aligned and not, the widest image, and some larger than a step.</summary>
  private readonly static ImageRows[] _mixed = [
    new(4, 1), new(400, 3), new(28, 61), new(256, 300), new(LEAST, 7), new(4, 2000), new(8188, 513), new(4, 1),
    new(1024, 64), new(1024, 65)
  ];

  [Theory]
  [InlineData(LEAST)]
  [InlineData(LEAST + 1)]
  [InlineData(100_003)]
  [InlineData(1 << 20)]
  [InlineData(int.MaxValue)]
  public void SendsEveryRowOnceWithinTheLimits(int limit) {
    var plan = new ImageUploadPlan(_mixed, limit);
    Assert.InRange(plan.StepSize, 1, limit);
    Assert.Equal(0, plan.Progress);
    var sent = _mixed.Select(image => new int[image.Rows]).ToArray();
    var created = new HashSet<int>();
    while (!plan.IsComplete) {
      var (before, known) = (plan.Progress, created.Count);
      var parts = plan.Next();
      Assert.NotEmpty(parts);
      var end = 0;
      foreach (var part in parts) {
        Assert.Equal(0, part.Start % ImageUploadPlan.PART_ALIGNMENT);
        Assert.InRange(part.Start, end, end + ImageUploadPlan.PART_ALIGNMENT - 1);
        // A texture exists from its first part on.
        Assert.Equal(part is { Row: 0 } && !created.Contains(part.Image), created.Add(part.Image));
        foreach (ref var count in sent[part.Image].AsSpan(part.Row, part.Rows)) count++;

        end = part.Start + ImageUploadPlan.GetPitch(_mixed[part.Image].RowSize) * part.Rows;
      }

      Assert.InRange(end, 0, plan.StepSize);
      Assert.InRange(created.Count - known, 0, ImageUploadPlan.NEW_TEXTURES);
      var isOnlyCreation = parts is [{ Rows: 0 }];
      Assert.Equal(isOnlyCreation, created.Count > known && parts.Any(part => part.Rows == 0));
      if (isOnlyCreation) { Assert.Equal(before, plan.Progress); }
      else { Assert.True(plan.Progress > before); }
    }

    Assert.Equal(1, plan.Progress);
    Assert.Equal(_mixed.Length, created.Count);
    Assert.All(sent.SelectMany(rows => rows), count => Assert.Equal(1, count));
  }

  [Fact]
  public void AnImageLargerThanAStepIsCreatedAlone() {
    var plan = new ImageUploadPlan([new ImageRows(1024, 1), new ImageRows(1024, 100), new ImageRows(4, 1)], LEAST);
    Assert.Equal([new ImagePart(0, 0, 1, 0)], plan.Next());
    Assert.Equal([new ImagePart(1, 0, 0, 0)], plan.Next());
    Assert.Equal([new ImagePart(1, 0, 64, 0)], plan.Next());
    Assert.Equal([new ImagePart(1, 64, 36, 0), new ImagePart(2, 0, 1, 36 * 1024)], plan.Next());
    Assert.True(plan.IsComplete);
  }

  /// <summary>One pixel for each row has few bytes, and takes more than a step with what completes the rows.</summary>
  [Fact]
  public void ANarrowImageCanBeLargerThanAStep() {
    var plan = new ImageUploadPlan([new ImageRows(4, 257)], LEAST);
    Assert.Equal([new ImagePart(0, 0, 0, 0)], plan.Next());
    Assert.Equal([new ImagePart(0, 0, 256, 0)], plan.Next());
    Assert.Equal([new ImagePart(0, 256, 1, 0)], plan.Next());
  }

  [Fact]
  public void AnImageThatFitsExactlyGoesAtOnce() {
    var plan = new ImageUploadPlan([new ImageRows(1024, 64)], LEAST);
    Assert.Equal([new ImagePart(0, 0, 64, 0)], plan.Next());
    Assert.True(plan.IsComplete);
  }

  /// <summary>The limit has a row of the widest image, so no valid image can stop a plan.</summary>
  [Fact]
  public void TheLeastLimitHasARowOfTheWidestImage() {
    var plan = new ImageUploadPlan([new ImageRows(LEAST, 2)], LEAST);
    Assert.Equal([new ImagePart(0, 0, 0, 0)], plan.Next());
    Assert.Equal([new ImagePart(0, 0, 1, 0)], plan.Next());
    Assert.Equal(0.5f, plan.Progress);
    Assert.Equal([new ImagePart(0, 1, 1, 0)], plan.Next());
    Assert.Equal(LEAST, plan.StepSize);
  }

  /// <summary>The space that completes the rows counts for the limit, and not for the progress.</summary>
  [Fact]
  public void TheLimitCountsWhatCompletesTheRows() {
    // Rows of 400 bytes take 512, so a step has 128 of them, and not 163.
    var plan = new ImageUploadPlan([new ImageRows(400, 3), new ImageRows(400, 197)], LEAST);
    Assert.Equal([new ImagePart(0, 0, 3, 0)], plan.Next());
    Assert.Equal(3 / 200f, plan.Progress);
    plan.Next();
    Assert.Equal([new ImagePart(1, 0, 128, 0)], plan.Next());
  }

  [Fact]
  public void AStepCreatesFewTextures() {
    var plan = new ImageUploadPlan(Enumerable.Repeat(new ImageRows(4, 1), 10), LEAST);
    Assert.Equal([0, 512, 1024, 1536], plan.Next().Select(part => part.Start));
    List<int> others = [];
    while (!plan.IsComplete) others.Add(plan.Next().Count);

    Assert.Equal([4, 2], others);
  }

  /// <summary>What is left of a step has a part of the next image, even when its start has to be aligned.</summary>
  [Fact]
  public void AnImageThatDoesNotFitInTheRestIsDivided() {
    var plan = new ImageUploadPlan([new ImageRows(1024, 60), new ImageRows(1024, 20)], LEAST);
    Assert.Equal([new ImagePart(0, 0, 60, 0), new ImagePart(1, 0, 4, 60 * 1024)], plan.Next());
    Assert.Equal([new ImagePart(1, 4, 16, 0)], plan.Next());
    Assert.True(plan.IsComplete);
  }

  /// <summary>A texture that only fits in the next step counts there.</summary>
  [Fact]
  public void AFullStepLeavesTheTextureToTheNextOne() {
    var plan = new ImageUploadPlan([new ImageRows(1024, 64), .. Enumerable.Repeat(new ImageRows(4, 1), 5)], LEAST);
    Assert.Single(plan.Next());
    Assert.Equal(ImageUploadPlan.NEW_TEXTURES, plan.Next().Count);
    Assert.Single(plan.Next());
  }

  [Fact]
  public void AnEmptyPlanIsComplete() {
    var plan = new ImageUploadPlan([], LEAST);
    Assert.True(plan.IsComplete);
    Assert.Equal((1, 0), (plan.Progress, plan.StepSize));
    Assert.Empty(plan.Next());
  }

  [Fact]
  public void CountsMoreThanAnIntegerCanHold() {
    var plan = new ImageUploadPlan(Enumerable.Repeat(new ImageRows(LEAST, 16384), 4), 1 << 30);
    Assert.Equal(1 << 30, plan.StepSize);
    plan.Next();
    Assert.Equal(0.25f, plan.Progress);
  }

  [Fact]
  public void NeedsALimitThatHasARow()
    => Assert.Throws<ArgumentOutOfRangeException>(() => new ImageUploadPlan([new ImageRows(4, 1)], LEAST - 1));
}
