// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Sylphie.Assets;
using Sylphie.UI;

namespace Sylphie.Tests.UI;

public sealed class ImageReducerTests {
  [Theory]
  [InlineData(128, 128, 5)]
  [InlineData(88, 128, 4)]
  [InlineData(512, 128, 1)]
  [InlineData(2, 1, 1)]
  [InlineData(33, 64, 1)]
  public void HalvesWhileThereIsSomethingToSee(int width, int height, int count)
    => Assert.Equal(count, ImageReducer.Reduce(new ImageData(width, height, new byte[width * height * 4])).Length);

  [Fact]
  public void EachPixelIsTheAverageOfFour() {
    var pixels = new byte[16 * 16 * 4];
    // Only the first column has a color.
    for (var row = 0; row < 16; row++) (pixels[row * 64], pixels[row * 64 + 3]) = (100, 200);

    var versions = ImageReducer.Reduce(new ImageData(16, 16, pixels));
    Assert.Equal([16, 8], versions.Select(version => version.Width));
    var small = versions[1].Pixels;
    Assert.Equal((50, 100), (small[0], small[3]));
    Assert.All(small[4..32], channel => Assert.Equal(0, channel));
  }

  [Theory]
  [InlineData(200, 128)]
  [InlineData(65, 128)]
  [InlineData(64, 64)]
  [InlineData(30, 32)]
  [InlineData(1, 8)]
  public void TheAtlasNeverStretchesASmallerVersion(float height, float expected) {
    var image = PromptFrames.Images[0];
    var atlas = new Atlas([TestScreen.Face], [image]);
    atlas.Update(1080, 0);
    Assert.Equal(expected, atlas.GetImage(image, height).Size.Y);
  }
}
