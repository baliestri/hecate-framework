// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Drawing;
using Hecate.Assets;
using Hecate.Graphics;
using Prototype.Loading;

namespace Hecate.Tests.Prototypes.Loading;

public sealed class HeadAssemblyTests {
  private const int SIDE = 14;
  private readonly static RectangleF _area = new(100, 50, 303, 307);
  private readonly List<OverlayQuad> _quads = [];

  [Fact]
  public void LeavesTheEmptyBlocksOut() {
    new HeadAssembly(CreateHalf(), new Rectangle(0, 0, 28, 28)).Draw(_quads, _area, 1, 1);
    Assert.Equal(SIDE * SIDE / 2, _quads.Count);
  }

  [Fact]
  public void StartsWithoutAnyBlock()
    => Assert.Empty(Draw(0));

  [Fact]
  public void TheLowestBlocksComeFirst() {
    var quads = Draw(0.1f);
    Assert.NotEmpty(quads);
    Assert.All(quads, quad => Assert.True(quad.Source.Y > 0.5f));
  }

  [Fact]
  public void EndsWithEveryBlockInItsPlace() {
    var quads = Draw(1);
    Assert.Equal(SIDE * SIDE, quads.Length);
    Assert.All(quads, quad => Assert.Equal(1, quad.Color.W));
    // No hole and no block over another one: the areas add up to the whole, and none leaves it.
    Assert.Equal(_area.Width * _area.Height, quads.Sum(quad => quad.Area.Width * quad.Area.Height));
    Assert.All(quads, quad => Assert.True(_area.Contains(quad.Area)));
    Assert.All(quads, quad => Assert.Equal((quad.Area.X - _area.X) / _area.Width, quad.Source.X, 4));
  }

  [Fact]
  public void HidesAllOfThemTogether()
    => Assert.All(Draw(1, 0.25f), quad => Assert.Equal(0.25f, quad.Color.W));

  private OverlayQuad[] Draw(float progress, float opacity = 1) {
    var image = new ImageData(28, 28, [.. Enumerable.Repeat((byte)255, 28 * 28 * 4)]);
    new HeadAssembly(image, new Rectangle(0, 0, 28, 28)).Draw(_quads, _area, progress, opacity);
    return [.. _quads];
  }

  /// <summary>Only the left half has something.</summary>
  private static ImageData CreateHalf() {
    var pixels = new byte[28 * 28 * 4];
    for (var y = 0; y < 28; y++) pixels.AsSpan(y * 28 * 4, 14 * 4).Fill(255);

    return new ImageData(28, 28, pixels);
  }
}
