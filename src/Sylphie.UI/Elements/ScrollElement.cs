// Copyright (c) Bruno Sales <me@baliestri.dev>. All rights reserved.
// See the LICENSE file in the repository root for full license text.

using System.Drawing;
using System.Numerics;

namespace Sylphie.UI.Elements;

/// <summary>Shows a part of a content that may be taller than the space.</summary>
internal sealed class ScrollElement(Element content) : ContainerElement([content]) {
  private float _offset;

  /// <summary>Part of the window where the content appears.</summary>
  internal RectangleF Viewport { get; private set; }

  /// <summary>The wheel works over any part of it, even between the elements inside.</summary>
  private protected override bool IsSolid => true;

  /// <summary>Returns the scroll closest to an element, which may be the element itself, or null.</summary>
  internal static ScrollElement? FindAround(Element? element) {
    while (element is not (null or ScrollElement)) element = element.Parent;

    return element as ScrollElement;
  }

  /// <summary>Moves the content and returns whether there was more to show in that direction.</summary>
  internal bool Move(float distance) {
    var offset = Limit(_offset + distance);
    if (offset.Equals(_offset)) { return false; }

    _offset = offset;
    InvalidateArrange();
    return true;
  }

  /// <summary>Moves the content only as much as needed to show an area, and returns where the area goes.</summary>
  /// <param name="area">Area on the window.</param>
  /// <param name="isFirst">Whether to show what comes before the area too, as long as the area stays visible.</param>
  /// <param name="isLast">Whether to show what comes after the area too, as long as the area stays visible.</param>
  internal RectangleF Reveal(RectangleF area, bool isFirst, bool isLast) {
    var previous = _offset;
    var (top, bottom) = (area.Top - Viewport.Top + previous, area.Bottom - Viewport.Top + previous);
    var wanted = isFirst ? 0 : isLast ? float.PositiveInfinity : previous;
    wanted = MathF.Min(MathF.Max(Limit(wanted), bottom - Viewport.Height), top);
    Move(wanted - previous);
    return area with { Y = area.Y + previous - _offset };
  }

  private protected override Vector2 MeasureContent(float width) {
    var size = Vector2.Zero;
    foreach (var item in Items) size = Vector2.Max(size, item.Measure(width));

    // Who grows in a column takes what is left, not what the content wants.
    return GrowWeight > 0 ? size with { Y = 0 } : size;
  }

  private protected override void ArrangeContent(RectangleF area) {
    Viewport = area;
    _offset = Limit(_offset);
    foreach (var item in Items)
      item.Arrange(area with { Y = area.Y - _offset, Height = MathF.Max(area.Height, item.DesiredSize.Y) });
  }

  private protected override void DrawContent(Canvas canvas) {
    canvas.PushClip(Viewport);
    base.DrawContent(canvas);
    canvas.PopClip();
  }

  private protected override Element? FindInside(Vector2 point)
    => Viewport.Contains(point.X, point.Y) ? base.FindInside(point) : null;

  private float Limit(float offset) {
    var height = 0f;
    foreach (var item in Items) height = MathF.Max(height, item.DesiredSize.Y);

    return Math.Clamp(offset, 0, MathF.Max(0, height - Viewport.Height));
  }
}
