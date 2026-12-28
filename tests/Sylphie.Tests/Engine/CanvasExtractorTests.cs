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
  [Fact]
  public void EveryValueReachesTheFrame() {
    var canvas = new Canvas(TestFont.Create());
    canvas.Begin(new Vector2(100, 100));
    canvas.Outline(new RectangleF(10, 20, 30, 40), new Vector4(0.1f, 0.2f, 0.3f, 0.4f), 3, 5);
    var frame = new RenderFrame();
    CanvasExtractor.Extract(canvas, frame);
    var (expected, quad) = (canvas.Quads[0], frame.Overlay[0]);
    Assert.Equal(new OverlayQuad(expected.Area, expected.Source, expected.Color, expected.Clip, 5, 3), quad);
  }
}
