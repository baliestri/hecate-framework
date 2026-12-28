// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Drawing;
using Sylphie.Core;
using Sylphie.Input;
using Sylphie.UI;

namespace Sylphie.Tests.UI;

/// <summary>A stepper with a button from 0 to 40 pixels, another one from 140 to 180, and the number between them.</summary>
public sealed class StepperTests {
  private readonly Signal<int> _number = new(12);
  private readonly TestStack _stack = new();

  [Fact]
  public void HasTwoButtonsAndTheNumber() {
    Open(false);
    var quads = _stack.Draw(0);
    Assert.Equal(new RectangleF(0, 0, 40, 40), TestLook.See(quads, TestLook.BACK));
    Assert.Equal(new RectangleF(40, 0, 100, 40), TestLook.See(quads, TestLook.NUMBER));
    Assert.Equal(new RectangleF(140, 0, 40, 40), TestLook.See(quads, TestLook.FORWARD));
    // The minus, the plus, and two digits.
    Assert.Equal(3 + 4, quads.Count);
    _number.Value = 5;
    Assert.Equal(3 + 3, _stack.Frame().Count);
  }

  [Fact]
  public void TheNumberTakesTheRestOfTheWidth() {
    _stack.Open(() => Stepper().Width(300).Align(Alignment.TopLeft));
    Assert.Equal(new RectangleF(260, 0, 40, 40), TestLook.See(_stack.Draw(0), TestLook.FORWARD));
  }

  [Fact]
  public void ALongNumberStaysInOneLine() {
    var style = TestLook.Stepper with { ValueWidth = 10 };
    _number.Value = 1_000_000;
    _stack.Open(() => Compose.Stepper(Bind.TwoWay(_number), 0, int.MaxValue, 1, style).Align(Alignment.TopLeft));
    var area = TestLook.See(_stack.Draw(0), TestLook.NUMBER);
    Assert.True(area is { Width: > 60, Height: 40 });
  }

  [Fact]
  public void TheButtonsTakeSteps() {
    Open();
    _stack.Click(150, 20);
    Assert.Equal(14, _number.Value);
    _stack.Click(10, 20);
    _stack.Click(10, 20);
    Assert.Equal(10, _number.Value);
    // The number itself does nothing.
    _stack.Click(90, 20);
    Assert.Equal(10, _number.Value);
  }

  [Fact]
  public void TheButtonsHaveTheTextsOfTheStyle() {
    Open(false);
    var before = _stack.Draw(0).Count;
    var style = TestLook.Stepper with { DecrementText = "<<", IncrementText = ">>" };
    var stack = new TestStack();
    stack.Open(() => Compose.Stepper(Bind.TwoWay(_number), 0, 20, 2, style).Align(Alignment.TopLeft));
    Assert.Equal(before + 2, stack.Draw(0).Count);
  }

  [Fact]
  public void ALongFrameChangesItOnce() {
    Open();
    _stack.MovePointer(150, 20);
    _stack.Frame(() => _stack.Input.SetButton(PointerButton.Left, true), 2);
    Assert.Equal(14, _number.Value);
  }

  [Fact]
  public void HoldingAButtonRepeatsItWhileThePointerIsThere() {
    Open();
    Down(150, 20);
    Assert.Equal(14, _number.Value);
    _stack.Frame(seconds: 0.41f);
    _stack.Frame(seconds: 0.11f);
    Assert.Equal(18, _number.Value);
    _stack.MovePointer(90, 20);
    _stack.Frame(seconds: 1);
    Assert.Equal(18, _number.Value);
    _stack.MovePointer(150, 20);
    _stack.Frame(seconds: 1);
    Assert.Equal(20, _number.Value);
  }

  [Fact]
  public void AButtonAtItsLimitIsDisabled() {
    _number.Value = 30;
    Open();
    var quads = Down(150, 20);
    Assert.Equal(32, _number.Value);
    Assert.Equal(new RectangleF(140, 0, 40, 40), TestLook.See(quads, TestLook.DISABLED));
    _stack.Frame(seconds: 1);
    Assert.Equal(32, _number.Value);
    Up();
    _stack.Click(150, 20);
    Assert.Equal(32, _number.Value);
    quads = _stack.Frame(() => _number.Value = 2);
    Assert.Equal(new RectangleF(0, 0, 40, 40), TestLook.See(quads, TestLook.DISABLED));
    Assert.NotNull(TestLook.See(quads, TestLook.FORWARD));
  }

  [Fact]
  public void ADisabledOneDoesNotChange() {
    var isEnabled = new Signal<bool>(false);
    _stack.Open(() => Stepper().Enabled(Bind.OneWay(isEnabled)).Align(Alignment.TopLeft), true);
    _stack.Click(150, 20);
    _stack.Press(Key.Right);
    Assert.Equal(12, _number.Value);
    Assert.Equal(2, _stack.Draw(0).Count(quad => quad.Color == UiColor.FromRgb(TestLook.DISABLED)));
    isEnabled.Value = true;
    _stack.Frame();
    _stack.Click(150, 20);
    Assert.Equal(14, _number.Value);
  }

  [Fact]
  public void IsASingleStopOfTheFocus() {
    var clicks = 0;
    _stack.Open(() => Compose.Column(Stepper(), Compose.Button("a", () => clicks++)).Align(Alignment.TopLeft), true);
    _stack.Press(Key.Right);
    _stack.Press(Key.Right);
    Assert.Equal(16, _number.Value);
    Assert.NotNull(TestLook.See(_stack.Draw(0), TestLook.FOCUSED));
    _stack.Press(Key.Down);
    _stack.Press(Key.Enter);
    Assert.Equal(1, clicks);
    _stack.Press(Key.Up);
    _stack.Press(Key.Left);
    Assert.Equal(14, _number.Value);
  }

  [Fact]
  public void AClickOnAButtonGivesTheFocusToTheWhole() {
    _stack.Open(() => Compose.Column(Compose.Button("a", () => { }).Height(20), Stepper()).Align(Alignment.TopLeft),
      true);
    _stack.Click(150, 40);
    _stack.Press(Key.Right);
    Assert.Equal(16, _number.Value);
    Assert.NotNull(TestLook.See(_stack.Draw(0), TestLook.FOCUSED));
  }

  [Fact]
  public void TheRangeDoesNotNeedToBeDivisible() {
    _stack.Open(() => Compose.Stepper(Bind.TwoWay(_number), 0, 15, 10, TestLook.Stepper).Align(Alignment.TopLeft),
      true);
    _stack.Press(Key.Right);
    Assert.Equal(15, _number.Value);
    _stack.Press(Key.Left);
    Assert.Equal(10, _number.Value);
  }

  [Theory]
  [InlineData(0, 10, 0)]
  [InlineData(0, 10, -1)]
  [InlineData(10, 10, 1)]
  [InlineData(11, 10, 1)]
  public void RefusesLimitsAndStepsThatMakeNoSense(int minimum, int maximum, int step)
    => Assert.Throws<ArgumentOutOfRangeException>(()
      => Compose.Stepper(Bind.TwoWay(_number), minimum, maximum, step, TestLook.Stepper));

  [Fact]
  public void CreatesNoGarbageWhileStill() {
    Open();
    _stack.Press(Key.Right);
    Assert.Equal(0, TestLook.MeasureGarbage(_ => _stack.Draw(0.01f)));
    Assert.Equal(14, _number.Value);
  }

  /// <summary>Opens a screen, which shows the focus at once when it is modal.</summary>
  private void Open(bool isModal = true)
    => _stack.Open(() => Stepper().Align(Alignment.TopLeft), isModal);

  private Element Stepper()
    => Compose.Stepper(Bind.TwoWay(_number), 2, 32, 2, TestLook.Stepper);

  private IReadOnlyList<UiQuad> Down(float x, float y) {
    _stack.MovePointer(x, y);
    return _stack.Frame(() => _stack.Input.SetButton(PointerButton.Left, true));
  }

  private void Up()
    => _stack.Frame(() => _stack.Input.SetButton(PointerButton.Left, false));
}
