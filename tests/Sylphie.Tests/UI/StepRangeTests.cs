// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Globalization;
using Sylphie.UI;

namespace Sylphie.Tests.UI;

public sealed class StepRangeTests {
  [Theory]
  [InlineData(0.05f, 20)]
  [InlineData(0.1f, 10)]
  [InlineData(0.01f, 100)]
  [InlineData(0.001f, 1000)]
  public void ManyStepsDoNotAddUpErrors(float step, int count) {
    var range = StepRange.Create(0, 1, step);
    var value = 0f;
    for (var index = 1; index <= count; index++) {
      value = (float)range.GetNext(value, 1);
      // The number that someone would write, such as 0.15 and not 0.150000006.
      var expected = float.Parse(((decimal)index / count).ToString(CultureInfo.InvariantCulture),
        CultureInfo.InvariantCulture);
      Assert.Equal(expected, value);
    }

    for (var index = count - 1; index >= 0; index--) value = (float)range.GetNext(value, -1);

    Assert.Equal(0, value);
  }

  [Fact]
  public void TheLastStepIsShorterWhenTheRangeIsNotDivisible() {
    var range = new StepRange(0, 10, 3);
    Assert.Equal([3, 6, 9, 10, 10], Walk(range, 0, 1, 5));
    Assert.Equal([9, 6, 3, 0, 0], Walk(range, 10, -1, 5));
    Assert.Equal([0, 3, 9, 9, 10, 10],
      new[] { 1.4, 1.6, 9, 9.4, 9.6, 12 }.Select(range.GetNearest));
  }

  [Fact]
  public void AStepLargerThanTheRangeGoesToTheLimits() {
    var range = new StepRange(0, 1, 1_000_000);
    Assert.Equal([1, 1], Walk(range, 0, 1, 2));
    Assert.Equal([0, 0], Walk(range, 1, -1, 2));
  }

  [Fact]
  public void AValueBetweenTwoStepsGoesToTheNextOne() {
    var range = new StepRange(0, 1, 0.25);
    Assert.Equal(0.5, range.GetNext(0.3, 1));
    Assert.Equal(0.25, range.GetNext(0.3, -1));
  }

  [Theory]
  [InlineData(-5, 2)]
  [InlineData(50, 10)]
  [InlineData(5, 5)]
  [InlineData(double.NaN, 2)]
  [InlineData(double.PositiveInfinity, 10)]
  [InlineData(double.NegativeInfinity, 2)]
  public void ValuesOutsideGoToTheClosestLimit(double value, double expected)
    => Assert.Equal(expected, new StepRange(2, 10, 1).Limit(value));

  [Fact]
  public void AValueOutsideMovesFromTheLimit() {
    var range = new StepRange(2, 10, 1);
    Assert.Equal(9, range.GetNext(50, -1));
    Assert.Equal(10, range.GetNext(50, 1));
    Assert.Equal(3, range.GetNext(double.NaN, 1));
  }

  [Fact]
  public void HandlesTheLargestWholeNumbers() {
    var range = new StepRange(int.MinValue, int.MaxValue, 1);
    Assert.Equal(int.MaxValue - 1, range.GetNext(int.MaxValue, -1));
    Assert.Equal(int.MinValue + 1, range.GetNext(int.MinValue, 1));
    Assert.Equal(1, range.GetNext(0, 1));
  }

  private static double[] Walk(StepRange range, double value, int direction, int count)
    => [.. Enumerable.Range(0, count).Select(_ => value = range.GetNext(value, direction))];
}
