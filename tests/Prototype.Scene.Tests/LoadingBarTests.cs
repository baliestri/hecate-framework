// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Drawing;
using System.Numerics;
using Sylphie.Graphics;

namespace Prototype.Scene.Tests;

public sealed class LoadingBarTests {
  [Theory]
  [InlineData(0, 0)]
  [InlineData(0.5f, 240)]
  [InlineData(1, 480)]
  public void ShowsThePartThatIsLoaded(float progress, float width) {
    var frame = new RenderFrame();
    LoadingBar.Draw(frame, new Vector2(1600, 900), progress);
    var quads = frame.Overlay.ToArray();
    Assert.Equal(2, quads.Length);
    Assert.Equal(new RectangleF(560, 445, 480, 10), quads[1].Area);
    Assert.Equal(new RectangleF(560, 445, width, 10), quads[1].Clip);
    Assert.True(quads[0].Area.Contains(quads[1].Area));
  }
}
