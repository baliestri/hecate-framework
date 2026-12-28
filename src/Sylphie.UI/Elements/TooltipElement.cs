// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Drawing;
using System.Numerics;

namespace Sylphie.UI.Elements;

/// <summary>Places the content of a tooltip over its element, or under it where there is no space.</summary>
internal sealed class TooltipElement : ContainerElement {
  /// <summary>Distance to the element.</summary>
  private const float GAP = 8;

  private RectangleF _owner;

  internal TooltipElement(Element owner, Element content) : base([content])
    => AddSlot(Bind.EachFrame(() => owner.Area), area =>
    {
      _owner = area;
      InvalidateArrange();
    });

  private protected override Vector2 MeasureContent(float width) {
    foreach (var item in Items) item.Measure(Screen!.Size.X);

    return Vector2.Zero;
  }

  private protected override void ArrangeContent(RectangleF area) {
    var window = Screen!.Size;
    foreach (var item in Items) {
      var size = item.DesiredSize;
      var top = _owner.Top - GAP * Scale - size.Y;
      if (top < 0) { top = _owner.Bottom + GAP * Scale; }

      var position = Vector2.Max(Vector2.Zero,
        Vector2.Min(new Vector2(_owner.X + (_owner.Width - size.X) / 2, top), window - size));
      item.Arrange(new RectangleF(position.X, position.Y, size.X, size.Y));
    }
  }
}
