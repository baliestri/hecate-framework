// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Drawing;
using System.Numerics;

namespace Sylphie.UI.Elements;

/// <summary>Places its child over a point of the window.</summary>
internal sealed class PointElement : ContainerElement {
  private Vector2? _point;

  internal PointElement(Binding<Vector2?> point, Element child) : base([child])
    => AddSlot(point, value =>
    {
      _point = value;
      InvalidateArrange();
    });

  internal override void CollectControls(List<Element> controls) {
    if (_point is not null) { base.CollectControls(controls); }
  }

  internal override void Draw(Canvas canvas) {
    if (_point is not null) { base.Draw(canvas); }
  }

  private protected override Element? FindInside(Vector2 point)
    => _point is null ? null : base.FindInside(point);

  private protected override Vector2 MeasureContent(float width) {
    foreach (var item in Items) item.Measure(Screen!.Size.X);

    return Vector2.Zero;
  }

  private protected override void ArrangeContent(RectangleF area) {
    if (_point is not { } point) { return; }

    foreach (var item in Items) {
      var size = item.DesiredSize;
      var position = Vector2.Max(Vector2.Zero,
        Vector2.Min(point - size with { X = size.X / 2 }, Screen!.Size - size));
      item.Arrange(new RectangleF(position.X, position.Y, size.X, size.Y));
    }
  }
}
