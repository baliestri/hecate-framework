// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;

namespace Sylphie.UI;

/// <summary>Colors of the interface, which are drawn as they are, without lighting.</summary>
public static class UiColor {
  /// <summary>Converts a color written as 0xRRGGBB.</summary>
  public static Vector4 FromRgb(uint rgb, float alpha = 1)
    => new((rgb >> 16 & 0xFF) / 255f, (rgb >> 8 & 0xFF) / 255f, (rgb & 0xFF) / 255f, alpha);

  /// <summary>The most visible color weighs more, so that a faint one does not tint the way.</summary>
  internal static Vector4 Mix(Vector4 from, Vector4 to, float amount) {
    var opacity = float.Lerp(from.W, to.W, amount);
    return opacity <= 0
      ? to with { W = 0 }
      : (Vector4.Lerp(from * from.W, to * to.W, amount) / opacity) with { W = opacity };
  }

  /// <summary>Takes opacity and color from a color.</summary>
  /// <param name="color">Color to change.</param>
  /// <param name="opacity">How much of its opacity is left.</param>
  /// <param name="saturation">How much of its color is left, from 0, gray, to 1.</param>
  internal static Vector4 Fade(Vector4 color, float opacity, float saturation) {
    if (!saturation.Equals(1)) {
      // How much the eye notices each color, from Rec. 709. The shader has the same values, for the images.
      var gray = Vector4.Dot(color, new Vector4(0.2126f, 0.7152f, 0.0722f, 0));
      color = Vector4.Lerp(new Vector4(gray, gray, gray, color.W), color, saturation);
    }

    return color with { W = color.W * opacity };
  }
}
