// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Drawing;
using System.Numerics;

namespace Sylphie.UI.Elements;

/// <summary>
///   Shows a part of a content that may be taller than the space. The content is placed where it ends, and only what is
///   drawn slides until there.
/// </summary>
internal sealed class ScrollElement(Element content, Motion? motion) : ContainerElement([content]) {
  private float _elapsed;
  private bool _isSliding;
  private float _offset;
  private float _start;

  /// <summary>Part of the window where the content appears.</summary>
  internal RectangleF Viewport { get; private set; }

  /// <summary>The wheel works over any part of it, even between the elements inside.</summary>
  private protected override bool IsSolid => true;

  private protected override Vector2 Origin => new(Viewport.X, Viewport.Y - _offset);

  /// <summary>Distance, in whole pixels, from where the content is drawn to where it ends.</summary>
  private float Shift
    => _isSliding
      ? MathF.Round(_offset - Limit(float.Lerp(_start, _offset, motion!.GetProgress(_elapsed))))
      : 0;

  /// <summary>Returns the scroll closest to an element, which may be the element itself, or null.</summary>
  internal static ScrollElement? FindAround(Element? element) {
    while (element is not (null or ScrollElement)) element = element.Parent;

    return element as ScrollElement;
  }

  /// <summary>Moves the content and returns whether there was more to show in that direction.</summary>
  internal bool Move(float distance) {
    var offset = Limit(_offset + distance);
    if (offset.Equals(_offset)) { return false; }

    if (motion is not null &&
        IsDrawn &&
        Screen is { IsAnimated: true } screen) {
      (_start, _elapsed, _isSliding) = (_offset - Shift, 0, true);
      screen.Clock.Move(this);
    }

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

  private protected override bool AdvanceMotion(float seconds) {
    _elapsed += seconds;
    _isSliding = _isSliding && _elapsed < motion!.Seconds;
    return base.AdvanceMotion(seconds) || _isSliding;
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
    var shift = Shift;
    if (shift.Equals(0)) { base.DrawContent(canvas); }
    else {
      canvas.PushTransform(Vector2.Zero, 1, new Vector2(0, shift));
      base.DrawContent(canvas);
      canvas.PopTransform();
    }

    canvas.PopClip();
  }

  /// <summary>The player points at what is on the screen, and not at where it ends.</summary>
  private protected override Element? FindInside(Vector2 point)
    => Viewport.Contains(point.X, point.Y) ? base.FindInside(point with { Y = point.Y - Shift }) : null;

  private float Limit(float offset) {
    var height = 0f;
    foreach (var item in Items) height = MathF.Max(height, item.DesiredSize.Y);

    return Math.Clamp(offset, 0, MathF.Max(0, height - Viewport.Height));
  }
}
