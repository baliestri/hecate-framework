// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Drawing;
using System.Numerics;
using Sylphie.Assets;
using Sylphie.Core;
using Sylphie.UI;

namespace Sylphie.Tests.UI;

public sealed class CutTests : IDisposable {
  private const float SLANT = 0.3f;
  private readonly static Vector4 _gray = new(0.2126f, 0.2126f, 0.2126f, 1);
  private readonly ImageFile _image = TestImage.Create();
  private readonly Signal<bool> _isSelected = new(false);

  public void Dispose()
    => File.Delete(_image.Path);

  [Fact]
  public void CutsWhatIsInsideAndNotTheElementItself() {
    var stack = new TestStack();
    stack.Resize(1920, 2160);
    stack.Open(() => Compose.Stack(TestScreen.Fill()).Clip(10).Width(50).Height(30).Align(Alignment.TopLeft)
      .Style(new Style { Background = Fill.Color(0x0000FF), Outline = new Outline(0, 1), Shadow = new Shadow(0, 5) }));
    Assert.Equal([null, null, null, new ClipShape(new RectangleF(0, 0, 100, 60), 20, 0)],
      stack.Frame().Select(quad => quad.ClipShape));
  }

  [Fact]
  public void CutsAsARectangleWithoutARadius() {
    var stack = new TestStack();
    stack.Open(() => Compose.Stack(TestScreen.Box(90, 90)).Clip().Width(50).Height(30).Align(Alignment.TopLeft));
    var quad = Assert.Single(stack.Frame());
    Assert.Equal((new RectangleF(0, 0, 50, 30), null), (quad.Clip, quad.ClipShape));
  }

  [Fact]
  public void AClipOnlyChangesBeforeTheScreenOpens() {
    var stack = new TestStack();
    var element = Compose.Stack();
    stack.Open(() => element);
    Assert.Throws<InvalidOperationException>(() => element.Clip(5));
  }

  [Theory]
  [InlineData(50, 50, 1)]
  [InlineData(3, 3, 0)]
  [InlineData(97, 3, 0)]
  [InlineData(16, 16, 1)]
  [InlineData(105, 50, 0)]
  public void ThePointerOnlyReachesWhatAppears(float x, float y, int expected) {
    var (stack, count) = (new TestStack(), 0);
    stack.Open(() => Compose.Stack(Compose.Button("a", () => count++).Width(200)).Clip(50).Width(100).Height(100)
      .Align(Alignment.TopLeft));
    stack.Frame();
    stack.Click(x, y);
    Assert.Equal(expected, count);
  }

  [Fact]
  public void AProgressMayTurnAroundTheCenter() {
    var stack = new TestStack();
    var value = new Signal<float>(0.25f);
    stack.Open(() => Compose.Progress(Bind.OneWay(value), TestLook.Progress, FillDirection.Clockwise).Width(60)
      .Height(40).Align(Alignment.TopLeft));
    var quads = stack.Frame().ToArray();
    Assert.Equal([new RectangleF(0, 0, 60, 40), new RectangleF(0, 0, 60, 40)], quads.Select(quad => quad.Area));
    Assert.Equal([null, new Sector(new Vector2(30, 20), 0.25f)], quads.Select(quad => quad.Sector));
    value.Value = 0;
    Assert.Single(stack.Frame());
    value.Value = 1;
    Assert.Null(TestLook.Find(stack.Frame(), TestLook.FILL)?.Sector);
    Assert.Equal(2, stack.Frame().Count);
  }

  [Fact]
  public void OnlyAProgressTurns() {
    Assert.Throws<ArgumentOutOfRangeException>(() => Fill.Gradient(0, 0, FillDirection.Clockwise));
    var canvas = new Canvas(new Font(FontLoader.Load(TestScreen.Face.Path, 20)));
    Assert.Throws<ArgumentOutOfRangeException>(() =>
      canvas.Fill(default, Vector4.One, Vector4.One, FillDirection.Clockwise));
  }

  [Theory]
  [InlineData(FillDirection.Right, -1, 0, 51, 10)]
  [InlineData(FillDirection.Left, 150, 0, 51, 10)]
  public void TheSlantOfTheTrackAlsoCutsTheValue(FillDirection direction, float x, float y, float width, float height) {
    var stack = new TestStack();
    var look = TestLook.Progress with { Track = TestLook.Plain(TestLook.TRACK) with { Slant = SLANT } };
    stack.Open(() => Compose.Progress(0.25f, look, direction).Width(200).Align(Alignment.TopLeft));
    // The start of the value passes the track by a pixel, so that the soft edges of both do not add up.
    Assert.Equal(new ClipShape(new RectangleF(x, y, width, height), 0, SLANT),
      TestLook.Find(stack.Frame(), TestLook.FILL)?.ClipShape);
  }

  [Theory]
  [InlineData(FillDirection.Right)]
  [InlineData(FillDirection.Left)]
  public void AFullSlantedBarIsNotCutInItsEdges(FillDirection direction) {
    var stack = new TestStack();
    var look = TestLook.Progress with { Track = TestLook.Plain(TestLook.TRACK) with { Slant = SLANT } };
    stack.Open(() => Compose.Progress(1, look, direction).Width(200).Align(Alignment.TopLeft));
    Assert.Equal(new RectangleF(-1, 0, 202, 10), TestLook.Find(stack.Frame(), TestLook.FILL)?.ClipShape?.Area);
  }

  [Theory]
  [InlineData(FillDirection.Up, 150)]
  [InlineData(FillDirection.Down, 0)]
  public void AVerticalBarMayBeSlantedToo(FillDirection direction, float y) {
    var stack = new TestStack();
    var look = TestLook.Progress with { Track = TestLook.Plain(TestLook.TRACK) with { Slant = SLANT } };
    stack.Open(() => Compose.Stack(
      Compose.Progress(0.25f, look, direction).Height(200).Width(10).Align(Alignment.Left), TestScreen.Box(1, 1)));
    // The cut leans around the center of the bar, and not around its own.
    var shape = TestLook.Find(stack.Frame(), TestLook.FILL)!.Value.ClipShape!.Value;
    Assert.Equal(new RectangleF(-1, 440, 12, 200), shape.Area);
    Assert.Equal(440 + y, TestLook.Find(stack.Frame(), TestLook.FILL)!.Value.Clip.Y);
    // What comes after the bar is not cut.
    Assert.Equal((new RectangleF(0, 0, 1920, 1080), null), (stack.Frame()[^1].Clip, stack.Frame()[^1].ClipShape));
  }

  [Fact]
  public void TheSlantIsOnlyOfWhatIsPlain() {
    var stack = new TestStack(images: _image);
    var style = new Style { Outline = new Outline(0, 1), Shadow = new Shadow(0, 5), Slant = SLANT };
    stack.Open(() => Compose.Column(
      Compose.Text("a").Style(style with { Background = Fill.Color(0) }),
      Compose.Stack().Height(20).Style(style with { Background = Fill.Image(_image) })));
    Assert.Equal([SLANT, SLANT, SLANT, 0, SLANT, 0, SLANT], stack.Frame().Select(quad => quad.Slant));
  }

  [Theory]
  [InlineData(MathF.PI / 4)]
  [InlineData(-1)]
  [InlineData(float.NaN)]
  public void AStyleAcceptsOnlyASlantThatCanBeDrawn(float slant)
    => Assert.Throws<ArgumentOutOfRangeException>(() => new Style { Slant = slant });

  [Theory]
  [InlineData(-0.1f)]
  [InlineData(1.1f)]
  [InlineData(float.NaN)]
  public void TheSaturationGoesFromZeroToOne(float saturation) {
    Assert.Throws<ArgumentOutOfRangeException>(() => new Style { Saturation = saturation });
    Assert.Throws<ArgumentOutOfRangeException>(() => new StyleVariation { Saturation = saturation });
  }

  [Fact]
  public void GrayIsOfTheWholeElement() {
    var stack = new TestStack(images: _image);
    stack.Open(() => Compose.Column(
      Compose.Column(Compose.Text("a"), Compose.Image(_image).Style(new Style { Saturation = 0.5f })).Style(new Style {
        Saturation = 0.5f, Background = Fill.Color(0xFF0000), TextColor = 0xFF0000
      }), TestScreen.Box(1, 1)));
    var quads = stack.Frame();
    Assert.Equal(
      [Vector4.Lerp(_gray, new Vector4(1, 0, 0, 1), 0.5f), Vector4.Lerp(_gray, new Vector4(1, 0, 0, 1), 0.5f)],
      quads.Take(2).Select(quad => quad.Color));
    Assert.Equal((0.25f, new Vector4(1, 0, 0, 1)), (quads[2].Saturation, quads[3].Color));
  }

  [Fact]
  public void AStateTakesTheColorLittleByLittle() {
    var stack = new TestStack();
    stack.Open(() => TestScreen.Fill().Selected(Bind.OneWay(() => _isSelected.Value)).Style(new Style {
      Background = Fill.Color(0xFF0000), Motion = Motion.Smooth(1), Selected = new StyleVariation { Saturation = 0 }
    }));
    stack.Frame();
    _isSelected.Value = true;
    stack.Frame();
    Assert.Equal(Vector4.Lerp(_gray, new Vector4(1, 0, 0, 1), 0.5f), stack.Frame(seconds: 0.5f)[0].Color);
    Assert.Equal(_gray, stack.Frame(seconds: 0.5f)[0].Color);
  }

  [Fact]
  public void CuttingCreatesNoGarbage() {
    var stack = new TestStack();
    var look = TestLook.Progress with { Track = TestLook.Plain(TestLook.TRACK) with { Slant = SLANT } };
    stack.Open(() => Compose.Column(Compose.Progress(0.5f, look),
        Compose.Progress(0.5f, look, FillDirection.Clockwise).Height(20), Compose.Text("abc")).Clip(20)
      .Style(new Style { Saturation = 0.5f }));
    Assert.NotNull(stack.Frame()[0].ClipShape);
    Assert.Equal(0, Garbage.Measure(_ => stack.Draw(0.01f)));
  }
}
