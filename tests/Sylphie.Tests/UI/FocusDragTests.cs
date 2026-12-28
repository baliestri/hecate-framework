// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Drawing;
using System.Numerics;
using Sylphie.Input;
using Sylphie.UI;

namespace Sylphie.Tests.UI;

/// <summary>Three boxes of 100 × 100 pixels side by side. The first one has a value, and the last one accepts it.</summary>
public sealed class FocusDragTests {
  /// <summary>Color of what is being dragged.</summary>
  private const uint IMAGE = 0x00FF00;

  /// <summary>Color of a box that accepts what is over it.</summary>
  private const uint TARGET = 0x0000FF;

  private readonly List<string> _events = [];
  private readonly Screen _screen;
  private readonly TestStack _stack = new();

  public FocusDragTests() {
    _stack.Input.SetGamepad(true);
    _screen = _stack.Open(() => Compose.Row(CreateBox(0), CreateBox(1), CreateBox(2)).Align(Alignment.TopLeft), true);
    // The controller becomes the device of the player.
    _stack.Press(GamepadButton.RightShoulder);
  }

  [Theory]
  [InlineData(GamepadButton.West)]
  [InlineData(GamepadButton.South)]
  public void AValueGoesWithTheFocus(GamepadButton drop) {
    _stack.Press(GamepadButton.West);
    Assert.Equal("a", _stack.Screens.Dragged);
    Assert.Equal(new RectangleF(30, 15, 40, 20), Find(IMAGE));
    _stack.Press(GamepadButton.DpadRight);
    Assert.Equal(new RectangleF(130, 15, 40, 20), Find(IMAGE));
    Assert.Null(Find(TARGET));
    _stack.Press(GamepadButton.DpadRight);
    Assert.Equal(new RectangleF(200, 0, 100, 100), Find(TARGET));
    _stack.Press(drop);
    Assert.Null(_stack.Screens.Dragged);
    Assert.Null(Find(IMAGE));
    Assert.Equal(["a in 2"], _events);
    // It is a common button again.
    _stack.Press(GamepadButton.South);
    Assert.Equal(["a in 2", "click 2"], _events);
  }

  [Fact]
  public void WhereItIsNotAcceptedNothingHappens() {
    _stack.Press(GamepadButton.West);
    _stack.Press(GamepadButton.DpadRight);
    _stack.Press(GamepadButton.South);
    Assert.Null(_stack.Screens.Dragged);
    Assert.Null(_stack.Screens.DroppedOutside);
    // This box has nothing to take.
    _stack.Press(GamepadButton.West);
    Assert.Null(_stack.Screens.Dragged);
    Assert.Empty(_events);
  }

  [Fact]
  public void BackCancelsWithoutLeavingTheScreen() {
    _stack.Press(GamepadButton.West);
    _stack.Press(GamepadButton.East);
    Assert.Null(_stack.Screens.Dragged);
    Assert.True(_screen.IsOpen);
    _stack.Press(GamepadButton.East);
    Assert.False(_screen.IsOpen);
  }

  [Fact]
  public void AnotherDeviceOrScreenCancels() {
    _stack.Press(GamepadButton.West);
    _stack.MovePointer(250, 50);
    Assert.Null(_stack.Screens.Dragged);
    _stack.Press(GamepadButton.West);
    Assert.NotNull(_stack.Screens.Dragged);
    _stack.Open(() => Compose.Stack(), true);
    Assert.Null(_stack.Screens.Dragged);
    Assert.Empty(_events);
  }

  [Fact]
  public void AScreenThatLosesTheFocusCancels() {
    _stack.Screens.Close(_screen);
    var screen = _stack.Open(() => CreateBox(0).Align(Alignment.TopLeft));
    _stack.Screens.Focus(screen);
    _stack.Frame();
    _stack.Press(GamepadButton.West);
    Assert.NotNull(_stack.Screens.Dragged);
    _stack.Screens.Blur();
    _stack.Frame();
    Assert.Null(_stack.Screens.Dragged);
  }

  [Fact]
  public void TheMapIsOptionalAndOnlyActiveWhereThereIsSomethingToDrag() {
    Assert.True(IsGrabActive());
    _stack.Screens.Close(_screen);
    _stack.Open(() => Compose.Button("a", () => { }), true);
    Assert.False(IsGrabActive());
    var player = new PlayerInput(_stack.Input, InterfaceActions.Map);
    _stack.Screens.Open(new Screen(() => CreateBox(0)) { IsModal = true });
    _stack.Screens.Update(player, new Vector2(1920, 1080), 0);
    Assert.False(player.Bindings.Contains(InterfaceActions.DragMap));

    bool IsGrabActive() {
      _stack.Frame();
      _stack.Frame(() => _stack.Input.SetButton(GamepadButton.West, true));
      var isActive = _stack.Player.WasPressed(InterfaceActions.Grab);
      _stack.Frame(() => _stack.Input.SetButton(GamepadButton.West, false));
      return isActive;
    }
  }

  private Element CreateBox(int index)
    => Compose.Button(Compose.Stack(), () => _events.Add($"click {index}")).Width(100).Height(100)
      .Style(new Style { Targeted = new StyleVariation { Background = Fill.Color(TARGET) } })
      .Drag(() => index == 0 ? "a" : null, _ => Compose.Stack().Width(40).Height(20)
        .Style(new Style { Background = Fill.Color(IMAGE) }))
      .Drop<string>(_ => index == 2, value => _events.Add($"{value} in {index}"));

  private RectangleF? Find(uint color) {
    foreach (var quad in _stack.Draw(0))
      if (quad.Color == UiColor.FromRgb(color)) { return quad.Area; }

    return null;
  }
}
