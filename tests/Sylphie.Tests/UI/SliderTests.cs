// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Drawing;
using System.Numerics;
using Sylphie.Core;
using Sylphie.Input;
using Sylphie.UI;

namespace Sylphie.Tests.UI;

/// <summary>A slider whose thumb goes from 20 to 220 pixels, so that each step of 0.05 has 10.</summary>
public sealed class SliderTests {
  private readonly TestStack _stack = new();
  private readonly Signal<float> _value = new(0.5f);

  [Fact]
  public void ThePartsFollowTheValue() {
    Open(false);
    var quads = _stack.Draw(0);
    Assert.Equal(new RectangleF(0, 15, 240, 10), TestLook.See(quads, TestLook.TRACK));
    Assert.Equal(new RectangleF(0, 15, 120, 10), TestLook.See(quads, TestLook.FILL));
    Assert.Equal(new RectangleF(100, 0, 40, 40), TestLook.See(quads, TestLook.THUMB));
    _value.Value = 1;
    quads = _stack.Frame();
    Assert.Equal(new RectangleF(200, 0, 40, 40), TestLook.See(quads, TestLook.THUMB));
    Assert.Equal(new RectangleF(0, 15, 220, 10), TestLook.See(quads, TestLook.FILL));
    // It is cut, so its corners stay as they are.
    Assert.Equal(new RectangleF(0, 15, 240, 10), TestLook.Find(quads, TestLook.FILL)?.Area);
  }

  [Theory]
  [InlineData(-3, 0)]
  [InlineData(3, 200)]
  [InlineData(float.NaN, 0)]
  [InlineData(float.PositiveInfinity, 200)]
  public void AValueOutsideAppearsAtTheLimitAndStays(float value, float x) {
    _value.Value = value;
    Open(false);
    Assert.Equal(x, TestLook.See(_stack.Draw(0), TestLook.THUMB)?.X);
    Assert.Equal(value, _value.Value);
  }

  [Theory]
  [InlineData(60, 0.2f)]
  [InlineData(64, 0.2f)]
  [InlineData(66, 0.25f)]
  [InlineData(1, 0)]
  [InlineData(239, 1)]
  public void AClickOnTheTrackTakesTheThumbThere(float x, float expected) {
    Open();
    _stack.Click(x, 20);
    Assert.Equal(expected, _value.Value);
  }

  [Fact]
  public void APressOnTheThumbDoesNotMoveIt() {
    var writes = 0;
    _stack.Open(() => Compose.Slider(
      Bind.TwoWay(() => _value.Value, value => (_value.Value, writes) = (value, writes + 1)),
      0, 1, 0.05f, TestLook.Slider).Width(240).Align(Alignment.TopLeft), true);
    _value.Value = 0.52f;
    _stack.Click(138, 20);
    Assert.Equal((0.52f, 0), (_value.Value, writes));
    // The thumb goes along with the point where the player took it.
    Drag(138, 158);
    Assert.Equal((0.6f, 1), (_value.Value, writes));
  }

  [Fact]
  public void ADragGoesOnOutside() {
    Open();
    Down(120, 20);
    _stack.MovePointer(160, 900);
    Assert.Equal(0.7f, _value.Value);
    _stack.MovePointer(1900, 1000);
    Assert.Equal(1, _value.Value);
    _stack.MovePointer(0, 0);
    Assert.Equal(0, _value.Value);
    Up();
    _stack.MovePointer(120, 20);
    Assert.Equal(0, _value.Value);
  }

  [Fact]
  public void WhatChangesOnTheReleaseCounts() {
    Open();
    Down(120, 20);
    _stack.Frame(() =>
    {
      _stack.Input.MovePointer(new Vector2(160, 20), new Vector2(1920, 1080));
      _stack.Input.SetButton(PointerButton.Left, false);
    });
    Assert.Equal(0.7f, _value.Value);
  }

  [Fact]
  public void ADragKeepsTheLookAndTheClickOfTheGameAway() {
    _stack.Open(() => Compose.Stack(Compose.Slider(Bind.TwoWay(_value), 0, 1, 0.05f, TestLook.Slider).Width(240)
      .Align(Alignment.TopLeft)));
    Down(120, 20);
    var quads = _stack.MovePointer(900, 900);
    Assert.NotNull(TestLook.See(quads, TestLook.PRESSED));
    Assert.True(_stack.Screens.IsPointerOver);
    Up();
    Assert.True(_stack.Screens.IsPointerOver);
    quads = _stack.Frame();
    Assert.False(_stack.Screens.IsPointerOver);
    Assert.NotNull(TestLook.See(quads, TestLook.THUMB));
  }

  [Fact]
  public void ADragDoesNotHighlightTheOthers() {
    var hovered = TestLook.Plain(TestLook.NUMBER) with { Hovered = TestLook.Color(TestLook.SELECTED) };
    _stack.Open(() => Compose.Column(Slider().Width(240),
      Compose.Button("a", () => { }).Style(hovered)).Align(Alignment.TopLeft), true);
    Down(120, 20);
    Assert.Null(TestLook.See(_stack.MovePointer(5, 50), TestLook.SELECTED));
    Up();
    Assert.NotNull(TestLook.See(_stack.Frame(), TestLook.SELECTED));
  }

  [Fact]
  public void ADragDoesNotTakeWhatIsAround() {
    _stack.Open(() => Compose.Stack(Slider().Width(240)).Align(Alignment.TopLeft)
      .Drag(() => "a", _ => TestScreen.Box(10, 10)), true);
    Down(120, 20);
    _stack.MovePointer(180, 20);
    Assert.Null(_stack.Screens.Dragged);
    Assert.Equal(0.8f, _value.Value);
  }

  [Fact]
  public void ADragWritesOnlyWhenTheStepChanges() {
    var writes = new List<float>();
    // The game refuses more than a half.
    _stack.Open(() => Compose.Slider(Bind.TwoWay(() => _value.Value, value =>
    {
      writes.Add(value);
      _value.Value = MathF.Min(value, 0.5f);
    }), 0, 1, 0.05f, TestLook.Slider).Width(240).Align(Alignment.TopLeft), true);
    Down(120, 20);
    _stack.MovePointer(140, 20);
    _stack.MovePointer(141, 20);
    _stack.Frame();
    Assert.Equal([0.6f], writes);
    Assert.Equal(100, TestLook.See(_stack.Draw(0), TestLook.PRESSED)?.X);
  }

  [Fact]
  public void AnotherValueDuringADragStaysUntilThePointerMoves() {
    Open();
    Down(120, 20);
    _stack.MovePointer(140, 20);
    _value.Value = 0.1f;
    _stack.Frame();
    Assert.Equal(0.1f, _value.Value);
    _stack.MovePointer(150, 20);
    Assert.Equal(0.65f, _value.Value);
  }

  [Fact]
  public void TheDirectionsChangeItWithinTheLimits() {
    Open();
    _stack.Press(Key.Right);
    Assert.Equal(0.55f, _value.Value);
    _stack.Press(Key.Left);
    _stack.Press(Key.Left);
    Assert.Equal(0.45f, _value.Value);
    for (var press = 0; press < 30; press++) _stack.Press(Key.Left);

    Assert.Equal(0, _value.Value);
  }

  [Fact]
  public void ADirectionStartsFromWhatTheGameHasNow() {
    Open();
    _stack.Frame(() =>
    {
      _value.Value = 0.8f;
      _stack.Input.SetKey(Key.Right, true);
    });
    Assert.Equal(0.85f, _value.Value);
  }

  [Fact]
  public void HoldingADirectionRepeatsIt() {
    Open();
    _stack.Frame(() => _stack.Input.SetKey(Key.Right, true));
    Assert.Equal(0.55f, _value.Value);
    _stack.Frame(seconds: 0.3f);
    Assert.Equal(0.55f, _value.Value);
    _stack.Frame(seconds: 0.11f);
    _stack.Frame(seconds: 0.11f);
    Assert.Equal(0.65f, _value.Value);
    _stack.Frame(() => _stack.Input.SetKey(Key.Right, false), 1);
    Assert.Equal(0.65f, _value.Value);
  }

  [Fact]
  public void WorksWithAController() {
    Open();
    _stack.Input.SetGamepad(true);
    _stack.Press(GamepadButton.DpadRight);
    Assert.Equal(0.55f, _value.Value);
  }

  [Fact]
  public void ADisabledOneDoesNotChange() {
    _stack.Open(() => Slider().Enabled(false).Width(240).Align(Alignment.TopLeft), true);
    _stack.Click(200, 20);
    _stack.Press(Key.Right);
    Assert.Equal(0.5f, _value.Value);
    Assert.NotNull(TestLook.See(_stack.Draw(0), TestLook.DISABLED));
  }

  [Fact]
  public void ShowsTheFocusAndThePointer() {
    Open();
    _stack.Press(Key.Right);
    Assert.NotNull(TestLook.See(_stack.Draw(0), TestLook.FOCUSED));
    Assert.NotNull(TestLook.See(_stack.MovePointer(5, 5), TestLook.HOVERED));
  }

  [Fact]
  public void CanBeWhereTheScreenStartsAndExplainItself() {
    _stack.Open(() => Compose.Column(Compose.Button("a", () => { }),
      Slider().InitialFocus().Tooltip(() => TestScreen.Box(10, 10))).Align(Alignment.Center), true);
    _stack.Press(Key.Right);
    Assert.Equal(0.55f, _value.Value);
    var before = _stack.Draw(0).Count;
    Assert.Equal(before + 1, _stack.Draw(1).Count);
  }

  [Fact]
  public void FollowsTheSizeOfTheWindow() {
    Open();
    _stack.Resize(960, 540);
    _stack.Click(30, 10);
    Assert.Equal(0.2f, _value.Value);
    Assert.Equal(new RectangleF(20, 0, 20, 20), TestLook.See(_stack.Draw(0), TestLook.HOVERED));
  }

  [Fact]
  public void WithoutSpaceForTheThumbADragDoesNothing() {
    _stack.Open(() => Slider().Width(30).Align(Alignment.TopLeft), true);
    Down(2, 20);
    _stack.MovePointer(29, 20);
    Assert.Equal(0.5f, _value.Value);
  }

  [Theory]
  [InlineData(0, 1, 0)]
  [InlineData(0, 1, -0.1f)]
  [InlineData(0, 1, float.NaN)]
  [InlineData(0, 1, float.PositiveInfinity)]
  [InlineData(1, 1, 0.1f)]
  [InlineData(1, 0, 0.1f)]
  [InlineData(float.NaN, 1, 0.1f)]
  [InlineData(0, float.PositiveInfinity, 0.1f)]
  public void RefusesLimitsAndStepsThatMakeNoSense(float minimum, float maximum, float step)
    => Assert.Throws<ArgumentOutOfRangeException>(()
      => Compose.Slider(Bind.TwoWay(_value), minimum, maximum, step, TestLook.Slider));

  [Fact]
  public void AChangingValueCreatesNoGarbage() {
    Open();
    Down(120, 20);
    Assert.Equal(0, TestLook.MeasureGarbage(index =>
    {
      _stack.Input.BeginFrame();
      _stack.Input.MovePointer(new Vector2(20 + index * 4, 20), new Vector2(1920, 1080));
      _stack.Draw(0.01f);
    }));
    Assert.Equal(1, _value.Value, 0.05f);
  }

  /// <summary>Opens a screen, which shows the focus at once when it is modal.</summary>
  private void Open(bool isModal = true)
    => _stack.Open(() => Slider().Width(240).Align(Alignment.TopLeft), isModal);

  private Element Slider()
    => Compose.Slider(Bind.TwoWay(_value), 0, 1, 0.05f, TestLook.Slider);

  private void Down(float x, float y) {
    _stack.MovePointer(x, y);
    _stack.Frame(() => _stack.Input.SetButton(PointerButton.Left, true));
  }

  private void Up()
    => _stack.Frame(() => _stack.Input.SetButton(PointerButton.Left, false));

  private void Drag(float from, float to) {
    Down(from, 20);
    _stack.MovePointer(to, 20);
    Up();
  }
}
