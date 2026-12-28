// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Drawing;
using Sylphie.Core;
using Sylphie.Input;
using Sylphie.UI;

namespace Sylphie.Tests.UI;

public sealed class ProgressTests {
  private readonly TestStack _stack = new();

  [Theory]
  [InlineData(FillDirection.Right, 0, 0, 50, 10)]
  [InlineData(FillDirection.Left, 150, 0, 50, 10)]
  public void GrowsToASide(FillDirection direction, float x, float y, float width, float height) {
    _stack.Open(() => Compose.Progress(0.25f, TestLook.Progress, direction).Width(200).Align(Alignment.TopLeft));
    var quads = _stack.Draw(0);
    Assert.Equal(new RectangleF(0, 0, 200, 10), TestLook.See(quads, TestLook.TRACK));
    Assert.Equal(new RectangleF(x, y, width, height), TestLook.See(quads, TestLook.FILL));
  }

  [Theory]
  [InlineData(FillDirection.Up, 150)]
  [InlineData(FillDirection.Down, 0)]
  public void GrowsUpAndDown(FillDirection direction, float y) {
    _stack.Open(() => Compose.Progress(0.25f, TestLook.Progress, direction).Height(200).Align(Alignment.TopLeft));
    var quads = _stack.Draw(0);
    Assert.Equal(new RectangleF(0, 0, 10, 200), TestLook.See(quads, TestLook.TRACK));
    Assert.Equal(new RectangleF(0, y, 10, 50), TestLook.See(quads, TestLook.FILL));
  }

  [Fact]
  public void TheFullPartIsCutInsteadOfStretched() {
    _stack.Open(() => Compose.Progress(0.05f, TestLook.Progress).Width(200).Align(Alignment.TopLeft));
    var fill = TestLook.Find(_stack.Draw(0), TestLook.FILL);
    Assert.Equal(new RectangleF(0, 0, 200, 10), fill?.Area);
    Assert.Equal(new RectangleF(0, 0, 10, 10), fill?.Clip);
  }

  [Theory]
  [InlineData(-1, null)]
  [InlineData(0, null)]
  [InlineData(1, 200f)]
  [InlineData(7, 200f)]
  [InlineData(float.NaN, null)]
  [InlineData(float.PositiveInfinity, 200f)]
  [InlineData(float.NegativeInfinity, null)]
  public void StaysBetweenEmptyAndFull(float value, float? width) {
    _stack.Open(() => Compose.Progress(value, TestLook.Progress).Width(200).Align(Alignment.TopLeft));
    var quads = _stack.Draw(0);
    Assert.NotNull(TestLook.See(quads, TestLook.TRACK));
    Assert.Equal(width, TestLook.See(quads, TestLook.FILL)?.Width);
  }

  [Fact]
  public void StaysAtTheMiddleOfATallerRow() {
    _stack.Open(() => Compose.Row(TestScreen.Box(10, 50), Compose.Progress(1, TestLook.Progress).Width(200))
      .Align(Alignment.TopLeft));
    Assert.Equal(new RectangleF(10, 20, 200, 10), TestLook.See(_stack.Draw(0), TestLook.TRACK));
  }

  [Fact]
  public void FollowsItsValueAndItsStyle() {
    var value = new Signal<float>(0.5f);
    var isLow = new Signal<bool>(false);
    var low = TestLook.Progress with { Fill = TestLook.Plain(TestLook.SELECTED), Thickness = 20 };
    _stack.Open(() => Compose.Progress(Bind.OneWay(value), Bind.OneWay(() => isLow.Value ? low : TestLook.Progress))
      .Width(200).Align(Alignment.TopLeft));
    value.Value = 0.1f;
    Assert.Equal(20, TestLook.See(_stack.Frame(), TestLook.FILL)?.Width);
    isLow.Value = true;
    var quads = _stack.Frame();
    Assert.Null(TestLook.See(quads, TestLook.FILL));
    Assert.Equal(new RectangleF(0, 0, 20, 20), TestLook.See(quads, TestLook.SELECTED));
  }

  [Fact]
  public void TakesNoFocus() {
    var clicks = 0;
    _stack.Open(() => Compose.Column(Compose.Progress(0.5f, TestLook.Progress),
      Compose.Button("a", () => clicks++)), true);
    _stack.Press(Key.Enter);
    _stack.Press(Key.Enter);
    Assert.InRange(clicks, 1, 2);
    _stack.Press(Key.Up);
    var before = clicks;
    _stack.Press(Key.Enter);
    Assert.Equal(before + 1, clicks);
  }

  [Fact]
  public void AButtonWithAProgressStillWorks() {
    var clicks = 0;
    _stack.Open(() => Compose.Button(Compose.Progress(0.5f, TestLook.Progress), () => clicks++).Width(200)
      .Align(Alignment.TopLeft));
    _stack.Click(50, 5);
    Assert.Equal(1, clicks);
  }

  [Fact]
  public void AChangingValueCreatesNoGarbage() {
    var value = 0f;
    var signal = new Signal<float>(0);
    _stack.Open(() => Compose.Column(Compose.Progress(Bind.EachFrame(() => value), TestLook.Progress),
      Compose.Progress(Bind.OneWay(signal), TestLook.Progress)));
    Assert.Equal(0, TestLook.MeasureGarbage(index =>
    {
      signal.Value = value = index / 50f;
      _stack.Draw(0.01f);
    }));
    Assert.Equal(2, _stack.Draw(0).Count(quad => quad.Color == UiColor.FromRgb(TestLook.FILL)));
  }
}
