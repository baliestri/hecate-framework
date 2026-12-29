// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Drawing;
using Sylphie.Assets;

namespace Prototype.Particles.Tests;

public sealed class AtlasTests {
  private readonly ImageData _image = Atlas.Create();

  public static MatrixTheoryData<int, int> Pictures => new([0, 1, 2, 3], [0, 1]);

  [Fact]
  public void EachPictureHasItsOwnPart() {
    RectangleF[] parts = [
      Atlas.WideFlame, Atlas.ThinFlame, Atlas.DenseSmoke, Atlas.ThinSmoke, Atlas.Glow, Atlas.Drop, Atlas.Sign,
      Atlas.Beam
    ];
    Assert.Equal(1, parts.Sum(part => part.Width * part.Height), 5);
    Assert.All(parts, part => Assert.All(parts.Where(other => other != part),
      other => Assert.False(part.IntersectsWith(other))));
  }

  [Fact]
  public void EveryPictureHasATransparentMargin() {
    // Without it, one that is stretched would end in a straight line.
    for (var x = 0; x < _image.Width; x++)
      for (var y = 0; y < _image.Height; y++)
        if (IsMargin(x) ||
            IsMargin(y)) { Assert.True(GetOpacity(x, y) == 0, $"{x}, {y}"); }

    static bool IsMargin(int place) {
      return place % Atlas.SIDE is < Atlas.MARGIN or >= Atlas.SIDE - Atlas.MARGIN;
    }
  }

  [Theory]
  [MemberData(nameof(Pictures))]
  public void EveryPictureCanBeSeen(int column, int row) {
    var strongest = 0;
    for (var x = 0; x < Atlas.SIDE; x++)
      for (var y = 0; y < Atlas.SIDE; y++)
        strongest = Math.Max(strongest, GetOpacity(column * Atlas.SIDE + x, row * Atlas.SIDE + y));

    Assert.InRange(strongest, 200, 255);
  }

  [Theory]
  [InlineData(0)]
  [InlineData(1)]
  public void AFlameHasAHardEdge(int column) {
    // Most of it is opaque, unlike a light that fades from the center.
    var (seen, opaque) = (0, 0);
    for (var x = 0; x < Atlas.SIDE; x++)
      for (var y = 0; y < Atlas.SIDE; y++) {
        if (GetOpacity(column * Atlas.SIDE + x, y) > 0) { seen++; }

        if (GetOpacity(column * Atlas.SIDE + x, y) == 255) { opaque++; }
      }

    Assert.True(opaque > seen * 0.8, $"{opaque} of {seen}");
  }

  [Fact]
  public void TheColorsAreGraysMultipliedByTheOpacity() {
    for (var pixel = 0; pixel < _image.Pixels.Length; pixel += 4) {
      var colors = _image.Pixels.AsSpan(pixel, 3);
      Assert.True(colors.IndexOfAnyExcept(colors[0]) < 0 && colors[0] <= _image.Pixels[pixel + 3]);
    }
  }

  [Fact]
  public void IsTheSameEveryTime()
    => Assert.Equal(_image.Pixels, Atlas.Create().Pixels);

  private int GetOpacity(int x, int y)
    => _image.Pixels[(y * _image.Width + x) * 4 + 3];
}
