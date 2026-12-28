// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Sylphie.Core;
using Sylphie.Input;
using Sylphie.UI;

namespace Sylphie.Tests.UI;

/// <summary>When a control tells that a change ended. The slider is above the stepper, whose buttons end at 180.</summary>
public sealed class ValueCommitTests {
  private readonly List<string> _commits = [];
  private readonly Signal<bool> _isEnabled = new(true);
  private readonly Signal<bool> _isThere = new(true);
  private readonly Signal<int> _number = new(5);
  private readonly TestStack _stack = new();
  private readonly Signal<float> _value = new(0.5f);

  [Fact]
  public void ADragCommitsOnceAtTheEnd() {
    Open();
    Down(120, 20);
    _stack.MovePointer(140, 20);
    _stack.MovePointer(160, 20);
    Assert.Empty(_commits);
    Up();
    Assert.Equal(["slider 0.7"], _commits);
    _stack.Frame();
    Assert.Single(_commits);
  }

  [Fact]
  public void AClickOnTheTrackCommits() {
    Open();
    _stack.Click(60, 20);
    Assert.Equal(["slider 0.2"], _commits);
  }

  [Fact]
  public void APressAndAReleaseInTheSameFrameCommit() {
    Open();
    _stack.MovePointer(60, 20);
    _stack.Frame(() =>
    {
      _stack.Input.SetButton(PointerButton.Left, true);
      _stack.Input.SetButton(PointerButton.Left, false);
    });
    Assert.Equal(["slider 0.2"], _commits);
  }

  [Fact]
  public void WhatDoesNotChangeTheValueDoesNotCommit() {
    Open();
    _stack.Click(120, 20);
    _value.Value = 1;
    _stack.Press(Key.Right);
    _stack.Click(230, 20);
    Assert.Empty(_commits);
  }

  [Fact]
  public void AValueThatTheGameRefusedDoesNotCommit() {
    _stack.Open(() => Compose.Slider(Bind.TwoWay(() => _value.Value, _ => { }), 0, 1, 0.05f, TestLook.Slider,
      () => _commits.Add("slider")).Width(240).Align(Alignment.TopLeft), true);
    _stack.Click(60, 20);
    _stack.Press(Key.Right);
    Assert.Empty(_commits);
  }

  [Fact]
  public void AChangeFromOutsideDoesNotCommit() {
    Open();
    _value.Value = 0.1f;
    _number.Value = 9;
    _stack.Frame();
    _stack.Frame();
    Assert.Empty(_commits);
  }

  [Fact]
  public void HoldingADirectionCommitsOnceAtTheEnd() {
    Open();
    _stack.Frame(() => _stack.Input.SetKey(Key.Right, true));
    _stack.Frame(seconds: 0.41f);
    _stack.Frame(seconds: 0.11f);
    Assert.Empty(_commits);
    _stack.Frame(() => _stack.Input.SetKey(Key.Right, false));
    Assert.Equal(["slider 0.65"], _commits);
  }

  [Fact]
  public void GoingFromOneSideToTheOtherIsTheSameChange() {
    Open();
    _stack.Frame(() => _stack.Input.SetKey(Key.Right, true));
    _stack.Frame(() =>
    {
      _stack.Input.SetKey(Key.Right, false);
      _stack.Input.SetKey(Key.Left, true);
    });
    Assert.Empty(_commits);
    _stack.Frame(() => _stack.Input.SetKey(Key.Left, false));
    Assert.Equal(["slider 0.5"], _commits);
  }

  [Fact]
  public void LeavingWithTheDirectionDownCommits() {
    Open();
    _stack.Frame(() => _stack.Input.SetKey(Key.Right, true));
    _stack.Frame(() => _stack.Input.SetKey(Key.Down, true));
    Assert.Equal(["slider 0.55"], _commits);
  }

  [Fact]
  public void TheButtonsOfAStepperCommitOnceAtTheEnd() {
    Open();
    _stack.Click(150, 60);
    Assert.Equal(["stepper 6"], _commits);
    Down(150, 60);
    _stack.Frame(seconds: 0.41f);
    _stack.Frame(seconds: 0.11f);
    Assert.Single(_commits);
    Up();
    Assert.Equal(["stepper 6", "stepper 9"], _commits);
  }

  [Fact]
  public void AnEditCommitsOnceAtTheEnd() {
    Open(ValueNavigation.OnConfirm);
    _stack.Press(Key.Enter);
    _stack.Press(Key.Right);
    _stack.Press(Key.Right);
    Assert.Empty(_commits);
    _stack.Press(Key.Enter);
    Assert.Equal(["slider 0.6"], _commits);
    _stack.Press(Key.Enter);
    _stack.Press(Key.Escape);
    Assert.Single(_commits);
  }

  [Theory]
  [InlineData(false)]
  [InlineData(true)]
  public void DisablingInTheMiddleCommits(bool usesKeys) {
    Open();
    Start(usesKeys);
    _isEnabled.Value = false;
    AssertInterrupted(usesKeys);
  }

  [Theory]
  [InlineData(false)]
  [InlineData(true)]
  public void RemovingInTheMiddleCommits(bool usesKeys) {
    Open();
    Start(usesKeys);
    _isThere.Value = false;
    AssertInterrupted(usesKeys);
  }

  [Theory]
  [InlineData(false)]
  [InlineData(true)]
  public void ClosingTheScreenInTheMiddleCommits(bool usesKeys) {
    var screen = Open();
    Start(usesKeys);
    _stack.Screens.Close(screen);
    AssertInterrupted(usesKeys);
  }

  [Theory]
  [InlineData(false)]
  [InlineData(true)]
  public void ComposingTheScreenAgainInTheMiddleCommits(bool usesKeys) {
    var screen = Open();
    Start(usesKeys);
    screen.Rebuild();
    AssertInterrupted(usesKeys);
  }

  [Theory]
  [InlineData(false)]
  [InlineData(true)]
  public void AModalScreenInTheMiddleCommits(bool usesKeys) {
    Open();
    Start(usesKeys);
    _stack.Screens.Open(new Screen(() => Compose.Text("a")) { IsModal = true });
    AssertInterrupted(usesKeys);
  }

  [Theory]
  [InlineData(false)]
  [InlineData(true)]
  public void AWindowThatLosesTheFocusCommits(bool usesKeys) {
    Open();
    Start(usesKeys);
    _stack.Frame(_stack.Input.ReleaseAll);
    Assert.Single(_commits);
  }

  [Theory]
  [InlineData(false)]
  [InlineData(true)]
  public void WaitingForAButtonOfTheGameCommits(bool usesKeys) {
    Open();
    Start(usesKeys);
    _stack.Player.StartCapture(InterfaceActions.Up);
    _stack.Frame();
    Assert.Single(_commits);
  }

  [Fact]
  public void GoingBackInTheMiddleCommitsBefore() {
    var screen = new Screen(ComposeControls) { IsModal = true, OnBack = () => _commits.Add("back") };
    _stack.Screens.Open(screen);
    _stack.Frame();
    Start(true);
    _stack.Frame(() => _stack.Input.SetKey(Key.Escape, true));
    Assert.Equal(["slider 0.55", "back"], _commits);
  }

  [Fact]
  public void ACommitMayCloseItsScreenAndOpenAnother() {
    var opened = new List<Screen>();
    var next = new Screen(() => TestScreen.Box(10, 10)) { IsModal = true };
    opened.Add(_stack.Open(() => Compose.Slider(Bind.TwoWay(_value), 0, 1, 0.05f, TestLook.Slider, () =>
    {
      _stack.Screens.Close(opened[0]);
      _stack.Screens.Open(next);
      _value.Value = 0;
    }).Width(240).Align(Alignment.TopLeft), true));
    _stack.Click(60, 20);
    Assert.True(next.IsOpen);
    Assert.False(opened[0].IsOpen);
    Assert.Single(_stack.Frame());
  }

  [Fact]
  public void ADragEndsWhenTheControlStartsToLeave() {
    var isShown = new Signal<bool>(true);
    var fade = new Transition { Opacity = 0, Motion = Motion.Smooth(1), Leave = Motion.Smooth(1) };
    _stack.Open(() => Compose.Stack(Compose.When(() => isShown.Value,
      () => Compose.Slider(Bind.TwoWay(_value), 0, 1, 0.05f, TestLook.Slider, () => _commits.Add("slider")).Width(240)
        .Align(Alignment.TopLeft).Transition(fade))), true);
    _stack.Frame(seconds: 1);
    _stack.MovePointer(60, 20);
    _stack.Frame(() => _stack.Input.SetButton(PointerButton.Left, true));
    var value = _value.Value;
    isShown.Value = false;
    _stack.Frame();
    // It is still on the screen, but does not follow the pointer anymore.
    _stack.MovePointer(200, 20);
    Assert.NotEmpty(_stack.Frame(seconds: 0.1f));
    Assert.Equal(value, _value.Value);
    Assert.Equal(["slider"], _commits);
  }

  [Theory]
  [InlineData(ValueNavigation.Direct)]
  [InlineData(ValueNavigation.OnConfirm)]
  public void AGameThatTakesTheFocusEndsTheChange(ValueNavigation navigation) {
    var screen = _stack.Open(() => Compose.Slider(Bind.TwoWay(_value), 0, 1, 0.05f, TestLook.Slider,
      () => _commits.Add("slider"), navigation).Width(240).Align(Alignment.TopLeft));
    _stack.Screens.Focus(screen);
    _stack.Frame();
    if (navigation == ValueNavigation.OnConfirm) { _stack.Press(Key.Enter); }

    _stack.Frame(() => _stack.Input.SetKey(Key.Right, true));
    Assert.Empty(_commits);
    _stack.Screens.Blur();
    _stack.Frame();
    _stack.Frame();
    Assert.Equal(["slider"], _commits);
    Assert.Null(TestLook.See(_stack.Draw(0), TestLook.PRESSED));
  }

  [Fact]
  public void AnotherControlEndsTheChangeOfTheFirst() {
    Open();
    _stack.Frame(() => _stack.Input.SetKey(Key.Right, true));
    Down(150, 60);
    Assert.Equal(["slider 0.55"], _commits);
    Up();
    Assert.Equal(["slider 0.55", "stepper 6"], _commits);
  }

  [Fact]
  public void TheKeyboardWaitsForTheEndOfADrag() {
    Open();
    Down(140, 20);
    _stack.Press(Key.Right);
    _stack.Press(Key.Down);
    _stack.Press(Key.Escape);
    Assert.Equal(0.6f, _value.Value);
    Assert.Empty(_commits);
    Up();
    Assert.Equal(["slider 0.6"], _commits);
  }

  private Screen Open(ValueNavigation navigation = ValueNavigation.Direct)
    => _stack.Open(() => ComposeControls(navigation), true);

  private Element ComposeControls()
    => ComposeControls(ValueNavigation.Direct);

  private Element ComposeControls(ValueNavigation navigation)
    => Compose.Column(Compose.When(() => _isThere.Value, () => Compose.Slider(Bind.TwoWay(_value), 0, 1, 0.05f,
          TestLook.Slider, () => _commits.Add(FormattableString.Invariant($"slider {_value.Value}")), navigation)
        .Width(240)),
      Compose.Stepper(Bind.TwoWay(_number), 0, 10, 1, TestLook.Stepper,
        () => _commits.Add(FormattableString.Invariant($"stepper {_number.Value}")), navigation).Width(180)
    ).Enabled(Bind.OneWay(_isEnabled)).Align(Alignment.TopLeft);

  /// <summary>Changes the slider and does not let go.</summary>
  private void Start(bool usesKeys) {
    if (usesKeys) { _stack.Frame(() => _stack.Input.SetKey(Key.Right, true)); }
    else { Down(60, 20); }

    Assert.Empty(_commits);
  }

  /// <summary>The change ended, and what the player does next is not part of it.</summary>
  private void AssertInterrupted(bool usesKeys) {
    var value = _value.Value;
    _stack.Frame();
    _stack.Frame();
    Assert.Equal([FormattableString.Invariant($"slider {(usesKeys ? 0.55f : 0.2f)}")], _commits);
    _stack.MovePointer(200, 20);
    _stack.Frame(seconds: 1);
    Up();
    _stack.Frame(() => _stack.Input.SetKey(Key.Right, false));
    Assert.Equal(value, _value.Value);
    Assert.Single(_commits);
  }

  private void Down(float x, float y) {
    _stack.MovePointer(x, y);
    _stack.Frame(() => _stack.Input.SetButton(PointerButton.Left, true));
  }

  private void Up()
    => _stack.Frame(() => _stack.Input.SetButton(PointerButton.Left, false));
}
