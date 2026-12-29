// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;

namespace Sylphie.Core;

/// <summary>Creates colors for the scene, whose lighting is calculated in linear space.</summary>
public static class LinearColor {
  /// <summary>Converts a 0xRRGGBB color to the linear space used for lighting, with W equal to 1.</summary>
  public static Vector4 FromRgb(uint rgb)
    => new(ToLinear(rgb >> 16 & 0xFF), ToLinear(rgb >> 8 & 0xFF), ToLinear(rgb & 0xFF), 1);

  private static float ToLinear(uint channel) {
    var value = channel / 255f;
    return value <= 0.04045f ? value / 12.92f : MathF.Pow((value + 0.055f) / 1.055f, 2.4f);
  }
}
