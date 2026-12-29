// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Diagnostics.CodeAnalysis;
using System.Drawing;
using System.Numerics;
using Sylphie.Core;
using Sylphie.Input;
using Sylphie.UI;
using static Sylphie.Tests.UI.TestScreen;
using Fill = Sylphie.UI.Fill;

namespace Sylphie.Tests.UI;

public sealed class TransitionTests {
  private readonly static Transition _fade = new() { Opacity = 0, Motion = Motion.Smooth(1), Leave = Motion.Smooth(1) };

  private readonly static Transition _grow = new() {
    Scale = 0.5f, Motion = Motion.Smooth(0.2f), Leave = Motion.Smooth(0.2f)
  };

  private readonly Signal<bool> _isVisible = new(true);
  private readonly TestStack _stack = new();

  [Theory]
  [InlineData(0, 25, 50)]
  [InlineData(0.1f, 12.5f, 75)]
  [InlineData(0.2f, 0, 100)]
  [InlineData(9, 0, 100)]
  public void AnElementGrowsFromItsCenter(float seconds, float place, float size) {
    _stack.Open(() => Box(100, 100).Transition(_grow).Align(Alignment.TopLeft));
    Assert.Equal([new RectangleF(place, place, size, size)], GetAreas(seconds));
  }

  [Fact]
  public void TheOriginStaysInPlace() {
    _stack.Open(() => Box(100, 100).Transition(_grow with { Origin = Alignment.BottomRight }));
    Assert.Equal([new RectangleF(50, 50, 50, 50)], GetAreas());
  }

  [Fact]
  public void MovesInWholePixelsOfTheWindow() {
    _stack.Resize(960, 540);
    _stack.Open(()
      => Box(100, 100).Transition(new Transition { Offset = new Vector2(0, 30), Motion = Motion.Smooth(1) }));
    Assert.Equal([new RectangleF(0, 15, 50, 50)], GetAreas());
    Assert.Equal([new RectangleF(0, 8, 50, 50)], GetAreas(0.5f));
  }

  [Fact]
  public void ABouncePassesTheSizeButNotTheOpacity() {
    _stack.Open(() => Box(100, 100).Transition(_grow with { Opacity = 0, Motion = Motion.Bounce(1) }));
    var quad = Assert.Single(_stack.Frame(seconds: 0.6f));
    Assert.True(quad.Area.Width > 105);
    Assert.Equal(1, quad.Color.W);
  }

  [Fact]
  public void TransitionsInsideOthersAddUp() {
    _stack.Open(() => Compose.Stack(Box(100, 100).Transition(_fade)).Transition(_fade));
    Assert.Equal([0.25f], GetOpacities(0.5f));
  }

  [Fact]
  public void WhatLeavesIsDrawnUntilTheEnd() {
    OpenConditional(_fade);
    _isVisible.Value = false;
    Assert.Equal([1, 1], GetOpacities());
    Assert.Equal([0.5f, 1], GetOpacities(0.5f));
    Assert.Equal([1], GetOpacities(0.5f));
  }

  [Fact]
  public void WhatLeavesTakesNoSpaceAndStaysInFrontOfTheSame() {
    var items = new SignalList<int> { 10, 20, 30 };
    _stack.Open(() => Compose.Column(Compose.ForEach(() => items, item => item,
      item => Box(item, 10).Transition(_fade))).Align(Alignment.TopLeft));
    _stack.Frame(seconds: 1);
    items.Remove(20);
    Assert.Equal([
      new RectangleF(0, 0, 10, 10), new RectangleF(0, 10, 20, 10), new RectangleF(0, 10, 30, 10)
    ], GetAreas());
    Assert.Equal(2, GetAreas(1).Length);
  }

  [Fact]
  public void WithoutATransitionItLeavesAtOnce() {
    _stack.Open(() => Compose.Stack(Compose.When(() => _isVisible.Value, () => Box(10, 10))));
    _isVisible.Value = false;
    Assert.Empty(_stack.Frame());
  }

  [Fact]
  public void WhatIsAroundWaitsForTheLongestTransitionInside() {
    OpenConditional(_fade, Box(10, 10).Transition(_grow));
    _isVisible.Value = false;
    _stack.Frame();
    Assert.Equal(3, _stack.Frame(seconds: 0.5f).Count);
    Assert.Single(_stack.Frame(seconds: 0.5f));
  }

  [Fact]
  public void LeavingStartsFromWhereTheElementWas() {
    _stack.Open(() => Compose.Stack(Compose.When(() => _isVisible.Value, () => Box(10, 10).Transition(_fade))));
    Assert.Equal([0.5f], GetOpacities(0.5f));
    _isVisible.Value = false;
    Assert.Equal([0.5f], GetOpacities());
    Assert.Equal([0.25f], GetOpacities(0.5f));
  }

  [Fact]
  public void WhatComesBackEntersInFrontOfWhatLeaves() {
    OpenConditional(_fade);
    _isVisible.Value = false;
    _stack.Frame();
    _isVisible.Value = true;
    _stack.Frame(seconds: 0.25f);
    Assert.Equal([0.5f, 0.16f, 1], GetOpacities(0.25f).Select(value => MathF.Round(value, 2)));
    Assert.Equal(2, _stack.Frame(seconds: 1).Count);
  }

  [Fact]
  public void TheSameElementMayComeBack() {
    var box = Box(10, 10).Transition(_fade);
    _stack.Open(() => Compose.Stack(Compose.When(() => _isVisible.Value, () => box)));
    _stack.Frame(seconds: 1);
    _isVisible.Value = false;
    _stack.Frame();
    _isVisible.Value = true;
    _stack.Frame();
    Assert.Equal([0.5f], GetOpacities(0.5f));
  }

  [Fact]
  public void WhatLeavesNeitherFollowsTheGameNorAnswers() {
    var clicks = 0;
    var name = new Signal<string>("a");
    _stack.Open(() => Compose.Stack(Compose.When(() => _isVisible.Value, () => Compose.Column(
      Compose.Text(Bind.OneWay(name)), Compose.Button("b", () => clicks++).Width(100).Height(40)).Transition(_fade))));
    _stack.Frame(seconds: 1);
    _isVisible.Value = false;
    name.Value = "abc";
    Assert.Equal(2, _stack.Frame().Count);
    _stack.Click(50, 40);
    Assert.Equal((0, 0, false), (clicks, name.WatcherCount, _stack.Screens.IsPointerOver));
  }

  [Fact]
  public void ControlsAnswerBeforeTheTransitionEnds() {
    var clicks = 0;
    var screen = _stack.Open(() => Compose.Button("a", () => clicks++).Width(100).Height(40).Transition(_fade), true);
    _stack.Click(5, 5);
    Assert.Equal(1, clicks);
    _stack.Screens.Close(screen);
    Assert.False(screen.IsOpen);
    Assert.False(_stack.Screens.HasFocus);
  }

  [Fact]
  [SuppressMessage("ReSharper", "AccessToModifiedClosure",
    Justification = "The action runs after the variable has the screen.")]
  public void WhatLeavesKeepsTheLookOfItsState() {
    Screen? menu = null;
    menu = _stack.Open(() => Compose.Button(Compose.Stack(), () => _stack.Screens.Close(menu!)).Width(100).Height(40)
      .Style(new Style { Focused = new StyleVariation { Background = Fill.Color(0x00FF00) } })
      .Transition(_fade), true);
    _stack.Press(Key.Down);
    _stack.Frame(seconds: 1);
    Assert.Single(_stack.Frame());
    _stack.Press(Key.Enter);
    Assert.False(menu.IsOpen);
    Assert.Equal(new Vector4(0, 1, 0, 0.5f), Assert.Single(_stack.Frame(seconds: 0.5f)).Color);
  }

  [Fact]
  public void ClosedScreensKeepTheirPlaceAmongTheOthers() {
    var bottom = _stack.Open(() => Box(10, 10).Transition(_fade));
    var middle = _stack.Open(() => Box(20, 10).Transition(_fade));
    var top = _stack.Open(() => Box(30, 10).Transition(_fade));
    _stack.Open(() => Box(40, 10));
    _stack.Frame(seconds: 1);
    _stack.Screens.Close(top);
    _stack.Screens.Close(middle);
    _stack.Screens.Close(bottom);
    Assert.Equal([10, 20, 30, 40], GetAreas(0.5f).Select(area => area.Width));
    Assert.Equal([40], GetAreas(0.5f).Select(area => area.Width));
  }

  [Fact]
  public void AScreenMayOpenAgainWhileItLeaves() {
    var screen = _stack.Open(() => Box(10, 10).Transition(_fade));
    _stack.Frame(seconds: 1);
    _stack.Screens.Close(screen);
    _stack.Screens.Open(screen);
    _stack.Frame();
    Assert.Equal([0.5f, 0.5f], GetOpacities(0.5f));
    Assert.Equal([1], GetOpacities(0.5f));
  }

  [Fact]
  public void AScreenClosedBeforeItAppearsLeavesNothing() {
    var screen = _stack.Screens.Open(new Screen(() => Box(10, 10).Transition(_fade)));
    _stack.Screens.Close(screen);
    Assert.Empty(_stack.Frame());
  }

  [Fact]
  public void RebuildingDoesNotMove() {
    var screen = _stack.Open(() => Box(10, 10).Transition(_fade));
    _stack.Frame(seconds: 1);
    screen.Rebuild();
    Assert.Equal([1], GetOpacities());
  }

  [Fact]
  public void AnotherSizeRemovesWhatLeaves() {
    OpenConditional(_fade);
    _isVisible.Value = false;
    Assert.Equal(2, _stack.Frame().Count);
    _stack.Resize(1280, 720);
    Assert.Single(_stack.Frame());
  }

  [Fact]
  public void WithoutAnimationEverythingIsAlreadyAtTheEnd() {
    OpenConditional(_fade);
    _isVisible.Value = false;
    Assert.Equal(2, _stack.Frame().Count);
    _stack.Screens.IsAnimated = false;
    Assert.Single(_stack.Frame());
    _isVisible.Value = true;
    Assert.Equal([1, 1], GetOpacities());
    _isVisible.Value = false;
    Assert.Single(_stack.Frame());
  }

  [Fact]
  public void MovingCreatesNoGarbage() {
    var slow = _fade with { Scale = 0.5f, Motion = Motion.Bounce(1000), Leave = Motion.Smooth(1000) };
    OpenConditional(slow, Compose.Text("a b c").Transition(slow));
    _isVisible.Value = false;
    _stack.Open(() => Box(10, 10).Transition(slow));
    var least = long.MaxValue;
    for (var round = 0; round < 10; round++) {
      var before = GC.GetAllocatedBytesForCurrentThread();
      for (var frame = 0; frame < 50; frame++) _stack.Draw(0.01f);

      least = Math.Min(least, GC.GetAllocatedBytesForCurrentThread() - before);
    }

    Assert.Equal(0, least);
  }

  [Fact]
  public void ValuesWithoutMeaningThrow() {
    Assert.Throws<ArgumentOutOfRangeException>(() => Motion.Smooth(0));
    Assert.Throws<ArgumentOutOfRangeException>(() => new Transition { Scale = -1 });
    Assert.Throws<InvalidOperationException>(() => Compose.When(() => true, TestScreen.Fill).Transition(_fade));
  }

  /// <summary>Shows an element in front of a box that never leaves, until the condition is false.</summary>
  private void OpenConditional(Transition transition, Element? inside = null) {
    _stack.Open(() => Compose.Stack(
      Compose.When(() => _isVisible.Value,
        () => Compose.Stack(inside).Width(50).Height(50).Style(new Style { Background = Fill.Color(0xFF) })
          .Transition(transition)), Box(20, 20)));
    _stack.Frame(seconds: 1);
  }

  private RectangleF[] GetAreas(float seconds = 0)
    => [.. _stack.Frame(seconds: seconds).Select(quad => quad.Area)];

  private float[] GetOpacities(float seconds = 0)
    => [.. _stack.Frame(seconds: seconds).Select(quad => quad.Color.W)];
}
