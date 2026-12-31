// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Prototype.Hd2d.Tests;

public sealed class ViewsTests {
  private const float EIGHTH = MathF.PI / 4;

  /// <summary>Who looks to +X, seen by a camera at +Z, looks to the right of the screen.</summary>
  [Theory]
  [InlineData(0, View.Front, false)]
  [InlineData(1, View.FrontSide, false)]
  [InlineData(2, View.Side, false)]
  [InlineData(3, View.BackSide, false)]
  [InlineData(4, View.Back, false)]
  [InlineData(5, View.BackSide, true)]
  [InlineData(6, View.Side, true)]
  [InlineData(7, View.FrontSide, true)]
  public void EachDirectionHasItsDrawingInTheFourViews(int eighths, View view, bool isMirrored) {
    for (var quarter = 0; quarter < 4; quarter++) {
      var yaw = EIGHTH + quarter * MathF.PI / 2;
      Assert.Equal((view, isMirrored), Views.GetView(Views.GetDirection(yaw + eighths * EIGHTH, yaw)));
      // Whole turns change nothing.
      Assert.Equal(eighths, Views.GetDirection(yaw + eighths * EIGHTH - MathF.Tau * 3, yaw));
      Assert.Equal(eighths, Views.GetDirection(yaw + eighths * EIGHTH + MathF.Tau * 3, yaw));
    }
  }

  /// <summary>A whole turn of the camera shows the eight, one after the other, each one only once.</summary>
  [Fact]
  public void ATurnShowsEachDirectionOnce() {
    int? current = null;
    var shown = new List<int>();
    for (var step = 0; step < 3600; step++) {
      var direction = Views.GetDirection(0, step * MathF.Tau / 3600, current);
      if (direction != current) { shown.Add(direction); }

      current = direction;
    }

    Assert.Equal([0, 7, 6, 5, 4, 3, 2, 1, 0], shown);
  }

  /// <summary>Between two directions, small changes keep the one that is there.</summary>
  [Theory]
  [InlineData(0, 1)]
  [InlineData(3, 4)]
  [InlineData(7, 0)]
  public void StaysNearTheLimitOfTwoDirections(int first, int second) {
    var limit = (first + 0.5f) * EIGHTH;
    foreach (var current in new[] { first, second })
      for (var shake = -0.05f; shake <= 0.05f; shake += 0.01f)
        Assert.Equal(current, Views.GetDirection(limit + shake, 0, current));

    Assert.Equal(second, Views.GetDirection(limit + 0.2f, 0, first));
    Assert.Equal(first, Views.GetDirection(limit - 0.2f, 0, second));
  }
}
