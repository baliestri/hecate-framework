// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Prototype.Effects.Tests;

public sealed class PicturesTests {
  /// <summary>The tree is for a mask, and the cloud must not show the sides of its square.</summary>
  [Fact]
  public void TheTreeHasHardEdgesAndTheCloudFades() {
    var image = Pictures.CreateScene();
    var side = image.Height;
    Assert.Equal(side * 2, image.Width);
    var levels = new HashSet<byte>[] { [], [] };
    for (var index = 0; index < side * side * 2; index++) levels[index % image.Width / side].Add(Read(index));

    Assert.Equal<byte>([0, 255], levels[0].Order());
    Assert.True(levels[1].Count > 50);
    for (var place = 0; place < side; place++) {
      Assert.InRange(Read(side + place), 0, 1);
      Assert.InRange(Read(place * image.Width + side), 0, 1);
      Assert.InRange(Read(place * image.Width + image.Width - 1), 0, 1);
    }

    byte Read(int index) {
      return image.Pixels[index * 4 + 3];
    }
  }
}
