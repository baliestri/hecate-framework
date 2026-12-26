// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Drawing;
using System.Numerics;
using Sylphie.UI;

namespace Sylphie.Tests.UI;

public sealed class CanvasTests {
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
    _canvas.Fill(new RectangleF(0, 0, 10, 10), Vector4.One, 4);
    Assert.Equal(4, Assert.Single(_canvas.Quads).Radius);
    _canvas.Begin(Vector2.One);
    Assert.Empty(_canvas.Quads);
  }
}
