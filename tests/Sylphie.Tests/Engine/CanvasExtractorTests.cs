// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Drawing;
using System.Numerics;
using Sylphie.Engine;
using Sylphie.Graphics;
using Sylphie.Tests.UI;
using Sylphie.UI;

namespace Sylphie.Tests.Engine;

public sealed class CanvasExtractorTests {
  private readonly static RectangleF _area = new(10, 20, 30, 40);
  private readonly static Vector4 _color = new(0.1f, 0.2f, 0.3f, 0.4f);
  private readonly Canvas _canvas = new(TestFont.Create());

  public CanvasExtractorTests()
    => _canvas.Begin(new Vector2(100, 100));

  [Fact]
  public void AnOutlineReachesTheFrame() {
    _canvas.Outline(_area, _color, 3, new Corners(1, 2, 3, 4));
    AssertExtracted(new Vector4(1, 2, 3, 4), quad => quad with { Thickness = 3 });
  }

  [Fact]
  public void AShadowReachesTheFrame() {
    _canvas.Shadow(_area, _color, 5, new Vector2(6, 7), 8, new Corners(1, 2, 3, 4));
    AssertExtracted(new Vector4(1, 2, 3, 4),
      quad => quad with { Blur = 5, Offset = new Vector2(6, 7), Spread = 8, Hollow = 1 });
    _canvas.Begin(new Vector2(100, 100));
    _canvas.Shadow(_area, _color, 5, isOutside: false);
    AssertExtracted(Vector4.Zero, quad => quad with { Blur = 5 });
  }

  [Theory]
  [InlineData(FillDirection.Right, 1, 0)]
  [InlineData(FillDirection.Left, -1, 0)]
  [InlineData(FillDirection.Up, 0, -1)]
  [InlineData(FillDirection.Down, 0, 1)]
  public void AGradientReachesTheFrame(FillDirection direction, float x, float y) {
    _canvas.Fill(_area, _color, Vector4.One, direction);
    AssertExtracted(Vector4.Zero, quad => quad with { EndColor = Vector4.One, Direction = new Vector2(x, y) });
  }

  private void AssertExtracted(Vector4 radii, Func<OverlayQuad, OverlayQuad> change) {
    var frame = new RenderFrame();
    CanvasExtractor.Extract(_canvas, frame);
    var expected = Assert.Single(_canvas.Quads);
    var quad = new OverlayQuad(expected.Area, expected.Source, expected.Color, expected.Clip, radii) {
      Direction = Vector2.UnitX // Of a rectangle without a gradient, where it changes nothing.
    };
    Assert.Equal(change(quad), frame.Overlay[0]);
  }
}
