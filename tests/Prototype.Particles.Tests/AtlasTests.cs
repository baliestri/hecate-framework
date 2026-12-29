// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Drawing;
using Sylphie.Assets;

namespace Prototype.Particles.Tests;

public sealed class AtlasTests {
  private readonly ImageData _image = Atlas.Create();

  [Fact]
  public void EachPictureHasItsOwnPart() {
    RectangleF[] parts = [Atlas.Puff, Atlas.Glow, Atlas.Drop, Atlas.Sign];
    Assert.Equal(1, parts.Sum(part => part.Width * part.Height), 5);
    Assert.All(parts, part => Assert.All(parts.Where(other => other != part),
      other => Assert.False(part.IntersectsWith(other))));
  }

  [Fact]
  public void NoPictureReachesItsEdge() {
    // One that did would end in a straight line.
    for (var x = 0; x < _image.Width; x++)
      for (var y = 0; y < _image.Height; y++)
        if (x % Atlas.SIDE is 0 or Atlas.SIDE - 1 ||
            y is 0 or Atlas.SIDE - 1) { Assert.True(GetOpacity(x, y) <= 1, $"{x}, {y}"); }
  }

  [Fact]
  public void EveryPictureCanBeSeen()
    => Assert.All(Enumerable.Range(0, _image.Width / Atlas.SIDE), picture =>
    {
      var strongest = 0;
      for (var x = 0; x < Atlas.SIDE; x++)
        for (var y = 0; y < Atlas.SIDE; y++)
          strongest = Math.Max(strongest, GetOpacity(picture * Atlas.SIDE + x, y));

      Assert.InRange(strongest, 200, 255);
    });

  [Fact]
  public void IsWhiteMultipliedByTheOpacity() {
    for (var pixel = 0; pixel < _image.Pixels.Length; pixel += 4)
      Assert.True(_image.Pixels.AsSpan(pixel, 4).IndexOfAnyExcept(_image.Pixels[pixel + 3]) < 0);
  }

  private int GetOpacity(int x, int y)
    => _image.Pixels[(y * _image.Width + x) * 4 + 3];
}
