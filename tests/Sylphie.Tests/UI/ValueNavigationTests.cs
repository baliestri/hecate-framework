// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Sylphie.Core;
using Sylphie.Input;
using Sylphie.UI;

namespace Sylphie.Tests.UI;

/// <summary>A button, a slider, and another button, side by side.</summary>
public sealed class ValueNavigationTests {
  private readonly List<string> _events = [];
  private readonly TestStack _stack = new();
  private readonly Signal<float> _value = new(0.5f);

  [Fact]
  public void DirectKeepsTheFocusEvenAtTheLimit() {
    _value.Value = 1;
    Open(ValueNavigation.Direct);
    _stack.Press(Key.Right);
    _stack.Press(Key.Right);
    _stack.Press(Key.Right);
    _stack.Press(Key.Left);
    Assert.Equal(0.95f, _value.Value);
  }

  [Fact]
  public void ADirectionThatBroughtTheFocusDoesNotChangeTheValue() {
    Open(ValueNavigation.Direct);
    _stack.Frame(() => _stack.Input.SetKey(Key.Right, true));
    Assert.Equal(0.5f, _value.Value);
    for (var frame = 0; frame < 5; frame++) _stack.Frame(seconds: 0.5f);

    Assert.Equal(0.5f, _value.Value);
    _stack.Frame(() => _stack.Input.SetKey(Key.Right, false));
    _stack.Press(Key.Right);
    Assert.Equal(0.55f, _value.Value);
  }

  [Fact]
  public void OnConfirmLetsTheFocusPass() {
    Open(ValueNavigation.OnConfirm);
    _stack.Press(Key.Right);
    _stack.Press(Key.Right);
    _stack.Press(Key.Enter);
    Assert.Equal(["right"], _events);
    Assert.Equal(0.5f, _value.Value);
  }

  [Theory]
  [InlineData(Key.Enter)]
  [InlineData(Key.Escape)]
  public void OnConfirmChangesTheValueUntilThePlayerEnds(Key end) {
    Open(ValueNavigation.OnConfirm);
    _stack.Press(Key.Right);
    _stack.Press(Key.Enter);
    Assert.NotNull(TestLook.See(_stack.Draw(0), TestLook.PRESSED));
    _stack.Press(Key.Right);
    _stack.Press(Key.Down);
    _stack.Press(Key.Up);
    _stack.Press(Key.Right);
    Assert.Equal(0.6f, _value.Value);
    _stack.Press(end);
    Assert.Null(TestLook.See(_stack.Draw(0), TestLook.PRESSED));
    Assert.Equal(0.6f, _value.Value);
    Assert.Empty(_events);
    _stack.Press(Key.Right);
    _stack.Press(Key.Enter);
    Assert.Equal(["right"], _events);
    Assert.Equal(0.6f, _value.Value);
  }

  [Fact]
  public void HoldingADirectionRepeatsItWhileEditing() {
    Open(ValueNavigation.OnConfirm);
    _stack.Press(Key.Right);
    _stack.Press(Key.Enter);
    _stack.Frame(() => _stack.Input.SetKey(Key.Left, true));
    _stack.Frame(seconds: 0.41f);
    _stack.Frame(seconds: 0.11f);
    Assert.Equal(0.35f, _value.Value);
  }

  [Fact]
  public void ADirectionHeldFromBeforeTheEditDoesNothing() {
    _stack.Open(() => Slider(ValueNavigation.OnConfirm).Width(240).Align(Alignment.TopLeft), true);
    _stack.Frame(() => _stack.Input.SetKey(Key.Right, true));
    _stack.Press(Key.Enter);
    _stack.Frame(seconds: 1);
    _stack.Frame(seconds: 1);
    Assert.Equal(0.5f, _value.Value);
  }

  [Fact]
  public void GoingBackOutOfTheEditStillLeavesTheScreen() {
    Open(ValueNavigation.OnConfirm);
    _stack.Press(Key.Right);
    _stack.Press(Key.Escape);
    Assert.Equal(["back"], _events);
  }

  [Fact]
  public void AClickElsewhereEndsTheEdit() {
    Open(ValueNavigation.OnConfirm);
    _stack.Press(Key.Right);
    _stack.Press(Key.Enter);
    _stack.Click(900, 900);
    Assert.Null(TestLook.See(_stack.Draw(0), TestLook.PRESSED));
    _stack.Press(Key.Right);
    Assert.Equal(0.5f, _value.Value);
  }

  [Fact]
  public void OnConfirmStillWorksWithThePointer() {
    _stack.Open(() => Slider(ValueNavigation.OnConfirm).Width(240).Align(Alignment.TopLeft), true);
    _stack.Click(60, 20);
    Assert.Equal(0.2f, _value.Value);
  }

  [Fact]
  public void AStickThatStaysToOneSideRepeats() {
    _stack.Input.SetGamepad(true);
    _stack.Open(() => Slider(ValueNavigation.Direct).Width(240).Align(Alignment.TopLeft), true);
    _stack.Frame();
    _stack.Frame(() => _stack.Input.SetAxis(GamepadAxis.LeftX, 1));
    _stack.Frame(seconds: 0.41f);
    Assert.Equal(0.6f, _value.Value);
  }

  [Fact]
  public void AStepperFollowsTheSamePolicy() {
    var number = new Signal<int>(5);
    _stack.Open(() => Compose.Row(
      Compose.Stepper(Bind.TwoWay(number), 0, 10, 1, TestLook.Stepper, navigation: ValueNavigation.OnConfirm),
      Button("right")).Align(Alignment.TopLeft), true);
    _stack.Press(Key.Enter);
    Assert.NotNull(TestLook.See(_stack.Draw(0), TestLook.PRESSED));
    _stack.Press(Key.Right);
    _stack.Press(Key.Enter);
    Assert.Equal(6, number.Value);
    _stack.Press(Key.Right);
    _stack.Press(Key.Enter);
    Assert.Equal(["right"], _events);
    Assert.Equal(6, number.Value);
  }

  private void Open(ValueNavigation navigation) {
    var screen = new Screen(() => Compose.Row(Button("left"), Slider(navigation).Width(240), Button("right"))
      .Align(Alignment.TopLeft)) { IsModal = true, OnBack = () => _events.Add("back") };
    _stack.Screens.Open(screen);
    _stack.Frame();
  }

  private Element Button(string name)
    => Compose.Button(name, () => _events.Add(name));

  private Element Slider(ValueNavigation navigation)
    => Compose.Slider(Bind.TwoWay(_value), 0, 1, 0.05f, TestLook.Slider, navigation: navigation);
}
