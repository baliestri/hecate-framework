// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Sylphie.UI;

namespace Prototype.Effects.Tests;

public sealed class TextPanelTests {
  [Fact]
  public void StaysInsideTheWindow() {
    var canvas = new Canvas(ShowcaseFont.Load());
    canvas.Begin(new Vector2(1600, 900));
    TextPanel.Draw(canvas, []);
    Assert.Empty(canvas.Quads);
    TextPanel.Draw(canvas, ["Colors: dusk to faded, 50%", "Another line"]);
    var panel = canvas.Quads[0].Area;
    Assert.True(canvas.Quads.Count > 25);
    Assert.Equal((24, 876), (panel.Left, panel.Bottom));
    Assert.All(canvas.Quads, quad => Assert.True(panel.Contains(quad.Area)));
  }
}
