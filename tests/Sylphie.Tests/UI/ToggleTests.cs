// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Drawing;
using Sylphie.Core;
using Sylphie.Input;
using Sylphie.UI;

namespace Sylphie.Tests.UI;

public sealed class ToggleTests {
  private readonly Signal<bool> _isOn = new(false);
  private readonly TestStack _stack = new();

  [Fact]
  public void TheThumbShowsTheState() {
    Open();
    var quads = _stack.Draw(0);
    Assert.Equal(new RectangleF(0, 0, 60, 40), TestLook.See(quads, TestLook.TRACK));
    Assert.Equal(new RectangleF(10, 10, 20, 20), TestLook.See(quads, TestLook.THUMB));
    _isOn.Value = true;
    quads = _stack.Frame();
    Assert.Equal(new RectangleF(0, 0, 60, 40), TestLook.See(quads, TestLook.SELECTED));
    Assert.Equal(new RectangleF(30, 10, 20, 20), TestLook.See(quads, TestLook.THUMB));
  }

  [Fact]
  public void AClickChangesIt() {
    Open();
    _stack.Click(5, 5);
    Assert.True(_isOn.Value);
    _stack.Click(40, 20);
    Assert.False(_isOn.Value);
  }

  [Fact]
  public void ConfirmingChangesItInTheSameFrame() {
    Open();
    _stack.Press(Key.Right);
    var quads = _stack.Frame(() => _stack.Input.SetKey(Key.Enter, true));
    Assert.True(_isOn.Value);
    Assert.NotNull(TestLook.See(quads, TestLook.SELECTED));
  }

  [Fact]
  public void TheDirectionsLeaveIt() {
    var clicks = 0;
    _stack.Open(() => Compose.Row(Compose.Toggle(Bind.TwoWay(_isOn), TestLook.Toggle),
      Compose.Button("a", () => clicks++)).Align(Alignment.TopLeft), true);
    _stack.Press(Key.Right);
    _stack.Press(Key.Enter);
    Assert.Equal(1, clicks);
    Assert.False(_isOn.Value);
  }

  [Fact]
  public void ShowsWhatTheGameKept() {
    var writes = 0;
    _stack.Open(() => Compose.Toggle(Bind.TwoWay(() => _isOn.Value, _ => writes++), TestLook.Toggle)
      .Align(Alignment.TopLeft));
    _stack.Click(5, 5);
    _stack.Click(5, 5);
    Assert.Equal(2, writes);
    Assert.NotNull(TestLook.See(_stack.Draw(0), TestLook.TRACK));
  }

  [Fact]
  public void ADisabledOneStaysOnAndDoesNotChange() {
    var style = TestLook.Toggle with {
      Track = TestLook.Toggle.Track with {
        Disabled = new StyleVariation { Outline = new Outline(TestLook.DISABLED, 2) }
      }
    };
    _isOn.Value = true;
    _stack.Open(() => Compose.Toggle(Bind.TwoWay(_isOn), style).Enabled(false).Align(Alignment.TopLeft), true);
    _stack.Click(5, 5);
    _stack.Press(Key.Enter);
    Assert.True(_isOn.Value);
    var quads = _stack.Draw(0);
    Assert.NotNull(TestLook.See(quads, TestLook.SELECTED));
    Assert.NotNull(TestLook.See(quads, TestLook.DISABLED));
  }

  [Fact]
  public void TheStatesAddUp() {
    var style = TestLook.Toggle with {
      Track =
      TestLook.Toggle.Track with { Focused = new StyleVariation { Outline = new Outline(TestLook.FOCUSED, 2) } },
      Thumb = TestLook.Toggle.Thumb with { Hovered = TestLook.Color(TestLook.HOVERED) }
    };
    _isOn.Value = true;
    _stack.Open(() => Compose.Toggle(Bind.TwoWay(_isOn), style).Align(Alignment.TopLeft), true);
    _stack.Press(Key.Right);
    var quads = _stack.Draw(0);
    Assert.NotNull(TestLook.See(quads, TestLook.SELECTED));
    Assert.NotNull(TestLook.See(quads, TestLook.FOCUSED));
    quads = _stack.MovePointer(5, 5);
    Assert.NotNull(TestLook.See(quads, TestLook.SELECTED));
    Assert.NotNull(TestLook.See(quads, TestLook.HOVERED));
  }

  [Fact]
  public void OnlyItsValueSelectsIt()
    => Assert.Throws<InvalidOperationException>(() => Compose.Toggle(Bind.TwoWay(_isOn), TestLook.Toggle)
      .Selected(true));

  [Fact]
  public void TheThumbSlides() {
    var style = TestLook.Toggle with { Slide = Motion.Smooth(0.2f) };
    _stack.Open(() => Compose.Toggle(Bind.TwoWay(_isOn), style).Align(Alignment.TopLeft));
    _isOn.Value = true;
    Assert.Equal(10, TestLook.See(_stack.Draw(0), TestLook.THUMB)?.X);
    Assert.Equal(20, TestLook.See(_stack.Draw(0.1f), TestLook.THUMB)?.X);
    Assert.Equal(30, TestLook.See(_stack.Draw(0.1f), TestLook.THUMB)?.X);
  }

  [Fact]
  public void AScreenThatOpensAgainShowsTheState() {
    var screen = new Screen(() => Compose.Toggle(Bind.TwoWay(_isOn), TestLook.Toggle).Align(Alignment.TopLeft));
    _stack.Screens.Open(screen);
    _isOn.Value = true;
    _stack.Frame();
    _stack.Screens.Close(screen);
    _stack.Screens.Open(screen);
    Assert.NotNull(TestLook.See(_stack.Frame(), TestLook.SELECTED));
  }

  [Fact]
  public void ExplainsItself() {
    _stack.Open(() => Compose.Toggle(Bind.TwoWay(_isOn), TestLook.Toggle)
      .Tooltip(() => TestScreen.Box(10, 10)).Align(Alignment.Center));
    var before = _stack.MovePointer(960, 540).Count;
    Assert.Equal(before + 1, _stack.Draw(1).Count);
  }

  [Fact]
  public void AChangingValueCreatesNoGarbage() {
    Open();
    Assert.Equal(0, TestLook.MeasureGarbage(index =>
    {
      _isOn.Value = index % 2 == 0;
      _stack.Draw(0.01f);
    }));
    Assert.NotNull(TestLook.See(_stack.Draw(0), TestLook.THUMB));
  }

  [Fact]
  public void AValueWithoutSignalsCreatesNoGarbage() {
    var isOn = false;
    _stack.Open(() => Compose.Toggle(Bind.EachFrame(() => isOn, value => isOn = value), TestLook.Toggle), true);
    Assert.Equal(0, TestLook.MeasureGarbage(index =>
    {
      isOn = index % 2 == 0;
      _stack.Draw(0.01f);
    }));
    _stack.Press(Key.Enter);
    Assert.True(isOn);
  }

  private void Open()
    => _stack.Open(() => Compose.Toggle(Bind.TwoWay(_isOn), TestLook.Toggle).Align(Alignment.TopLeft), true);
}
