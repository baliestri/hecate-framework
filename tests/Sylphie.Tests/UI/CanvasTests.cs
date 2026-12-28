// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Drawing;
using System.Numerics;
using Sylphie.UI;

namespace Sylphie.Tests.UI;

public sealed class CanvasTests {
  /// <summary>Picture of 16 × 16 pixels in an image of 32 × 32.</summary>
  private readonly static UiImage _picture = new(new RectangleF(0.5f, 0.5f, 0.5f, 0.5f), new Vector2(16));

  private readonly Canvas _canvas = new(TestFont.Create());

  [Fact]
  public void WritesOneQuadPerVisibleCharacterOnWholePixels() {
    _canvas.Begin(new Vector2(800, 600));
    _canvas.Write("a b", new Vector2(100.4f, 50.3f), Vector4.One);
    Assert.Equal([new RectangleF(101, 50, 8, 12), new RectangleF(121, 50, 8, 12)],
      _canvas.Quads.Select(quad => quad.Area));
    Assert.Equal(new RectangleF(0.125f, 0.125f, 0.125f, 0.1875f), _canvas.Quads[0].Source);
  }

  [Fact]
  public void BeginDiscardsThePreviousFrame() {
    _canvas.Begin(new Vector2(800, 600));
    _canvas.PushClip(new RectangleF(0, 0, 20, 20));
    _canvas.Fill(new RectangleF(0, 0, 10, 10), Vector4.One, 4);
    Assert.Equal(4, Assert.Single(_canvas.Quads).Radius);
    _canvas.Begin(new Vector2(40, 30));
    Assert.Empty(_canvas.Quads);
    _canvas.Fill(new RectangleF(30, 0, 5, 5), Vector4.One);
    Assert.Equal(new RectangleF(0, 0, 40, 30), Assert.Single(_canvas.Quads).Clip);
  }

  [Fact]
  public void ClipsAddUp() {
    _canvas.Begin(new Vector2(100, 100));
    _canvas.PushClip(new RectangleF(10, 10, 50, 50));
    _canvas.PushClip(new RectangleF(40, 0, 50, 50));
    _canvas.Fill(new RectangleF(0, 0, 100, 100), Vector4.One);
    // This one is completely outside.
    _canvas.Fill(new RectangleF(0, 0, 30, 100), Vector4.One);
    _canvas.PopClip();
    _canvas.Fill(new RectangleF(0, 0, 30, 100), Vector4.One);
    Assert.Equal([new RectangleF(40, 10, 20, 40), new RectangleF(10, 10, 50, 50)],
      _canvas.Quads.Select(quad => quad.Clip));
  }

  [Fact]
  public void AnOutlineIsARectangleWithAThickness() {
    _canvas.Begin(new Vector2(200, 200));
    _canvas.Outline(new RectangleF(10, 10, 40, 40), Vector4.One, 0);
    _canvas.Fill(new RectangleF(10, 10, 40, 40), Vector4.One, 8);
    _canvas.PushTransform(Vector2.Zero, 0.5f, Vector2.Zero);
    _canvas.Outline(new RectangleF(10, 10, 40, 40), Vector4.One, 4, 8);
    Assert.Equal([(new RectangleF(10, 10, 40, 40), 8, 0), (new RectangleF(5, 5, 20, 20), 4, 2)],
      _canvas.Quads.Select(quad => (quad.Area, quad.Radius, quad.Thickness)));
  }

  [Fact]
  public void TransformsChangeEverythingAndAddUp() {
    _canvas.Begin(new Vector2(200, 200));
    _canvas.PushTransform(new Vector2(100, 100), 0.5f, new Vector2(0, 10), 0.5f);
    _canvas.PushClip(new RectangleF(0, 0, 100, 100));
    _canvas.Fill(new RectangleF(80, 80, 40, 40), new Vector4(1, 1, 1, 0.5f), 8);
    _canvas.PushTransform(new Vector2(0, 0), 2, new Vector2(20, 0));
    _canvas.Fill(new RectangleF(10, 10, 10, 10), Vector4.One);
    _canvas.PopTransform();
    _canvas.PopClip();
    _canvas.PopTransform();
    _canvas.Fill(new RectangleF(0, 0, 10, 10), Vector4.One);
    Assert.Equal([
      new RectangleF(90, 100, 20, 20), new RectangleF(70, 70, 10, 10), new RectangleF(0, 0, 10, 10)
    ], _canvas.Quads.Select(quad => quad.Area));
    Assert.Equal([0.25f, 0.5f, 1], _canvas.Quads.Select(quad => quad.Color.W));
    Assert.Equal(4, _canvas.Quads[0].Radius);
    Assert.Equal(new RectangleF(50, 60, 50, 50), _canvas.Quads[0].Clip);
    Assert.Equal(new RectangleF(0, 0, 200, 200), _canvas.Quads[2].Clip);
  }

  [Fact]
  public void WhatIsInvisibleIsNotDrawn() {
    _canvas.Begin(new Vector2(200, 200));
    _canvas.PushTransform(Vector2.Zero, 1, Vector2.Zero, 0);
    _canvas.Fill(new RectangleF(0, 0, 10, 10), Vector4.One);
    // The next frame does not remember it.
    _canvas.Begin(new Vector2(200, 200));
    Assert.Empty(_canvas.Quads);
    _canvas.Fill(new RectangleF(0, 0, 10, 10), Vector4.One);
    Assert.Single(_canvas.Quads);
  }

  [Fact]
  public void BordersKeepTheirSizeWhileTheMiddleStretches() {
    _canvas.Begin(new Vector2(200, 200));
    _canvas.Paint(_picture, new RectangleF(0, 0, 100, 60), Vector4.One, 4, 2);
    Assert.Equal(9, _canvas.Quads.Count);
    Assert.Equal(new RectangleF(0, 0, 8, 8), _canvas.Quads[0].Area);
    Assert.Equal(new RectangleF(0.5f, 0.5f, 0.125f, 0.125f), _canvas.Quads[0].Source);
    Assert.Equal(new RectangleF(8, 8, 84, 44), _canvas.Quads[4].Area);
    Assert.Equal(new RectangleF(0.625f, 0.625f, 0.25f, 0.25f), _canvas.Quads[4].Source);
    Assert.Equal(new RectangleF(92, 52, 8, 8), _canvas.Quads[8].Area);
  }

  [Fact]
  public void BordersShrinkToFitAndLeaveNoEmptyPieces() {
    _canvas.Begin(new Vector2(200, 200));
    _canvas.Paint(_picture, new RectangleF(0, 0, 10, 10), Vector4.One, 8);
    Assert.Equal(4, _canvas.Quads.Count);
    Assert.All(_canvas.Quads, quad => Assert.Equal(new SizeF(5, 5), quad.Area.Size));
  }

  [Theory]
  [InlineData(0.5f, 48)]
  [InlineData(0.25f, 47)]
  [InlineData(3, 47)]
  public void PiecesMeetBetweenPixelsWithoutASeam(float place, float size) {
    _canvas.Begin(new Vector2(200, 200));
    _canvas.Paint(_picture, new RectangleF(place, place, size, size), Vector4.One, 64);
    var (first, last) = (_canvas.Quads[0].Area, _canvas.Quads[^1].Area);
    Assert.Equal((place, place), (first.Left, first.Top));
    Assert.Equal((place + size, place + size), (last.Right, last.Bottom));
    Assert.Equal((first.Right, first.Bottom), (last.Left, last.Top));
    Assert.True(float.IsInteger(first.Right));
  }

  [Fact]
  public void StretchedTextGrowsFromItsPosition() {
    _canvas.Begin(new Vector2(200, 200));
    _canvas.Write(_canvas.Font, "ab", new Vector2(10, 10), Vector4.One, 2);
    Assert.Equal([new RectangleF(12, 10, 16, 24), new RectangleF(32, 10, 16, 24)],
      _canvas.Quads.Select(quad => quad.Area));
  }
}
