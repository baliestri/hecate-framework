// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Drawing;
using System.Numerics;

namespace Sylphie.UI.Elements;

/// <summary>Value that the player changes by dragging a thumb along a line.</summary>
internal sealed class SliderElement : ValueElement {
  private readonly Element _fill;
  private readonly Slot _slot;
  private readonly Element _thumb;
  private readonly Element _track;
  private readonly TwoWayBinding<float> _value;
  private double _aimed;
  private float _grip;
  private SliderStyle? _look;
  private float _start;
  private float _travel;

  internal SliderElement(TwoWayBinding<float> value, StepRange range, Binding<SliderStyle> style, Action? onCommit,
    ValueNavigation navigation)
    : this(value, range, style, onCommit, navigation, new StackElement([]), new StackElement([]),
      new StackElement([])) {
  }

  private SliderElement(TwoWayBinding<float> value, StepRange range, Binding<SliderStyle> style, Action? onCommit,
    ValueNavigation navigation, Element track, Element fill, Element thumb)
    : base(range, onCommit, navigation, track, fill, thumb) {
    (_value, _track, _fill, _thumb) = (value, track, fill, thumb);
    AddSlot(style, look =>
    {
      _look = look;
      RefreshLook();
    });
    _slot = AddSlot(value.Source, amount => Show(amount));
  }

  /// <summary>Center of the thumb.</summary>
  private float Middle => _start + _travel * (float)((Value - Range.Minimum) / (Range.Maximum - Range.Minimum));

  internal override bool Press(Vector2 point) {
    var isOnThumb = _thumb.Area.Contains(point.X, point.Y);
    // The thumb stays under the point where the player took it.
    _grip = isOnThumb ? point.X - Middle : 0;
    _aimed = isOnThumb ? FindValue(point.X) : double.NaN;
    return Aim(point.X);
  }

  internal override bool Follow(Vector2 point, float seconds)
    => Aim(point.X);

  private protected override double Read()
    => _value.Source.Read();

  private protected override void Write(double value) {
    _value.Write((float)value);
    _slot.Forget();
  }

  private protected override double Round(double value)
    => (float)value;

  private protected override void ApplyValue()
    => InvalidateArrange();

  private protected override void ApplyLook() {
    _track.SetStyle(_look!.Track);
    _fill.SetStyle(_look.Fill);
    _thumb.SetStyle(_look.Thumb);
  }

  private protected override Vector2 MeasureContent(float width) {
    base.MeasureContent(width);
    return new Vector2(0, MathF.Max(_look!.Thickness, _look.ThumbSize.Y) * Scale);
  }

  private protected override void ArrangeContent(RectangleF area) {
    var thumb = _look!.ThumbSize * Scale;
    (_start, _travel) = (area.X + thumb.X / 2, MathF.Max(0, area.Width - thumb.X));
    var track = Center(area, new Vector2(area.Width, _look.Thickness * Scale));
    _track.Arrange(track);
    _fill.Arrange(track);
    _thumb.Arrange(Center(area, thumb) with { X = Middle - thumb.X / 2 });
  }

  private protected override void DrawContent(Canvas canvas) {
    _track.Draw(canvas);
    var area = _track.Area;
    canvas.PushClip(area with { Width = MathF.Round(Middle) - area.X });
    _fill.Draw(canvas);
    canvas.PopClip();
    _thumb.Draw(canvas);
  }

  /// <summary>Goes to the value at a place. The same one is not asked for twice, because the game may refuse it.</summary>
  private bool Aim(float x) {
    var aimed = FindValue(x);
    if (_travel <= 0 ||
        aimed.Equals(_aimed)) { return false; }

    _aimed = aimed;
    return Change(aimed);
  }

  private double FindValue(float x)
    => Range.GetNearest(Range.Minimum + (Range.Maximum - Range.Minimum) * ((x - _grip - _start) / _travel));
}
