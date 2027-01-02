// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Hecate.Assets;
using Hecate.Graphics;

namespace Hecate.Tests.Graphics;

public sealed class SceneImageTests {
  [Fact]
  public void KeepsWhatIsOpaque() {
    byte[] pixels = [.. Enumerable.Range(0, 256).SelectMany(value => new byte[] { (byte)value, 0, 255, 255 })];
    Assert.Equal(pixels, Encode(new ImageData(256, 1, pixels)));
  }

  [Fact]
  public void WhatDoesNotAppearHasNoColor()
    => Assert.Equal(new byte[4], Encode(0, 0, 0, 0));

  /// <summary>The colors of the source are encoded and then multiplied by the alpha, as the loader leaves them.</summary>
  [Theory]
  [InlineData(1.0, 0.5)]
  [InlineData(0.5, 0.5)]
  [InlineData(0.8, 0.25)]
  [InlineData(0.2, 0.75)]
  public void MultipliesTheLinearColorByTheAlpha(double color, double alpha) {
    var a = (byte)Math.Round(alpha * 255);
    var stored = (byte)Math.Round(color * a);
    var pixel = Encode(stored, stored, stored, a);
    var linear = ToLinear(Math.Min((double)stored / a, 1)) * a / 255;
    Assert.InRange(ToLinear(pixel[0] / 255.0), linear - 0.004, linear + 0.004);
    Assert.Equal(a, pixel[3]);
  }

  /// <summary>Decoding the colors of the overlay as they are would give less than half of the light.</summary>
  [Fact]
  public void AWhiteEdgeStaysWhite()
    => Assert.Equal(188, Encode(128, 128, 128, 128)[0]);

  [Fact]
  public void DoesNotChangeTheImage() {
    byte[] pixels = [100, 100, 100, 128];
    Encode(new ImageData(1, 1, pixels));
    Assert.Equal([100, 100, 100, 128], pixels);
  }

  /// <summary>A color above the alpha is not of an image that was multiplied by it.</summary>
  [Fact]
  public void AColorAboveTheAlphaIsTheLimit()
    => Assert.Equal(Encode(128, 128, 128, 128), Encode(255, 200, 129, 128));

  [Fact]
  public void AnImageOfAModelKeepsWhatIsOpaque() {
    byte[] pixels = [.. Enumerable.Range(0, 256).SelectMany(value => new byte[] { (byte)value, 0, 255, 255 })];
    Assert.Equal(pixels, Encode(new ModelImage(256, 1, pixels, ImageFilter.Linear)));
  }

  /// <summary>The shader of the meshes divides by the alpha, and has to find the color of the file.</summary>
  /// <param name="alpha">Alpha of the pixels.</param>
  /// <param name="error">Most levels, from 0 to 255, that a color can be away.</param>
  [Theory]
  [InlineData(254, 1)]
  [InlineData(128, 1)]
  [InlineData(64, 2)]
  [InlineData(26, 5)]
  public void AnImageOfAModelCanBeDividedByTheAlpha(byte alpha, int error) {
    byte[] pixels = [.. Enumerable.Range(0, 256).SelectMany(value => new[] { (byte)value, (byte)0, (byte)0, alpha })];
    var encoded = Encode(new ModelImage(256, 1, pixels, ImageFilter.Linear));
    for (var value = 0; value < 256; value++) {
      Assert.Equal(alpha, encoded[value * 4 + 3]);
      var color = ToEncoded(ToLinear(encoded[value * 4] / 255.0) * 255 / alpha) * 255;
      Assert.InRange(color, value - error, value + error);
    }
  }

  /// <summary>The tables have what the formula gives, for every color with every alpha.</summary>
  /// <param name="isMultiplied">Whether the colors are already multiplied by the alpha.</param>
  [Theory]
  [InlineData(true)]
  [InlineData(false)]
  public void EveryColorIsTheOneOfTheFormula(bool isMultiplied) {
    byte[] pixels = [
      .. Enumerable.Range(0, 256 * 256).SelectMany(index
        => new[] { (byte)index, (byte)(255 - (index & 255)), (byte)(index * 7), (byte)(index >> 8) })
    ];
    var encoded = new byte[pixels.Length];
    SceneImage.Encode(pixels, encoded, isMultiplied);
    Assert.Equal(pixels.Select((value, index) => index % 4 == 3
      ? value
      : Calculate(value, pixels[index | 3], isMultiplied)), encoded);
  }

  [Fact]
  public void ConvertingAllocatesNothing() {
    var (pixels, target) = (new byte[64 * 1024], new byte[64 * 1024]);
    Assert.Equal(0, Garbage.Measure(() => SceneImage.Encode(pixels, target, true)));
  }

  /// <summary>Both kinds of image are the same for the shaders, so any of them suits a billboard and a mesh.</summary>
  [Fact]
  public void BothKindsOfImageAreTheSame()
    => Assert.Equal(Encode(100, 50, 25, 128),
      Encode(new ModelImage(1, 1, [199, 100, 50, 128], ImageFilter.Linear)));

  private static byte[] Encode(byte red, byte green, byte blue, byte alpha)
    => Encode(new ImageData(1, 1, [red, green, blue, alpha]));

  private static byte[] Encode(ImageData image)
    => Encode(image.Pixels, true);

  private static byte[] Encode(ModelImage image)
    => Encode(image.Pixels, false);

  private static byte[] Encode(byte[] pixels, bool isMultiplied) {
    var result = new byte[pixels.Length];
    SceneImage.Encode(pixels, result, isMultiplied);
    return result;
  }

  /// <summary>What the renderer calculated for each pixel before it had tables.</summary>
  private static byte Calculate(byte value, byte alpha, bool isMultiplied) {
    if (alpha == 255) { return value; }

    if (value == 0 ||
        alpha == 0) { return 0; }

    var color = (isMultiplied ? Math.Min((value * 255 + alpha / 2) / alpha, 255) : value) / 255f;
    var linear = color <= 0.04045f ? color / 12.92f : MathF.Pow((color + 0.055f) / 1.055f, 2.4f);
    linear = linear * alpha / 255;
    return (byte)MathF.Round(
      (linear <= 0.0031308f ? linear * 12.92f : 1.055f * MathF.Pow(linear, 1 / 2.4f) - 0.055f) * 255);
  }

  private static double ToLinear(double value)
    => value <= 0.04045 ? value / 12.92 : Math.Pow((value + 0.055) / 1.055, 2.4);

  private static double ToEncoded(double value)
    => value <= 0.0031308 ? value * 12.92 : 1.055 * Math.Pow(value, 1 / 2.4) - 0.055;
}
