// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Drawing;
using System.Numerics;

namespace Sylphie.UI.Elements;

/// <summary>Bar of which only the part of the value is full.</summary>
internal sealed class ProgressElement : PartsElement {
  private readonly FillDirection _direction;
  private readonly Element _fill;
  private readonly Element _track;
  private ProgressStyle? _look;
  private float _value;

  internal ProgressElement(Binding<float> value, Binding<ProgressStyle> style, FillDirection direction)
    : this(value, style, direction, new StackElement([]), new StackElement([])) {
  }

  private ProgressElement(Binding<float> value, Binding<ProgressStyle> style, FillDirection direction, Element track,
    Element fill) : base(track, fill) {
    (_direction, _track, _fill) = (direction, track, fill);
    AddSlot(style, look =>
    {
      _look = look;
      RefreshLook();
    });
    // Nothing is placed again, because only the cut changes.
    AddSlot(value, amount => _value = float.IsNaN(amount) ? 0 : Math.Clamp(amount, 0, 1));
  }

  private bool IsVertical => _direction is FillDirection.Up or FillDirection.Down;

  private protected override void ApplyLook() {
    _track.SetStyle(_look!.Track);
    _fill.SetStyle(_look.Fill);
  }

  private protected override Vector2 MeasureContent(float width) {
    base.MeasureContent(width);
    var thickness = _look!.Thickness * Scale;
    return IsVertical ? new Vector2(thickness, 0) : new Vector2(0, thickness);
  }

  private protected override void ArrangeContent(RectangleF area) {
    var thickness = _look!.Thickness * Scale;
    area = Center(area, IsVertical ? new Vector2(thickness, area.Height) : new Vector2(area.Width, thickness));
    _track.Arrange(area);
    _fill.Arrange(area);
  }

  private protected override void DrawContent(Canvas canvas) {
    _track.Draw(canvas);
    var area = _track.Area;
    var length = MathF.Round((IsVertical ? area.Height : area.Width) * _value);
    // Cutting keeps the corners and the images as they are in a full bar.
    canvas.PushClip(_direction switch {
      FillDirection.Left => area with { X = area.Right - length, Width = length },
      FillDirection.Up => area with { Y = area.Bottom - length, Height = length },
      FillDirection.Down => area with { Height = length },
      var _ => area with { Width = length }
    });
    _fill.Draw(canvas);
    canvas.PopClip();
  }
}
