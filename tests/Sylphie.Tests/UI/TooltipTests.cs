// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Drawing;
using System.Numerics;
using Sylphie.Core;
using Sylphie.Input;
using Sylphie.UI;

namespace Sylphie.Tests.UI;

public sealed class TooltipTests {
  /// <summary>Color of the tooltips, which nothing else has.</summary>
  private const uint NOTE = 0x00FF00;

  private readonly TestStack _stack = new();

  [Fact]
  public void AppearsOverTheElementAfterAMoment() {
    Open();
    Point(150, 420);
    Assert.Null(Find(0.35f));
    Assert.Equal(new RectangleF(130, 362, 40, 30), Find(0.1f));
    Point(900, 900);
    Assert.Null(Find());
  }

  [Theory]
  [InlineData(Alignment.TopLeft, 5, 5, 0, 48)]
  [InlineData(Alignment.BottomRight, 1915, 1075, 1880, 1002)]
  public void StaysInsideTheWindow(Alignment alignment, float x, float y, float left, float top) {
    _stack.Open(() => CreateButton(10, 40).Align(alignment));
    Point(x, y);
    Assert.Equal(new RectangleF(left, top, 40, 30), Find(0.5f));
  }

  [Fact]
  public void TheNextOneAppearsAtOnce() {
    Open();
    Point(150, 420);
    Find(0.5f);
    Point(350, 420);
    Assert.Equal(330, Find()?.X);
    // After some time without any, the next one waits again.
    Point(900, 900);
    Find(0.4f);
    Point(150, 420);
    Assert.Null(Find());
  }

  [Fact]
  public void PressingHidesItUntilThePlayerGoesAway() {
    Open();
    Point(150, 420);
    Find(0.5f);
    _stack.Click(150, 420);
    Assert.Null(Find(1));
    Point(900, 900);
    Point(150, 420);
    Assert.NotNull(Find(0.5f));
  }

  [Fact]
  public void TheWheelHidesIt() {
    Open();
    Point(150, 420);
    Find(0.5f);
    _stack.Frame(() => _stack.Input.AddWheel(1));
    Assert.Null(Find(1));
  }

  [Fact]
  public void TheFocusShowsItToo() {
    Open(true);
    Assert.Equal(130, Find(0.5f)?.X);
    _stack.Press(Key.Right);
    Assert.Equal(330, Find()?.X);
    _stack.Press(Key.Enter);
    Assert.Null(Find(1));
  }

  [Fact]
  public void DisabledControlsAndPlainElementsShowIt() {
    _stack.Open(() => Compose.Row(CreateButton(100, 40).Enabled(false),
      Compose.Stack().Width(100).Tooltip(CreateNote)).Align(Alignment.Left));
    Point(50, 540);
    Assert.Equal(30, Find(0.5f)?.X);
    Point(150, 540);
    Assert.Equal(130, Find()?.X);
    Assert.True(_stack.Screens.IsPointerOver);
  }

  [Fact]
  public void DisappearsWithItsElement() {
    var isOpen = new Signal<bool>(true);
    _stack.Open(() => Compose.Stack(Compose.When(() => isOpen.Value, () => CreateButton(100, 40))));
    Point(50, 20);
    Assert.NotNull(Find(0.5f));
    isOpen.Value = false;
    Assert.Null(Find());
  }

  [Fact]
  public void FollowsItsElementAndTheGame() {
    var point = new Signal<Vector2>(new Vector2(500, 540));
    var isWide = new Signal<bool>(false);
    _stack.Open(() => Compose.At(Bind.EachFrame<Vector2?>(() => point.Value), Compose.Button(Compose.Stack(), () => { })
      .Width(100).Height(40).Tooltip(() => Compose.Column(TestScreen.Box(40, 30),
        Compose.When(() => isWide.Value, () => TestScreen.Box(80, 10))).Style(CreateStyle()))));
    Point(500, 520);
    Assert.Equal(480, Find(0.5f)?.X);
    (point.Value, isWide.Value) = (new Vector2(510, 540), true);
    Assert.Equal((470, 80), (Find()?.X, Find()?.Width));
  }

  [Fact]
  public void EntersAndLeavesWithItsTransition() {
    var fade = new Transition { Opacity = 0, Motion = Motion.Smooth(1), Leave = Motion.Smooth(1) };
    _stack.Open(() => Compose.Button(Compose.Stack(), () => { }).Width(100).Height(40).Align(Alignment.Center)
      .Tooltip(() => CreateNote().Transition(fade)));
    Point(960, 540);
    Find(0.5f);
    Assert.Equal(0.5f, FindOpacity(0.5f));
    Assert.Equal(1, FindOpacity(0.5f));
    Point(10, 10);
    Assert.Equal(0.5f, FindOpacity(0.5f));
    Assert.Null(FindOpacity(0.5f));
  }

  [Fact]
  public void AStillTooltipCreatesNoGarbage() {
    Open();
    Point(150, 420);
    Assert.NotNull(Find(0.5f));
    // Other threads of the suite may disturb a round, but not all of them.
    var least = Enumerable.Range(0, 10).Min(_ =>
    {
      var before = GC.GetAllocatedBytesForCurrentThread();
      for (var frame = 0; frame < 50; frame++) _stack.Draw(0.01f);

      return GC.GetAllocatedBytesForCurrentThread() - before;
    });
    Assert.Equal(0, least);
  }

  private void Point(float x, float y)
    => _stack.MovePointer(x, y);

  /// <summary>Runs a frame and returns the place of the tooltip, or null.</summary>
  private RectangleF? Find(float seconds = 0)
    => FindQuad(seconds)?.Area;

  private float? FindOpacity(float seconds)
    => FindQuad(seconds)?.Color.W;

  private UiQuad? FindQuad(float seconds) {
    var color = UiColor.FromRgb(NOTE);
    foreach (var quad in _stack.Frame(seconds: seconds))
      if (quad.Color with { W = 1 } == color) { return quad; }

    return null;
  }

  /// <summary>Opens two buttons of 100 × 40 pixels, at 100 and 300 from the left and 400 from the top.</summary>
  private void Open(bool isModal = false)
    => _stack.Open(() => Compose.Row(100, CreateButton(100, 40), CreateButton(100, 40)).Align(Alignment.TopLeft)
      .Style(new Style { Padding = new Padding(100, 400, 0, 0) }), isModal);

  private static Element CreateButton(float width, float height)
    => Compose.Button(Compose.Stack(), () => { }).Width(width).Height(height).Align(Alignment.TopLeft)
      .Tooltip(CreateNote);

  private static Element CreateNote()
    => Compose.Stack().Width(40).Height(30).Style(CreateStyle());

  private static Style CreateStyle()
    => new() { Background = Fill.Color(NOTE) };
}
