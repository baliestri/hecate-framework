// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Drawing;
using System.Numerics;
using Sylphie.Core;
using Sylphie.UI;

namespace Sylphie.Tests.UI;

public sealed class StyleTests {
  [Fact]
  public void TextUsesTheNearestFontAndColor() {
    var outer = new Style { Font = TestScreen.LargeFace, TextColor = 0xFF0000 };
    var screen = new TestScreen(() => Compose.Column(Compose.Text("a"),
      Compose.Column(Compose.Text("a"), Compose.Column(Compose.Text("a")).Style(new Style { TextColor = 0x00FF00 }))
        .Style(outer)));
    var quads = screen.Draw();
    Assert.Equal([Vector4.One, new Vector4(1, 0, 0, 1), new Vector4(0, 1, 0, 1)], quads.Select(quad => quad.Color));
    Assert.True(quads[1].Area.Height > quads[0].Area.Height * 1.5f);
    Assert.Equal(quads[1].Area.Size, quads[2].Area.Size);
  }

  [Fact]
  public void ANewFontMovesWhatComesAfterTheText() {
    var isLarge = new Signal<bool>(false);
    var screen = new TestScreen(() => Compose.Column(Compose.Stack(Compose.Text(" ")), TestScreen.Box(10, 10))
      .Style(Bind.OneWay(() => new Style { Font = isLarge.Value ? TestScreen.LargeFace : TestScreen.Face })));
    var before = Assert.Single(screen.GetAreas()).Y;
    isLarge.Value = true;
    Assert.True(Assert.Single(screen.GetAreas()).Y > before * 1.8f);
  }

  [Fact]
  public void TheLastStyleReplacesTheOthers() {
    var screen = new TestScreen(() => TestScreen.Fill().Style(new Style()));
    Assert.Empty(screen.Draw());
  }

  [Fact]
  public void BackgroundsHaveCornersAndBorders() {
    var image = TestImage.Create();
    try {
      var screen = new TestScreen(() => Compose.Row(
        Compose.Stack().Style(new Style { Background = Fill.Color(0x336699, 8, 0.5f) }).Width(100).Height(100),
        Compose.Stack().Style(new Style { Background = Fill.Image(image, 1, 0xFF0000) }).Width(100).Height(100),
        Compose.Stack().Style(new Style { Background = Fill.Image(image) }).Width(100).Height(100)), image);
      screen.Resize(1920, 2160);
      var quads = screen.Draw();
      Assert.Equal((16f, new Vector4(0.2f, 0.4f, 0.6f, 0.5f)), (quads[0].Radius.TopLeft, quads[0].Color));
      Assert.Equal(new RectangleF(200, 0, 2, 2), quads[1].Area);
      Assert.All(quads.Skip(1).SkipLast(1), quad => Assert.Equal(new Vector4(1, 0, 0, 1), quad.Color));
      Assert.Equal(new RectangleF(400, 0, 200, 200), quads[^1].Area);
    }
    finally { File.Delete(image.Path); }
  }
}
