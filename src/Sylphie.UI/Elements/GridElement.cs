// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Drawing;
using System.Numerics;

namespace Sylphie.UI.Elements;

/// <summary>Places its children in rows with the same number of columns, all of the same width.</summary>
internal sealed class GridElement(int columns, float spacing, IEnumerable<Element?> children)
  : ContainerElement(children) {
  private protected override Vector2 MeasureContent(float width) {
    var cell = 0f;
    foreach (var item in Items) cell = MathF.Max(cell, item.Measure(GetCellWidth(width)).X);

    var height = MathF.Max(0, GetRowCount() - 1) * spacing * Scale;
    for (var row = 0; row < GetRowCount(); row++) height += GetRowHeight(row);

    return new Vector2(cell * columns + spacing * Scale * (columns - 1), height);
  }

  private protected override void ArrangeContent(RectangleF area) {
    var (width, y) = (GetCellWidth(area.Width), area.Y);
    for (var row = 0; row < GetRowCount(); row++) {
      var height = GetRowHeight(row);
      for (var index = row * columns; index < Math.Min(Items.Count, (row + 1) * columns); index++)
        Items[index].Arrange(new RectangleF(area.X + index % columns * (width + spacing * Scale), y, width, height));

      y += height + spacing * Scale;
    }
  }

  private float GetCellWidth(float width)
    => MathF.Max(0, (width - spacing * Scale * (columns - 1)) / columns);

  private int GetRowCount()
    => (Items.Count + columns - 1) / columns;

  private float GetRowHeight(int row) {
    var height = 0f;
    for (var index = row * columns; index < Math.Min(Items.Count, (row + 1) * columns); index++)
      height = MathF.Max(height, Items[index].DesiredSize.Y);

    return height;
  }
}
