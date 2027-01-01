// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Drawing;
using System.Numerics;
using Sylphie.Core;
using Sylphie.UI;

namespace Sylphie.Tests.UI;

public sealed class StyleMotionTests {
  private readonly static Style _style = new() {
    Background = Fill.Color(0x000000), Motion = Motion.Smooth(1),
    Selected = new StyleVariation { Background = Fill.Color(0xFFFFFF, 20, 0.5f), Scale = 2 }
  };

  private readonly Signal<bool> _isSelected = new(false);
  private readonly TestStack _stack = new();

  [Fact]
  public void AStateChangesTheLookLittleByLittle() {
    Open(_style);
    _isSelected.Value = true;
    AssertLook(100, 0, 1, 0);
    AssertLook(150, 10, 0.75f, 0.5f);
    AssertLook(200, 20, 0.5f, 0.5f);
  }

  [Fact]
  public void ANewChangeStartsFromWhatIsOnTheScreen() {
    Open(_style);
    _isSelected.Value = true;
    _stack.Frame();
    _stack.Frame(seconds: 0.5f);
    _isSelected.Value = false;
    AssertLook(150, 10, 0.75f, 0);
    AssertLook(125, 5, 0.875f, 0.5f);
    AssertLook(100, 0, 1, 0.5f);
  }

  [Fact]
  public void WithoutAMotionItChangesAtOnce() {
    Open(_style with { Motion = null });
    _isSelected.Value = true;
    AssertLook(200, 20, 0.5f, 0);
  }

  [Fact]
  public void AnElementIsBornInItsState() {
    _isSelected.Value = true;
    Open(_style);
    AssertLook(200, 20, 0.5f, 0);
  }

  [Fact]
  public void WithoutAnimationWhatIsHappeningEnds() {
    Open(_style);
    _isSelected.Value = true;
    _stack.Frame();
    _stack.Screens.IsAnimated = false;
    AssertLook(200, 20, 0.5f, 0);
    _isSelected.Value = false;
    AssertLook(100, 0, 1, 0);
  }

  [Fact]
  public void TheSizeStaysInTheCenterAndDoesNotMoveTheOthers() {
    _isSelected.Value = true;
    _stack.Open(() => Compose.Row(Create(_style), TestScreen.Box(10, 10)));
    Assert.Equal([new RectangleF(-50, -50, 200, 200), new RectangleF(100, 0, 10, 10)],
      _stack.Frame().Select(quad => quad.Area));
  }

  [Fact]
  public void TheTextGoesFromTheColorOutsideToItsOwn() {
    _stack.Open(() => Compose.Stack(Compose.Stack(Compose.Text("a")).Selected(Bind.OneWay(() => _isSelected.Value))
        .Style(new Style { Motion = Motion.Smooth(1), Selected = new StyleVariation { TextColor = 0x0000FF } }))
      .Style(new Style { TextColor = 0xFF0000 }));
    _isSelected.Value = true;
    Assert.Equal(new Vector4(1, 0, 0, 1), Assert.Single(_stack.Frame()).Color);
    Assert.Equal(new Vector4(0.5f, 0, 0.5f, 1), Assert.Single(_stack.Frame(seconds: 0.5f)).Color);
    Assert.Equal(new Vector4(0, 0, 1, 1), Assert.Single(_stack.Frame(seconds: 0.5f)).Color);
  }

  [Fact]
  public void ABackgroundAppearsWithItsOwnColor() {
    Open(new Style {
      Motion = Motion.Smooth(1), Selected = new StyleVariation { Background = Fill.Color(0x00FF00, 8) }
    });
    _isSelected.Value = true;
    Assert.Empty(_stack.Frame());
    var quad = Assert.Single(_stack.Frame(seconds: 0.5f));
    Assert.Equal((new Vector4(0, 1, 0, 0.5f), 8), (quad.Color, quad.Radius.TopLeft));
    _isSelected.Value = false;
    _stack.Frame(seconds: 0.5f);
    Assert.Equal(new Vector4(0, 1, 0, 0.5f), Assert.Single(_stack.Frame(seconds: 0.5f)).Color);
    Assert.Empty(_stack.Frame(seconds: 0.5f));
  }

  [Fact]
  public void ABouncePassesTheSizeButNotTheColor() {
    Open(_style with { Motion = Motion.Bounce(1) });
    _isSelected.Value = true;
    _stack.Frame();
    var quad = Assert.Single(_stack.Frame(seconds: 0.6f));
    Assert.True(quad.Area.Width > 205);
    Assert.Equal(0.5f, quad.Color.W);
  }

  [Fact]
  public void AButtonRespondsBeforeItsLookChanges() {
    var clicks = 0;
    _stack.Open(() => Compose.Button("a", () => clicks++).Width(100).Height(100).Align(Alignment.TopLeft).Style(
      new Style { Motion = Motion.Smooth(1), Pressed = new StyleVariation { Scale = 0.5f } }));
    _stack.Click(2, 2);
    Assert.Equal(1, clicks);
  }

  [Fact]
  public void AChangingStyleCreatesNoGarbage() {
    Open(_style with { Motion = Motion.Smooth(100) });
    _isSelected.Value = true;
    _stack.Frame();
    // Other threads of the suite may disturb a round, but not all of them.
    var least = Enumerable.Range(0, 10).Min(_ =>
    {
      var before = GC.GetAllocatedBytesForCurrentThread();
      for (var frame = 0; frame < 50; frame++) _stack.Draw(0.01f);

      return GC.GetAllocatedBytesForCurrentThread() - before;
    });
    Assert.Equal(0, least);
  }

  /// <summary>Runs a frame and compares the only rectangle.</summary>
  private void AssertLook(float size, float radius, float opacity, float seconds) {
    var quad = Assert.Single(_stack.Frame(seconds: seconds));
    Assert.Equal((size, radius, opacity), (quad.Area.Width, quad.Radius.TopLeft / quad.Area.Width * 100, quad.Color.W));
  }

  private void Open(Style style)
    => _stack.Open(() => Create(style));

  private Element Create(Style style)
    => Compose.Stack().Width(100).Height(100).Align(Alignment.TopLeft).Style(style)
      .Selected(Bind.OneWay(() => _isSelected.Value));
}
