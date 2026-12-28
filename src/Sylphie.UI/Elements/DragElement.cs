// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Drawing;
using System.Numerics;

namespace Sylphie.UI.Elements;

/// <summary>Places the center of what is being dragged at a point of the window.</summary>
internal sealed class DragElement : ContainerElement {
  private Vector2 _point;

  internal DragElement(Func<Vector2> point, Element content) : base([content])
    => AddSlot(Bind.EachFrame(point), value =>
    {
      _point = value;
      InvalidateArrange();
    });

  private protected override Vector2 MeasureContent(float width) {
    foreach (var item in Items) item.Measure(Screen!.Size.X);

    return Vector2.Zero;
  }

  private protected override void ArrangeContent(RectangleF area) {
    foreach (var item in Items) {
      var size = item.DesiredSize;
      var position = _point - size / 2;
      item.Arrange(new RectangleF(position.X, position.Y, size.X, size.Y));
    }
  }
}
