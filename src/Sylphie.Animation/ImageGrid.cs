// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Drawing;

namespace Sylphie.Animation;

/// <summary>Image that is divided into parts of the same size, side by side.</summary>
public sealed class ImageGrid {
  private readonly int _columns;
  private readonly int _rows;

  /// <summary>Divides an image.</summary>
  /// <param name="columns">Parts from the left to the right.</param>
  /// <param name="rows">Parts from the top to the bottom.</param>
  /// <exception cref="ArgumentOutOfRangeException">There is less than one column or row.</exception>
  public ImageGrid(int columns, int rows) {
    ArgumentOutOfRangeException.ThrowIfLessThan(columns, 1);
    ArgumentOutOfRangeException.ThrowIfLessThan(rows, 1);
    _columns = columns;
    _rows = rows;
  }

  /// <summary>Returns a part of the image, from (0, 0) at the top left to (1, 1) at the bottom right.</summary>
  /// <param name="column">Column of the part, from 0 at the left.</param>
  /// <param name="row">Row of the part, from 0 at the top.</param>
  /// <exception cref="ArgumentOutOfRangeException">The part is outside the image.</exception>
  public RectangleF GetSource(int column, int row) {
    ArgumentOutOfRangeException.ThrowIfNegative(column);
    ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(column, _columns);
    ArgumentOutOfRangeException.ThrowIfNegative(row);
    ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(row, _rows);
    return new RectangleF((float)column / _columns, (float)row / _rows, 1f / _columns, 1f / _rows);
  }
}
