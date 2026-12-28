// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Drawing;
using System.Numerics;

namespace Sylphie.UI.Elements;

/// <summary>Control that is on or off, with a thumb that changes sides.</summary>
internal sealed class ToggleElement : PartsElement {
  private readonly Slot _slot;
  private readonly Element _thumb;
  private readonly Element _track;
  private readonly TwoWayBinding<bool> _value;
  private bool _isOn;
  private ToggleStyle? _look;

  internal ToggleElement(TwoWayBinding<bool> value, Binding<ToggleStyle> style)
    : this(value, style, new StackElement([]), new StackElement([])) {
  }

  private ToggleElement(TwoWayBinding<bool> value, Binding<ToggleStyle> style, Element track, Element thumb)
    : base(track, thumb) {
    (_value, _track, _thumb, Action) = (value, track, thumb, Change);
    AddSlot(style, look =>
    {
      _look = look;
      RefreshLook();
    });
    _slot = AddSlot(value.Source, Show);
  }

  internal override bool IsControl => true;

  internal override Action Action { get; }

  private protected override void VerifySelectable()
    => throw new InvalidOperationException("The value of a toggle already tells whether it is selected.");

  private protected override void ApplyLook() {
    _track.SetStyle(_look!.Track);
    _thumb.SetStyle(_look.Thumb);
    _thumb.Slide(_look.Slide);
  }

  private protected override Vector2 MeasureContent(float width) {
    base.MeasureContent(width);
    return _look!.Size * Scale;
  }

  private protected override void ArrangeContent(RectangleF area) {
    var (size, thumb) = (_look!.Size * Scale, _look.ThumbSize * Scale);
    var track = Center(area with { Width = size.X }, size);
    _track.Arrange(track);
    var place = Center(track, thumb);
    var gap = place.Y - track.Y;
    _thumb.Arrange(place with { X = _isOn ? track.Right - gap - thumb.X : track.X + gap });
  }

  private void Show(bool isOn) {
    _isOn = isOn;
    SetState(ElementStates.Selected, isOn);
    InvalidateArrange();
  }

  private void Change() {
    _value.Write(!_isOn);
    // The game may keep something else.
    Show(_value.Source.Read());
    _slot.Forget();
  }
}
