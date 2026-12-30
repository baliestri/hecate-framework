// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Sylphie.Assets;
using Sylphie.Graphics;

namespace Sylphie.Tests.Graphics;

public sealed class ColorTableTexelsTests {
  /// <summary>Red changes first in the texture too, so the order of the table is kept.</summary>
  [Fact]
  public void KeepsTheOrderAndAddsAFourthValue() {
    const int SIZE = ColorTableTexels.LEAST_SIZE;
    var values = Enumerable.Range(0, SIZE * SIZE * SIZE * 3).Select(index => index % 1009 / 1008f).ToArray();
    var texels = ColorTableTexels.Create(new ColorTableData(SIZE, values));
    Assert.Equal((SIZE, SIZE * SIZE * SIZE * 4), (texels.Size, texels.Values.Length));
    for (var color = 0; color < SIZE * SIZE * SIZE; color++) {
      for (var channel = 0; channel < 3; channel++)
        Assert.Equal(values[color * 3 + channel] * 65535, texels.Values[color * 4 + channel], 0.51f);

      Assert.Equal(65535, texels.Values[color * 4 + 3]);
    }
  }

  /// <summary>The colors between two steps are the ones that a GPU would find with a perfect filter.</summary>
  [Theory]
  [InlineData(2, 17)]
  [InlineData(3, 17)]
  [InlineData(4, 19)]
  [InlineData(9, 17)]
  [InlineData(16, 31)]
  [InlineData(17, 17)]
  [InlineData(33, 33)]
  public void ASmallTableGetsMoreTexelsWithTheSameColors(int size, int expected) {
    var random = new Random(3);
    var table = new ColorTableData(size,
      [.. Enumerable.Range(0, size * size * size * 3).Select(_ => random.NextSingle())]);
    var texels = ColorTableTexels.Create(table);
    Assert.Equal((expected, expected * expected * expected * 4), (texels.Size, texels.Values.Length));
    for (var index = 0; index < expected * expected * expected; index++) {
      var (red, green, blue) = (index % expected, index / expected % expected, index / (expected * expected));
      var place = new Vector3(red, green, blue);
      var found = Mix(table, place * (size - 1) / (expected - 1)) * 65535;
      Assert.Equal(found.X, texels.Values[index * 4], 1f);
      Assert.Equal(found.Y, texels.Values[index * 4 + 1], 1f);
      Assert.Equal(found.Z, texels.Values[index * 4 + 2], 1f);
      Assert.Equal(65535, texels.Values[index * 4 + 3]);
    }
  }

  /// <summary>The array is of the game, which can use it again.</summary>
  [Fact]
  public void CutsWhatTheScreenCannotShowWithoutChangingTheTable() {
    var values = new float[24];
    (values[0], values[1], values[2]) = (-0.5f, 1.5f, 0.5f);
    var texels = ColorTableTexels.Create(new ColorTableData(2, values));
    Assert.Equal<ushort>([0, 65535, 32768, 65535], texels.Values[..4]);
    Assert.Equal([-0.5f, 1.5f, 0.5f], values[..3]);
  }

  [Fact]
  public void AcceptsTheLargestSize()
    => Assert.Equal(65, ColorTableTexels.Create(Create(65)).Size);

  [Theory]
  [InlineData(1)]
  [InlineData(66)]
  [InlineData(0)]
  [InlineData(-2)]
  [InlineData(int.MaxValue)]
  public void RefusesOtherSizes(int size)
    => Assert.Throws<ArgumentOutOfRangeException>(()
      => ColorTableTexels.Create(new ColorTableData(size, new float[24])));

  [Theory]
  [InlineData(0)]
  [InlineData(1)]
  [InlineData(23)]
  [InlineData(25)]
  [InlineData(32)]
  public void RefusesAnotherNumberOfValues(int count)
    => Assert.Throws<ArgumentOutOfRangeException>(()
      => ColorTableTexels.Create(new ColorTableData(2, new float[count])));

  [Fact]
  public void RefusesATableWithoutValues()
    => Assert.Throws<ArgumentNullException>(() => ColorTableTexels.Create(new ColorTableData(2, null!)));

  [Theory]
  [InlineData(float.NaN)]
  [InlineData(float.PositiveInfinity)]
  [InlineData(float.NegativeInfinity)]
  public void RefusesWhatIsNotANumber(float value) {
    var table = Create(2);
    table.Values[^1] = value;
    Assert.Throws<ArgumentException>(() => ColorTableTexels.Create(table));
  }

  private static ColorTableData Create(int size)
    => new(size, new float[size * size * size * 3]);

  /// <summary>Returns the color at a place between the steps of a table.</summary>
  private static Vector3 Mix(ColorTableData table, Vector3 place) {
    var total = Vector3.Zero;
    for (var corner = 0; corner < 8; corner++) {
      var (red, redPart) = Choose(place.X, corner & 1);
      var (green, greenPart) = Choose(place.Y, corner >> 1 & 1);
      var (blue, bluePart) = Choose(place.Z, corner >> 2);
      var index = (red + (green + blue * table.Size) * table.Size) * 3;
      total += new Vector3(table.Values.AsSpan(index, 3)) * redPart * greenPart * bluePart;
    }

    return total;

    (int Step, float Part) Choose(float value, int side) {
      var first = Math.Min((int)value, table.Size - 2);
      return side == 0 ? (first, 1 - (value - first)) : (first + 1, value - first);
    }
  }
}
