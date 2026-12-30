// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Sylphie.Assets;

namespace Prototype.Effects.Tests;

public sealed class LooksTests {
  [Fact]
  public void EachNameHasATableThatTheRendererAccepts() {
    foreach (var name in Looks.Names) {
      var table = Looks.Create(name);
      Assert.InRange(table.Size, ColorTableData.LEAST_SIZE, ColorTableData.GREATEST_SIZE);
      Assert.Equal(table.Size * table.Size * table.Size * 3, table.Values.Length);
      Assert.All(table.Values, value => Assert.InRange(value, 0, 1));
    }

    Assert.Throws<ArgumentOutOfRangeException>(() => Looks.Create("night"));
  }

  /// <summary>The same tint for every light could be made without a table.</summary>
  [Fact]
  public void DuskHasBlueShadowsAndOrangeLights() {
    var table = Looks.Create(Looks.DUSK);
    var (dark, bright) = (Find(table, 6, 6, 6), Find(table, 26, 26, 26));
    Assert.True(dark.Z > dark.X + 0.1f, $"{dark}");
    Assert.True(bright.X > bright.Z + 0.1f, $"{bright}");
  }

  [Fact]
  public void FadedLosesItsBlackAndItsGreensButNotItsReds() {
    var table = Looks.Create(Looks.FADED);
    Assert.True(Find(table, 0, 0, 0).Y > 0.1f);
    var (green, red) = (Find(table, 4, 24, 4), Find(table, 24, 4, 4));
    Assert.True(green.Y - green.X < 0.15f, $"{green}");
    Assert.True(red.X - red.Y > 0.3f, $"{red}");
  }

  private static Vector3 Find(ColorTableData table, int red, int green, int blue)
    => new(table.Values.AsSpan((red + (green + blue * table.Size) * table.Size) * 3, 3));
}
