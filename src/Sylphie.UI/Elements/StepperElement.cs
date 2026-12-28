// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Drawing;
using System.Globalization;
using System.Numerics;

namespace Sylphie.UI.Elements;

/// <summary>Whole number between two buttons that change it.</summary>
internal sealed class StepperElement : ValueElement {
  private readonly StepButtonElement _decrement;
  private readonly TextElement _decrementText;
  private readonly StepButtonElement _increment;
  private readonly TextElement _incrementText;
  private readonly TextElement _number;
  private readonly Repeater<int> _repeater = new();
  private readonly Slot _slot;
  private readonly TwoWayBinding<int> _value;
  private readonly Element _well;
  private StepperStyle? _look;
  private StepButtonElement? _pressed;

  internal StepperElement(TwoWayBinding<int> value, StepRange range, Binding<StepperStyle> style, Action? onCommit,
    ValueNavigation navigation)
    : this(value, range, style, onCommit, navigation, new TextElement(), new TextElement(), new TextElement()) {
  }

  private StepperElement(TwoWayBinding<int> value, StepRange range, Binding<StepperStyle> style, Action? onCommit,
    ValueNavigation navigation, TextElement decrement, TextElement number, TextElement increment)
    : base(range, onCommit, navigation, new StepButtonElement(-1, decrement.Align(Alignment.Center)),
      new StackElement([number.Align(Alignment.Center)]),
      new StepButtonElement(1, increment.Align(Alignment.Center))) {
    (_value, _decrementText, _number, _incrementText) = (value, decrement, number, increment);
    (_decrement, _well, _increment) = ((StepButtonElement)Children[0], Children[1], (StepButtonElement)Children[2]);
    AddSlot(style, look =>
    {
      _look = look;
      RefreshLook();
    });
    _slot = AddSlot(value.Source, amount => Show(amount));
  }

  internal override bool Press(Vector2 point) {
    _pressed = FindButton(point);
    return _pressed is not null && Repeat(_pressed.Direction, 0);
  }

  internal override bool Follow(Vector2 point, float seconds)
    => _pressed is not null && FindButton(point) == _pressed && Repeat(null, seconds);

  private protected override double Read()
    => _value.Source.Read();

  private protected override void Write(double value) {
    _value.Write((int)value);
    _slot.Forget();
  }

  private protected override void ApplyValue() {
    _number.SetText(((int)Value).ToString(CultureInfo.InvariantCulture));
    _decrement.SetEnabled(Value > Range.Minimum);
    _increment.SetEnabled(Value < Range.Maximum);
  }

  private protected override void ApplyLook() {
    _decrement.SetStyle(_look!.Decrement);
    _well.SetStyle(_look.Value);
    _increment.SetStyle(_look.Increment);
    _decrementText.SetText(_look.DecrementText);
    _incrementText.SetText(_look.IncrementText);
  }

  /// <summary>What the pointer does at the number is not at the buttons.</summary>
  private protected override ElementStates GetShared(Element part, ElementStates states)
    => part == _well ? states : states & ~(ElementStates.Hovered | ElementStates.Pressed);

  private protected override Vector2 MeasureContent(float width) {
    var button = _look!.ButtonSize * Scale;
    var sides = (button.X + _look.Spacing * Scale) * 2;
    _decrement.Measure(button.X);
    _increment.Measure(button.X);
    var number = _well.Measure(MathF.Max(0, width - sides));
    return new Vector2(MathF.Max(number.X, _look.ValueWidth * Scale) + sides, MathF.Max(number.Y, button.Y));
  }

  private protected override void ArrangeContent(RectangleF area) {
    var button = _look!.ButtonSize * Scale;
    var side = button.X + _look.Spacing * Scale;
    var middle = Center(area, button with { X = MathF.Max(0, area.Width - side * 2) });
    var place = Center(area, button);
    _decrement.Arrange(place with { X = area.X });
    _well.Arrange(middle);
    _increment.Arrange(place with { X = area.Right - button.X });
  }

  /// <summary>Returns the button at a point that is not at its limit, or null.</summary>
  private StepButtonElement? FindButton(Vector2 point)
    => CanPress(_decrement, point) ? _decrement : CanPress(_increment, point) ? _increment : null;

  private static bool CanPress(StepButtonElement button, Vector2 point)
    => button.IsEnabled && button.Area.Contains(point.X, point.Y);

  private bool Repeat(int? pressed, float seconds)
    => _repeater.Update(pressed, _pressed!.Direction, seconds) is { } direction && Step(direction);
}
