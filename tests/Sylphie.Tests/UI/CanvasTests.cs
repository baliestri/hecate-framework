// Copyright (c) Bruno Sales <me@baliestri.dev>. All rights reserved.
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

  [Fact]
  public void StretchedTextGrowsFromItsPosition() {
    _canvas.Begin(new Vector2(200, 200));
    _canvas.Write(_canvas.Font, "ab", new Vector2(10, 10), Vector4.One, 2);
    Assert.Equal([new RectangleF(12, 10, 16, 24), new RectangleF(32, 10, 16, 24)],
      _canvas.Quads.Select(quad => quad.Area));
  }
}
