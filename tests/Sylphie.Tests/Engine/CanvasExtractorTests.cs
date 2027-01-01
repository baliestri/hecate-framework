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

  [Fact]
  public void WhatSurroundsATextReachesTheFrame() {
    var face = new FontFace("VarelaRound-Regular.ttf", 20) { Reach = 4 };
    var atlas = new Atlas([face], []);
    atlas.Update(1080, 0);
    var canvas = new Canvas(atlas);
    canvas.Begin(new Vector2(100, 100));
    canvas.WriteAround(atlas.GetFont(face), "a", new Vector2(10, 10), _color, 1, 1, 2);
    var frame = new RenderFrame();
    CanvasExtractor.Extract(canvas, frame);
    var (quad, source) = (Assert.Single(frame.Overlay.ToArray()), Assert.Single(canvas.Quads));
    Assert.Equal((source.Area, source.Source, 1, 2, source.Range), (quad.Area, quad.Source, quad.Spread, quad.Blur,
      quad.Range));
    Assert.True(quad.Range > 4);
  }

  [Fact]
  public void ACutReachesTheFrame() {
    _canvas.PushClip(new RectangleF(1, 2, 30, 40), new Corners(1, 2, 3, 4), 0.25f);
    _canvas.PushSector(new Vector2(5, 6), 0.75f);
    _canvas.Fill(_area, _color, 0, -0.5f);
    _canvas.PopSector();
    _canvas.PopClip();
    _canvas.PushSaturation(0.5f);
    _canvas.Paint(new UiImage(new RectangleF(0, 0, 1, 1), Vector2.One), _area, _color);
    _canvas.PopSaturation();
    _canvas.Fill(_area, _color);
    var frame = new RenderFrame();
    CanvasExtractor.Extract(_canvas, frame);
    Assert.Equal([
      new OverlayCut {
        Area = new RectangleF(1, 2, 30, 40), Radii = new Vector4(1, 2, 3, 4), AreaSlant = MathF.Tan(0.25f),
        Center = new Vector2(5, 6), Amount = 0.75f, Slant = MathF.Tan(-0.5f)
      },
      new OverlayCut { Saturation = 0.5f }
    ], frame.OverlayCuts.ToArray());
    Assert.Equal([1, 2, 0], frame.Overlay.ToArray().Select(quad => quad.Cut));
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
