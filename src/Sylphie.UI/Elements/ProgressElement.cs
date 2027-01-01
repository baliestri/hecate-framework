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
    // A turn uses the whole space that it receives.
    if (_direction is FillDirection.Clockwise) { return Vector2.Zero; }

    var thickness = _look!.Thickness * Scale;
    return IsVertical ? new Vector2(thickness, 0) : new Vector2(0, thickness);
  }

  private protected override void ArrangeContent(RectangleF area) {
    var thickness = _look!.Thickness * Scale;
    if (_direction is not FillDirection.Clockwise) {
      area = Center(area, IsVertical ? new Vector2(thickness, area.Height) : new Vector2(area.Width, thickness));
    }

    _track.Arrange(area);
    _fill.Arrange(area);
  }

  private protected override void DrawContent(Canvas canvas) {
    _track.Draw(canvas);
    var area = _track.Area;
    // Cutting keeps the corners and the images as they are in a full bar.
    if (_direction is FillDirection.Clockwise) {
      canvas.PushSector(new Vector2(area.X + area.Width / 2, area.Y + area.Height / 2), _value);
      _fill.Draw(canvas);
      canvas.PopSector();
      return;
    }

    var length = MathF.Round((IsVertical ? area.Height : area.Width) * _value);
    if (length <= 0) { return; }

    var slant = _look!.Track.Slant;
    if (slant.Equals(0)) { canvas.PushClip(Cut(area, length)); }
    else { PushSlantedClip(canvas, area, length, slant); }

    _fill.Draw(canvas);
    canvas.PopClip();
    if (IsVertical && !slant.Equals(0)) { canvas.PopClip(); }
  }

  /// <summary>
  ///   Cuts with the slant of the track. Where the value does not end inside the bar, the cut is a pixel away from the
  ///   sides, so that the soft edges of both do not add up.
  /// </summary>
  private void PushSlantedClip(Canvas canvas, RectangleF area, float length, float slant) {
    var part = Cut(area, length);
    canvas.PushClip(_direction switch {
      FillDirection.Right when length < area.Width => part with { X = part.X - 1, Width = length + 1 },
      FillDirection.Left when length < area.Width => part with { Width = length + 1 },
      var _ => RectangleF.Inflate(area, 1, 0) // The sides of a vertical bar lean around the center of the whole.
    }, default, slant);
    if (!IsVertical) { return; }

    canvas.PushClip(RectangleF.Inflate(part, area.Height, 0));
  }

  private RectangleF Cut(RectangleF area, float length)
    => _direction switch {
      FillDirection.Left => area with { X = area.Right - length, Width = length },
      FillDirection.Up => area with { Y = area.Bottom - length, Height = length },
      FillDirection.Down => area with { Height = length },
      var _ => area with { Width = length }
    };
}
