// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Drawing;
using System.Numerics;
using Hecate.Assets;
using Prototype.Loading;

namespace Hecate.Tests.Prototypes.Loading;

public sealed class LoadingLayoutTests {
  [Theory]
  [InlineData(1280, 720)]
  [InlineData(3840, 2160)]
  [InlineData(400, 900)]
  [InlineData(1, 1)]
  public void StaysInsideTheWindow(float width, float height) {
    var layout = LoadingLayout.Create(new Vector2(width, height));
    var window = new RectangleF(0, 0, width, height);
    Assert.True(window.Contains(layout.Head));
    Assert.True(window.Contains(layout.Name));
    Assert.True(layout.Head.Bottom <= layout.Name.Top);
  }

  /// <summary>The script that builds the image says where the parts are, and the code repeats it.</summary>
  [Fact]
  public void ThePartsAreWhereTheImageHasThem() {
    var image = ImageLoader.Load(Path.Combine(AppContext.BaseDirectory, "Assets", "loading.png"));
    Assert.Equal(new Size(image.Width, image.Height), LoadingImage.Size);
    Assert.Equal(255, image.Pixels[0]);
    foreach (var part in new[] { LoadingImage.Head, LoadingImage.Name }) {
      Assert.True(HasPixels(part with { Height = 1 }));
      Assert.True(HasPixels(part with { Y = part.Bottom - 1, Height = 1 }));
      Assert.False(HasPixels(part with { Y = part.Y - 1, Height = 1 }));
    }

    bool HasPixels(Rectangle part) {
      return Enumerable.Range(0, part.Width * part.Height).Any(index
        => image.Pixels[((part.Y + index / part.Width) * image.Width + part.X + index % part.Width) * 4 + 3] > 0);
    }
  }
}
