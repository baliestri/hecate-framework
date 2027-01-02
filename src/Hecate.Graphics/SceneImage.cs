// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Hecate.Assets;

namespace Hecate.Graphics;

/// <summary>Prepares images for the scene, whose colors are linear.</summary>
internal static class SceneImage {
  private readonly static float[] _linear = [.. Enumerable.Range(0, 256).Select(value => ToLinear(value / 255f))];

  /// <summary>
  ///   What becomes of each color with each alpha, in the format sRGB of the GPU, which decodes it before it filters. The
  ///   256 colors of an alpha are together. Each one takes a power, which is too slow for every pixel of an image.
  /// </summary>
  private readonly static byte[] _separate = CreateTable(Multiply);

  /// <summary>Same for colors that are already multiplied by the alpha.</summary>
  private readonly static byte[] _multiplied = CreateTable(Encode);

  /// <summary>Creates the tables now, and not with the first image.</summary>
  internal static void Prepare()
    => RuntimeHelpers.RunClassConstructor(typeof(SceneImage).TypeHandle);

  /// <summary>
  ///   Returns the pixels in the format sRGB of the GPU. An <see cref="ImageData" /> has the encoded colors multiplied by
  ///   the alpha, which suits the overlay. Here, it is the linear colors that are multiplied, and then encoded.
  /// </summary>
  internal static byte[] Encode(ImageData image)
    => Encode(image.Pixels, true);

  /// <summary>Same for an image of a model, whose colors are not multiplied by the alpha yet.</summary>
  internal static byte[] Encode(ModelImage image)
    => Encode(image.Pixels, false);

  /// <summary>Writes pixels in the format sRGB of the GPU, with the linear colors multiplied by the alpha.</summary>
  /// <param name="pixels">Red, green, blue, and alpha of each pixel.</param>
  /// <param name="target">Where they go, with the same size. It is never read, because memory of the GPU is slow to read.</param>
  /// <param name="isMultiplied">Whether the encoded colors are already multiplied by the alpha.</param>
  /// <remarks>
  ///   It is optimized from the first call, because a game loads most of its images before .NET would do it by itself. The
  ///   first large one takes almost three times as long otherwise.
  /// </remarks>
  [MethodImpl(MethodImplOptions.AggressiveOptimization)]
  internal static void Encode(ReadOnlySpan<byte> pixels, Span<byte> target, bool isMultiplied) {
    var table = isMultiplied ? _multiplied : _separate;
    var source = MemoryMarshal.Cast<byte, uint>(pixels);
    var result = MemoryMarshal.Cast<byte, uint>(target)[..source.Length];
    for (var index = 0; index < source.Length; index++) {
      var pixel = source[index];
      var alpha = pixel >> 24;
      if (alpha != 255) {
        var row = alpha << 8;
        pixel = (alpha << 24) | ((uint)table[row | ((pixel >> 16) & 255)] << 16) |
                ((uint)table[row | ((pixel >> 8) & 255)] << 8) | table[row | (pixel & 255)];
      }

      result[index] = pixel;
    }
  }

  private static byte[] Encode(byte[] pixels, bool isMultiplied) {
    var result = new byte[pixels.Length];
    Encode(pixels, result, isMultiplied);
    return result;
  }

  private static byte[] CreateTable(Func<int, int, byte> convert)
    => [.. Enumerable.Range(0, 256 * 256).Select(index => convert(index & 255, index >> 8))];

  private static byte Encode(int value, int alpha) {
    if (value == 0 ||
        alpha == 0) { return 0; }

    return Multiply(Math.Min((value * 255 + alpha / 2) / alpha, 255), alpha);
  }

  /// <summary>Multiplies the linear color of a value by the alpha, and encodes it again.</summary>
  private static byte Multiply(int color, int alpha)
    => (byte)MathF.Round(ToEncoded(_linear[color] * alpha / 255) * 255);

  private static float ToLinear(float value)
    => value <= 0.04045f ? value / 12.92f : MathF.Pow((value + 0.055f) / 1.055f, 2.4f);

  private static float ToEncoded(float value)
    => value <= 0.0031308f ? value * 12.92f : 1.055f * MathF.Pow(value, 1 / 2.4f) - 0.055f;
}
