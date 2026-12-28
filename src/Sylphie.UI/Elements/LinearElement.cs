// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Drawing;
using System.Numerics;

namespace Sylphie.UI.Elements;

/// <summary>Places its children in a column or in a row.</summary>
internal class LinearElement(bool isColumn, float spacing, IEnumerable<Element?> children)
  : ContainerElement(children) {
  private protected virtual float Spacing => spacing;

  private protected override Vector2 MeasureContent(float width) {
    var gaps = GetGaps();
    var size = isColumn ? new Vector2(0, gaps) : new Vector2(gaps, 0);
    foreach (var item in Items)
      if (isColumn || item.GrowWeight == 0) { Add(item.Measure(MathF.Max(0, isColumn ? width : width - size.X))); }

    // In a row, who grows can only use the width that the others left.
    var (rest, weight) = (MathF.Max(0, width - size.X), GetWeight());
    if (!isColumn) {
      foreach (var item in Items)
        if (item.GrowWeight > 0) { Add(item.Measure(rest * item.GrowWeight / weight)); }
    }

    return size;

    void Add(Vector2 item) {
      size = isColumn
        ? new Vector2(MathF.Max(size.X, item.X), size.Y + item.Y)
        : new Vector2(size.X + item.X, MathF.Max(size.Y, item.Y));
    }
  }

  private protected override void ArrangeContent(RectangleF area) {
    var rest = (isColumn ? area.Height : area.Width) - GetGaps();
    foreach (var item in Items) rest -= isColumn ? item.DesiredSize.Y : item.DesiredSize.X;

    var share = MathF.Max(0, rest) / MathF.Max(GetWeight(), float.Epsilon);
    var position = isColumn ? area.Y : area.X;
    foreach (var item in Items) {
      var length = (isColumn ? item.DesiredSize.Y : item.DesiredSize.X) +
                   (item.GrowWeight > 0 ? share * item.GrowWeight : 0);
      item.Arrange(isColumn
        ? area with { Y = position, Height = length }
        : area with { X = position, Width = length });
      position += length + Spacing * Scale;
    }
  }

  private float GetGaps()
    => MathF.Max(0, Items.Count - 1) * Spacing * Scale;

  private float GetWeight() {
    var weight = 0f;
    foreach (var item in Items) weight += item.GrowWeight;

    return weight;
  }
}
