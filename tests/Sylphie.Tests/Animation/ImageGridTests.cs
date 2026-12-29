// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Drawing;
using Sylphie.Animation;

namespace Sylphie.Tests.Animation;

public sealed class ImageGridTests {
  [Theory]
  [InlineData(0, 0, 0, 0)]
  [InlineData(3, 0, 0.75f, 0)]
  [InlineData(1, 1, 0.25f, 0.5f)]
  public void DividesTheImageFromTheTopLeft(int column, int row, float x, float y)
    => Assert.Equal(new RectangleF(x, y, 0.25f, 0.5f), new ImageGrid(4, 2).GetSource(column, row));

  /// <summary>Between whole pixels, or a part would show a line of the one next to it.</summary>
  [Fact]
  public void ThePartsMeetWhereThePixelsDo() {
    const int COLUMNS = 7;
    const int PIXELS = 24;
    var grid = new ImageGrid(COLUMNS, 3);
    for (var column = 0; column < COLUMNS; column++) {
      var source = grid.GetSource(column, 2);
      Assert.Equal(column * PIXELS, source.Left * COLUMNS * PIXELS, 0.001f);
      Assert.Equal((column + 1) * PIXELS, source.Right * COLUMNS * PIXELS, 0.001f);
    }
  }

  [Theory]
  [InlineData(0, 1)]
  [InlineData(1, 0)]
  [InlineData(-2, 1)]
  [InlineData(1, -2)]
  public void NeedsColumnsAndRows(int columns, int rows)
    => Assert.Throws<ArgumentOutOfRangeException>(() => new ImageGrid(columns, rows));

  [Theory]
  [InlineData(-1, 0)]
  [InlineData(4, 0)]
  [InlineData(0, -1)]
  [InlineData(0, 2)]
  public void RefusesAPartOutside(int column, int row)
    => Assert.Throws<ArgumentOutOfRangeException>(() => new ImageGrid(4, 2).GetSource(column, row));
}
