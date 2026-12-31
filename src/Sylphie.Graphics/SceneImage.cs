// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Sylphie.Assets;

namespace Sylphie.Graphics;

/// <summary>Prepares images for the scene, whose colors are linear.</summary>
internal static class SceneImage {
  private readonly static float[] _linear = [.. Enumerable.Range(0, 256).Select(value => ToLinear(value / 255f))];

  /// <summary>
  ///   Returns the pixels in the format sRGB of the GPU, which decodes them before it filters. An
  ///   <see cref="ImageData" /> has the encoded colors multiplied by the alpha, which suits the overlay. Here, it is the
  ///   linear colors that are multiplied, and then encoded.
  /// </summary>
  internal static byte[] Encode(ImageData image) {
    var pixels = image.Pixels.AsSpan().ToArray();
    for (var index = 0; index < pixels.Length; index += 4) {
      var alpha = pixels[index + 3];
      if (alpha == 255) { continue; }

      for (var channel = index; channel < index + 3; channel++) pixels[channel] = Encode(pixels[channel], alpha);
    }

    return pixels;
  }

  /// <summary>Same for an image of a model, whose colors are not multiplied by the alpha yet.</summary>
  internal static byte[] Encode(ModelImage image) {
    var pixels = image.Pixels.AsSpan().ToArray();
    for (var index = 0; index < pixels.Length; index += 4) {
      var alpha = pixels[index + 3];
      if (alpha == 255) { continue; }

      for (var channel = index; channel < index + 3; channel++) pixels[channel] = Multiply(pixels[channel], alpha);
    }

    return pixels;
  }

  private static byte Encode(byte value, byte alpha) {
    if (value == 0 ||
        alpha == 0) { return 0; }

    return Multiply(Math.Min((value * 255 + alpha / 2) / alpha, 255), alpha);
  }

  /// <summary>Multiplies the linear color of a value by the alpha, and encodes it again.</summary>
  private static byte Multiply(int color, byte alpha)
    => (byte)MathF.Round(ToEncoded(_linear[color] * alpha / 255) * 255);

  private static float ToLinear(float value)
    => value <= 0.04045f ? value / 12.92f : MathF.Pow((value + 0.055f) / 1.055f, 2.4f);

  private static float ToEncoded(float value)
    => value <= 0.0031308f ? value * 12.92f : 1.055f * MathF.Pow(value, 1 / 2.4f) - 0.055f;
}
