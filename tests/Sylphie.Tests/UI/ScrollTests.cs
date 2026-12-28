// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Drawing;
using System.Numerics;
using Sylphie.Input;
using Sylphie.UI;
using Fill = Sylphie.UI.Fill;

namespace Sylphie.Tests.UI;

public sealed class ScrollTests {
  private readonly List<int> _clicks = [];
  private readonly TestStack _stack = new();

  [Fact]
  public void TheWheelMovesTheContentUpToItsEnd() {
    _stack.Open(() => CreateList(10).Height(100));
    Turn(-1);
    Assert.Equal(-80, GetTop());
    Turn(-10);
    Assert.Equal(-300, GetTop());
    Turn(20);
    Assert.Equal(0, GetTop());
  }

  [Fact]
  public void ShortContentDoesNotMove() {
    _stack.Open(() => CreateList(2).Height(100));
    Turn(-1);
    Assert.Equal(0, GetTop());
  }

  [Fact]
  public void WhatIsOutsideIsNeitherDrawnNorClicked() {
    _stack.Open(() => CreateList(10).Height(100));
    Assert.Equal([40, 40, 20], _stack.Frame()
      .Select(quad => RectangleF.Intersect(quad.Area, quad.Clip).Height));
    _stack.Click(50, 130);
    Assert.Empty(_clicks);
    Turn(-1);
    _stack.Click(50, 10);
    Assert.Equal([2], _clicks);
  }

  [Fact]
  public void TheFocusMovesTheContent() {
    _stack.Open(() => CreateList(10).Height(100), true);
    _stack.Press(Key.Down);
    Assert.Equal(0, GetTop());
    _stack.Press(Key.Down);
    Assert.Equal(-20, GetTop());
    _stack.Press(Key.Up);
    Assert.Equal(-20, GetTop());
    _stack.Press(Key.Up);
    Assert.Equal(0, GetTop());
  }

  [Fact]
  public void TheFirstAndLastControlsShowWhatIsBeyondThem() {
    _stack.Open(() => Compose.Scroll(Compose.Column(TestScreen.Box(100, 50), CreateButton(0), CreateButton(1),
      CreateButton(2), TestScreen.Box(100, 50))).Height(100), true);
    Assert.Equal(0, _stack.Frame()[0].Area.Y);
    _stack.Press(Key.Down);
    _stack.Press(Key.Down);
    // The content has 220 pixels, so its end shows from 120 on.
    Assert.Equal(new RectangleF(0, 50, 1920, 50), _stack.Frame()[^1].Area with { X = 0, Width = 1920 });
    _stack.Press(Key.Up);
    _stack.Press(Key.Up);
    Assert.Equal(new RectangleF(0, 0, 100, 50), _stack.Frame()[0].Area);
  }

  [Fact]
  public void GrowTakesWhatIsLeftInAColumn() {
    _stack.Open(() => Compose.Column(TestScreen.Box(100, 30), CreateList(10).Grow(), TestScreen.Box(100, 20))
      .Height(150).Align(Alignment.TopLeft));
    Assert.Equal(new RectangleF(0, 130, 100, 20), _stack.Frame()[^1].Area);
  }

  [Fact]
  public void TheFocusOnlyLeavesAScrollAtItsEnd() {
    _stack.Open(() => Compose.Column(CreateList(5).Height(100), CreateButton(9)), true);
    for (var index = 0; index < 4; index++) _stack.Press(Key.Down);

    _stack.Press(Key.Enter);
    _stack.Press(Key.Down);
    _stack.Press(Key.Enter);
    _stack.Press(Key.Up);
    _stack.Press(Key.Enter);
    Assert.Equal([4, 9, 4], _clicks);
  }

  [Fact]
  public void AnInnerScrollGivesTheWheelToTheOuterOneAtItsEnd() {
    _stack.Open(() => Compose.Scroll(Compose.Column(CreateList(3).Height(100), TestScreen.Box(100, 200)))
      .Height(150));
    Turn(-1);
    Assert.Equal(-20, GetTop());
    Turn(-1);
    Assert.Equal(-100, GetTop());
  }

  [Fact]
  public void WithAMotionTheContentSlides() {
    OpenSliding();
    Turn(-1);
    Assert.Equal(0, _stack.Frame()[0].Area.Y);
    Assert.Equal(-40, GetTop(0.5f));
    Assert.Equal(-80, GetTop(0.5f));
  }

  [Fact]
  public void EachStepOfTheWheelAddsToWhereItGoes() {
    OpenSliding();
    Turn(-1);
    GetTop(0.5f);
    Turn(-1);
    Assert.Equal(-40, GetTop());
    Assert.Equal(-100, GetTop(0.5f));
    Assert.Equal(-160, GetTop(0.5f));
  }

  [Fact]
  public void ThePointerUsesWhatIsOnTheScreen() {
    OpenSliding();
    Turn(-1);
    _stack.Click(50, 10);
    GetTop(0.5f);
    _stack.Click(50, 10);
    GetTop(0.5f);
    _stack.Click(50, 10);
    Assert.Equal([0, 1, 2], _clicks);
  }

  [Fact]
  public void TheFocusDoesNotWaitForTheContent() {
    OpenSliding(true);
    for (var index = 0; index < 5; index++) _stack.Press(Key.Down);

    _stack.Press(Key.Enter);
    Assert.Equal([5], _clicks);
    Assert.Equal(0, GetTop());
    Assert.Equal(-140, GetTop(1));
  }

  [Fact]
  public void AScreenOpensAtTheFocusWithoutSliding() {
    _stack.Open(() => Compose.Scroll(Compose.Column(CreateButton(0), CreateButton(1), CreateButton(2),
      CreateButton(3).InitialFocus(), CreateButton(4)), Motion.Smooth(1)).Height(100), true);
    Assert.Equal(-60, GetTop());
  }

  [Fact]
  public void ABounceDoesNotShowWhatIsBeyondTheEnd() {
    _stack.Open(() => CreateList(10, Motion.Bounce(1)).Height(100));
    Turn(-10);
    Assert.Equal(-300, GetTop(0.6f));
  }

  [Fact]
  public void WithoutAnimationTheContentGoesAtOnce() {
    OpenSliding();
    Turn(-1);
    _stack.Screens.IsAnimated = false;
    Assert.Equal(-80, GetTop());
    Turn(1);
    Assert.Equal(0, GetTop());
  }

  [Fact]
  public void ASlidingScrollCreatesNoGarbage() {
    _stack.Open(() => CreateList(10, Motion.Smooth(100)).Height(100));
    Turn(-1);
    // Other threads of the suite may disturb a round, but not all of them.
    var least = Enumerable.Range(0, 10).Min(_ =>
    {
      var before = GC.GetAllocatedBytesForCurrentThread();
      for (var frame = 0; frame < 50; frame++) _stack.Draw(0.01f);

      return GC.GetAllocatedBytesForCurrentThread() - before;
    });
    Assert.Equal(0, least);
  }

  [Fact]
  public void AStillScrollCreatesNoGarbage() {
    var atlas = new Atlas([TestScreen.Face], []);
    atlas.Update(1080, 0);
    var (stack, canvas, player) = (new ScreenStack(atlas), new Canvas(atlas),
      new PlayerInput(new InputState(), InterfaceActions.Map));
    stack.Open(new Screen(() => CreateList(5).Height(100)) { IsModal = true });
    // Other threads of the suite may disturb a round, but not all of them.
    var least = Enumerable.Range(0, 10).Min(_ =>
    {
      var before = GC.GetAllocatedBytesForCurrentThread();
      for (var frame = 0; frame < 50; frame++) {
        stack.Update(player, new Vector2(1920, 1080), 0.016f);
        canvas.Begin(new Vector2(1920, 1080));
        stack.Draw(canvas);
      }

      return GC.GetAllocatedBytesForCurrentThread() - before;
    });
    Assert.Equal(0, least);
  }

  private void Turn(float steps) {
    _stack.MovePointer(50, 50);
    _stack.Frame(() => _stack.Input.AddWheel(steps));
  }

  /// <summary>Returns where the content begins, which may be above the visible part.</summary>
  private float GetTop(float seconds = 0) {
    // The visible buttons tell which one they are by their color.
    var first = _stack.Frame(seconds: seconds)[0];
    return first.Area.Top - MathF.Round(first.Color.Z * 255) * 40;
  }

  private void OpenSliding(bool isModal = false)
    => _stack.Open(() => CreateList(10, Motion.Smooth(1)).Height(100), isModal);

  private Element CreateList(int count, Motion? motion = null)
    => Compose.Scroll(Compose.Column(Enumerable.Range(0, count).Select(CreateButton)), motion);

  private Element CreateButton(int index)
    => Compose.Button(Compose.Stack(), () => _clicks.Add(index)).Width(100).Height(40)
      .Style(new Style { Background = Fill.Color((uint)index) });
}
