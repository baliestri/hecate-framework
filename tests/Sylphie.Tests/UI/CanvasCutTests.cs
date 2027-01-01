// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Drawing;
using System.Numerics;
using Sylphie.Assets;
using Sylphie.UI;

namespace Sylphie.Tests.UI;

public sealed class CanvasCutTests {
  private const float SLANT = 0.5f;
  private readonly static RectangleF _area = new(10, 20, 100, 40);
  private readonly static RectangleF _window = new(0, 0, 200, 200);
  private readonly Canvas _canvas = new(new Font(FontLoader.Load("VarelaRound-Regular.ttf", 20)));

  public CanvasCutTests()
    => _canvas.Begin(new Vector2(200, 200));

  [Fact]
  public void AShapeCutsUntilItEnds() {
    _canvas.PushClip(_area, new Corners(1, 2, 3, 4));
    var quad = Draw();
    Assert.Equal((_area, new ClipShape(_area, new Corners(1, 2, 3, 4), 0)), (quad.Clip, quad.ClipShape));
    _canvas.PopClip();
    Assert.Equal((_window, null), (Draw().Clip, Draw().ClipShape));
  }

  [Fact]
  public void AShapeWithoutCornersIsARectangle() {
    _canvas.PushClip(_area, 0);
    Assert.Equal((_area, null), (Draw().Clip, Draw().ClipShape));
  }

  [Fact]
  public void ARadiusIsAtMostHalfOfTheShape() {
    _canvas.PushClip(_area, 90);
    Assert.Equal(20, Draw().ClipShape?.Radius.TopLeft);
  }

  [Fact]
  public void ASlantedShapeNeedsALargerRectangle() {
    var area = _area with { X = 50 };
    _canvas.PushClip(area, 0, -SLANT);
    var quad = Draw();
    var lean = 20 * MathF.Tan(SLANT);
    Assert.Equal(new ClipShape(area, 0, -SLANT), quad.ClipShape);
    AssertNear(new RectangleF(50 - lean, 20, 100 + lean * 2, 40), quad.Clip);
  }

  [Fact]
  public void AShapeFollowsTheTransform() {
    _canvas.PushTransform(Vector2.Zero, 2, new Vector2(5, 0));
    _canvas.PushClip(_area, 3, SLANT);
    _canvas.PopTransform();
    Assert.Equal(new ClipShape(new RectangleF(25, 40, 200, 80), 6, SLANT), Draw().ClipShape);
  }

  [Fact]
  public void TheLastShapeHasTheCornersAndTheOthersAreRectangles() {
    _canvas.PushClip(_area, 5);
    _canvas.PushClip(new RectangleF(50, 0, 100, 100), 7);
    var quad = Draw();
    Assert.Equal((new RectangleF(50, 20, 60, 40), new ClipShape(new RectangleF(50, 0, 100, 100), 7, 0)),
      (quad.Clip, quad.ClipShape));
    _canvas.PopClip();
    Assert.Equal(new ClipShape(_area, 5, 0), Draw().ClipShape);
  }

  [Fact]
  public void ARectangleInsideAShapeKeepsItsCorners() {
    _canvas.PushClip(_area, 5);
    _canvas.PushClip(new RectangleF(10, 20, 50, 40));
    Assert.Equal((new RectangleF(10, 20, 50, 40), new ClipShape(_area, 5, 0)), (Draw().Clip, Draw().ClipShape));
  }

  [Fact]
  public void ASectorCutsUntilItEnds() {
    _canvas.PushTransform(Vector2.Zero, 2, Vector2.Zero);
    _canvas.PushSector(new Vector2(10, 20), 0.25f);
    _canvas.PushSector(new Vector2(30, 30), 0.5f);
    _canvas.PopTransform();
    Assert.Equal(new Sector(new Vector2(60, 60), 0.5f), Draw().Sector);
    _canvas.PopSector();
    Assert.Equal(new Sector(new Vector2(20, 40), 0.25f), Draw().Sector);
    _canvas.PopSector();
    Assert.Null(Draw().Sector);
  }

  [Fact]
  public void AWholeTurnCutsNothingAndAnEmptyOneEverything() {
    _canvas.PushSector(Vector2.Zero, 1);
    Assert.Null(Draw().Sector);
    _canvas.PopSector();
    _canvas.PushSector(Vector2.Zero, 0);
    var count = _canvas.Quads.Count;
    _canvas.Fill(_window, Vector4.One);
    Assert.Equal(count, _canvas.Quads.Count);
    _canvas.PopSector();
    Draw();
  }

  [Theory]
  [InlineData(-0.1f)]
  [InlineData(1.1f)]
  [InlineData(float.NaN)]
  public void ASectorIsPartOfATurn(float amount)
    => Assert.Throws<ArgumentOutOfRangeException>(() => _canvas.PushSector(Vector2.Zero, amount));

  [Fact]
  public void ANewFrameHasNoCuts() {
    _canvas.PushClip(_area, 5);
    _canvas.PushSector(Vector2.Zero, 0.5f);
    _canvas.PushSaturation(0.5f);
    _canvas.Begin(new Vector2(200, 200));
    var quad = Draw();
    Assert.Equal((_window, null, null, new Vector4(1, 0, 0, 1)), (quad.Clip, quad.ClipShape, quad.Sector, quad.Color));
  }

  [Fact]
  public void EveryPlainShapeMayBeSlanted() {
    _canvas.Fill(_area, Vector4.One, 0, SLANT);
    _canvas.Fill(_area, Vector4.One, Vector4.Zero, FillDirection.Down, 0, SLANT);
    _canvas.Shadow(_area, Vector4.One, 5, slant: SLANT);
    _canvas.Outline(_area, Vector4.One, 2, 0, SLANT);
    Assert.Equal([SLANT, SLANT, SLANT, SLANT], _canvas.Quads.Select(quad => quad.Slant));
    Assert.All(_canvas.Quads, quad => Assert.Equal(_area, quad.Area));
  }

  [Theory]
  [InlineData(MathF.PI / 4)]
  [InlineData(-MathF.PI / 4)]
  [InlineData(float.NaN)]
  public void ASlantHasALimit(float slant) {
    Assert.Throws<ArgumentOutOfRangeException>(() => _canvas.Fill(_area, Vector4.One, 0, slant));
    Assert.Throws<ArgumentOutOfRangeException>(() => _canvas.Shadow(_area, Vector4.One, 0, slant: slant));
    Assert.Throws<ArgumentOutOfRangeException>(() => _canvas.Outline(_area, Vector4.One, 1, 0, slant));
    Assert.Throws<ArgumentOutOfRangeException>(() => _canvas.PushClip(_area, 0, slant));
  }

  [Theory]
  [InlineData(-5, 1)]
  [InlineData(-15, 0)]
  public void OnlyTheLeanOfAShapeMayAppear(float right, int count) {
    // The sides lean by 10.9 pixels.
    _canvas.Fill(new RectangleF(right - 100, 50, 100, 40), Vector4.One, 0, SLANT);
    Assert.Equal(count, _canvas.Quads.Count);
  }

  [Fact]
  public void ColorsBecomeGray() {
    _canvas.PushSaturation(0.5f);
    _canvas.PushSaturation(0);
    AssertNear(new Vector4(0.2126f, 0.2126f, 0.2126f, 1), Draw().Color);
    _canvas.PopSaturation();
    AssertNear(new Vector4(0.6063f, 0.1063f, 0.1063f, 1), Draw().Color);
    _canvas.Fill(_window, new Vector4(1, 0, 0, 1), new Vector4(0, 1, 0, 0.5f), FillDirection.Down);
    AssertNear(new Vector4(0.3576f, 0.8576f, 0.3576f, 0.5f), _canvas.Quads[^1].EndColor);
    _canvas.PopSaturation();
    Assert.Equal(new Vector4(1, 0, 0, 1), Draw().Color);
  }

  [Fact]
  public void OnlyImagesLeaveTheirColorsForLater() {
    var image = new UiImage(new RectangleF(0, 0, 1, 1), new Vector2(9, 9));
    _canvas.PushSaturation(0.5f);
    Assert.Equal(1, Draw().Saturation);
    _canvas.Paint(image, _area, new Vector4(1, 0, 0, 1));
    Assert.Equal((0.5f, new Vector4(1, 0, 0, 1)), (_canvas.Quads[^1].Saturation, _canvas.Quads[^1].Color));
    _canvas.Paint(image, _area, Vector4.One, 3);
    Assert.All(_canvas.Quads.Skip(2), quad => Assert.Equal(0.5f, quad.Saturation));
    Assert.Equal(11, _canvas.Quads.Count);
  }

  private UiQuad Draw() {
    _canvas.Fill(_window, new Vector4(1, 0, 0, 1));
    return _canvas.Quads[^1];
  }

  private static void AssertNear(RectangleF expected, RectangleF actual)
    => AssertNear(new Vector4(expected.X, expected.Y, expected.Width, expected.Height),
      new Vector4(actual.X, actual.Y, actual.Width, actual.Height));

  private static void AssertNear(Vector4 expected, Vector4 actual)
    => Assert.True(Vector4.Distance(expected, actual) < 0.001f, $"Expected {expected}, and not {actual}.");
}
