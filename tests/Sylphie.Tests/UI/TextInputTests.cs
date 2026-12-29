// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Sylphie.Core;
using Sylphie.Input;
using Sylphie.UI;
using Fill = Sylphie.UI.Fill;

namespace Sylphie.Tests.UI;

public sealed class TextInputTests {
  private readonly TestStack _stack = new();
  private readonly Signal<string> _text = new("");
  private int _submissions;

  [Fact]
  public void TypingChangesTheSignalAndTheSignalChangesTheText() {
    _stack.Open(CreateField, true);
    Type("ola");
    Assert.Equal("ola", _text.Value);
    _text.Value = "bola";
    _stack.Frame();
    Type("s");
    Assert.Equal("bolas", _text.Value);
  }

  [Fact]
  public void TheFieldShowsWhatTheGameKeeps() {
    var digits = new Signal<string>("");
    _stack.Open(() => Compose.TextField(
      Bind.TwoWay(() => digits.Value, value => digits.Value = string.Concat(value.Where(char.IsDigit))), 8), true);
    Type("1a");
    Assert.Equal(2, _stack.Frame().Count); // The digit and the caret.
    Type("2");
    Assert.Equal("12", digits.Value);
  }

  [Fact]
  public void TheLengthIsLimited() {
    _stack.Open(() => Compose.TextField(Bind.TwoWay(_text), 3), true);
    Type("12345");
    Assert.Equal("123", _text.Value);
  }

  [Fact]
  public void SideArrowsMoveTheCaretAndTheOthersMoveTheFocus() {
    _stack.Open(() => Compose.Row(CreateField().Width(200),
      Compose.Column(CreateButton(), CreateButton())), true);
    Type("ac");
    _stack.Press(Key.Left);
    Type("b");
    _stack.Press(Key.Right);
    _stack.Press(Key.Right);
    Assert.Equal(("abc", true), (_text.Value, _stack.Screens.IsEditing));
    _stack.Open(() => Compose.Column(CreateField(), CreateButton()), true);
    _stack.Press(Key.Down);
    Assert.False(_stack.Screens.IsEditing);
    Type("d");
    Assert.Equal("abc", _text.Value);
  }

  [Fact]
  public void EnterSubmitsTheTextTypedInTheSameFrame() {
    var sent = "";
    _stack.Open(() => Compose.TextField(Bind.TwoWay(_text), 20, () =>
    {
      sent = _text.Value;
      _text.Value = "";
    }), true);
    _stack.Frame(() =>
    {
      _stack.Input.AddText("oi");
      _stack.Input.SetKey(Key.Enter, true);
    });
    Assert.Equal(("oi", ""), (sent, _text.Value));
    Assert.Single(_stack.Frame());
  }

  [Fact]
  public void AClickStartsWritingOnAnyScreen() {
    _stack.Open(() => CreateField().Height(40));
    Type("a");
    Assert.Equal(("", false), (_text.Value, _stack.Screens.IsEditing));
    _stack.Click(50, 20);
    Assert.Equal((0, true), (_submissions, _stack.Screens.IsEditing));
    Type("b");
    _stack.Press(Key.Enter);
    Assert.Equal(("b", 1), (_text.Value, _submissions));
    _stack.Press(Key.Escape);
    Assert.False(_stack.Screens.IsEditing);
  }

  [Fact]
  public void ADisabledFieldDoesNotChange() {
    var isEnabled = new Signal<bool>(true);
    _stack.Open(() => CreateField().Enabled(Bind.OneWay(isEnabled)), true);
    isEnabled.Value = false;
    _stack.Frame();
    Type("a");
    Assert.Equal(("", false), (_text.Value, _stack.Screens.IsEditing));
  }

  [Fact]
  public void TheFocusedStyleAppearsEvenWithTheMouse() {
    _stack.Open(() => CreateField().Height(40)
      .Style(new Style { Focused = new StyleVariation { Background = Fill.Color(0) } }));
    Assert.Empty(_stack.Frame());
    _stack.Click(50, 20);
    Assert.Equal(2, _stack.Frame().Count);
  }

  [Theory]
  [InlineData("")]
  [InlineData("abc")]
  public void AStillFieldCreatesNoGarbageWhileItHasTheFocus(string text) {
    _text.Value = text;
    _stack.Open(CreateField, true);
    Assert.True(_stack.Screens.IsEditing);
    Assert.Equal(0, TestLook.MeasureGarbage(_ => _stack.Draw(0.01f)));
  }

  private void Type(string text)
    => _stack.Frame(() => _stack.Input.AddText(text));

  private Element CreateField()
    => Compose.TextField(Bind.TwoWay(_text), 20, () => _submissions++);

  private Element CreateButton()
    => Compose.Button(Compose.Stack(), () => { }).Width(100).Height(40);
}
