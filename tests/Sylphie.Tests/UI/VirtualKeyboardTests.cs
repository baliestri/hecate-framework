// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Sylphie.Core;
using Sylphie.Input;
using Sylphie.UI;

namespace Sylphie.Tests.UI;

public sealed class VirtualKeyboardTests {
  private readonly static VirtualKeyboard _keyboard = new() {
    Pages = [new KeyboardPage("abc", "abc", "def"), new KeyboardPage("áé", "áé")]
  };

  private readonly TestStack _stack = new(_keyboard);
  private readonly Signal<string> _text = new("");
  private int _submissions;

  public VirtualKeyboardTests()
    => _stack.Input.SetGamepad(true);

  [Fact]
  public void ItAppearsForTheControllerAndLeavesForTheKeyboard() {
    _stack.Open(CreateField, true);
    Assert.False(IsShown());
    _stack.Press(GamepadButton.LeftStick);
    Assert.True(IsShown());
    _stack.Press(Key.LeftShift);
    Assert.False(IsShown());
    _stack.Press(GamepadButton.LeftStick);
    Assert.True(IsShown());
  }

  [Fact]
  public void KeysWriteWhereTheCaretIs() {
    Open(CreateField);
    _stack.Press(GamepadButton.South);
    _stack.Press(GamepadButton.DpadRight);
    _stack.Press(GamepadButton.DpadDown);
    _stack.Press(GamepadButton.South);
    Assert.Equal("ae", _text.Value);
    _stack.Press(GamepadButton.LeftShoulder);
    _stack.Press(GamepadButton.North);
    Assert.Equal("a e", _text.Value);
    _stack.Press(GamepadButton.RightShoulder);
    _stack.Press(GamepadButton.West);
    Assert.Equal("a ", _text.Value);
  }

  [Fact]
  public void AHeldButtonRepeats() {
    _text.Value = "12345";
    Open(CreateField);
    _stack.Frame(() => _stack.Input.SetButton(GamepadButton.West, true));
    _stack.Frame(seconds: 0.41f);
    _stack.Frame(seconds: 0.11f);
    Assert.Equal("12", _text.Value);
  }

  [Fact]
  public void AnotherPageHasOtherKeys() {
    Open(CreateField);
    _stack.Press(GamepadButton.DpadUp);
    _stack.Press(GamepadButton.DpadRight);
    _stack.Press(GamepadButton.South);
    _stack.Press(GamepadButton.DpadDown);
    _stack.Press(GamepadButton.South);
    Assert.True(_text.Value is "á" or "é");
  }

  [Fact]
  public void StartSubmitsAndHidesUntilTheFieldIsPressedAgain() {
    Open(CreateField);
    _stack.Press(GamepadButton.Start);
    Assert.Equal((1, false), (_submissions, IsShown()));
    _stack.Press(GamepadButton.South);
    Assert.Equal((1, true), (_submissions, IsShown()));
  }

  [Fact]
  public void BackLeavesTheKeyboardAndThenTheScreen() {
    var screen = Open(() => Compose.Column(CreateField(), Compose.Button("ok", () => { })));
    _stack.Press(GamepadButton.East);
    Assert.Equal((false, true), (IsShown(), screen.IsOpen));
    _stack.Press(GamepadButton.East);
    Assert.False(screen.IsOpen);
  }

  [Fact]
  public void BackLeavesAScreenThatOnlyHasTheField() {
    var screen = Open(CreateField);
    _stack.Press(GamepadButton.East);
    Assert.Equal((false, false), (IsShown(), screen.IsOpen));
  }

  [Fact]
  public void EnterSubmitsInsteadOfPressingAKey() {
    Open(CreateField);
    _stack.Press(Key.Enter);
    Assert.Equal(("", 1), (_text.Value, _submissions));
  }

  [Fact]
  public void ItLeavesWithTheFieldAndReturnsToTheNextOne() {
    var isPresent = new Signal<bool>(true);
    var screen = Open(() => Compose.When(() => isPresent.Value, CreateField));
    isPresent.Value = false;
    Assert.False(IsShown());
    isPresent.Value = true;
    Assert.True(IsShown());
    _stack.Screens.Close(screen);
    Assert.False(IsShown());
  }

  [Fact]
  public void AScreenThatTheGameClosedReceivesNothing() {
    _stack.Open(() => Compose.Button("ok", () => { }), true);
    var screen = Open(CreateField);
    _stack.Screens.Close(screen);
    _stack.Press(GamepadButton.South);
    _stack.Press(GamepadButton.North);
    Assert.Equal("", _text.Value);
  }

  [Fact]
  public void AStillKeyboardCreatesNoGarbage() {
    Open(CreateField);
    Assert.True(IsShown());
    Assert.Equal(0, TestLook.MeasureGarbage(_ => _stack.Draw(0.01f)));
    Assert.True(IsShown());
  }

  [Fact]
  public void TheHelpFollowsTheController() {
    var test = new TestPrompts(keyboard: _keyboard with {
      Help = () => Compose.Row(Compose.InputHint("a", InterfaceActions.Delete),
        Compose.InputHint("b", InterfaceActions.Space))
    });
    test.Stack.Open(CreateField, true);
    test.UseGamepad(GamepadFamily.PlayStation);
    Assert.EndsWith("(Squarea(Triangleb", test.Read(), StringComparison.Ordinal);
    test.UseGamepad();
    Assert.EndsWith("(XWesta(XNorthb", test.Read(), StringComparison.Ordinal);
    // It is composed again each time that the keyboard appears.
    test.Stack.Press(Key.LeftShift);
    Assert.DoesNotContain("(", test.Read(), StringComparison.Ordinal);
    test.UseGamepad(GamepadFamily.PlayStation);
    Assert.EndsWith("(Squarea(Triangleb", test.Read(), StringComparison.Ordinal);
  }

  private Screen Open(Func<Element> compose) {
    var screen = _stack.Open(compose, true);
    // Any button makes the controller the device in use.
    _stack.Press(GamepadButton.LeftStick);
    return screen;
  }

  /// <summary>Returns whether the letters of the first page appear.</summary>
  private bool IsShown()
    => _stack.Frame().Count > 6;

  private Element CreateField()
    => Compose.TextField(Bind.TwoWay(_text), 20, () => _submissions++);
}
