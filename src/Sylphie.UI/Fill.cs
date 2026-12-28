// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Sylphie.UI;

/// <summary>Background of an element: a color or an image.</summary>
public sealed record Fill {
  private Fill(FillLook look)
    => Look = look;

  internal FillLook Look { get; }

  /// <summary>Plain color.</summary>
  /// <param name="rgb">Color written as 0xRRGGBB.</param>
  /// <param name="radius">Radius of the corners.</param>
  /// <param name="opacity">From 0, invisible, to 1.</param>
  public static Fill Color(uint rgb, float radius = 0, float opacity = 1)
    => new(new FillLook(null, UiColor.FromRgb(rgb, opacity), radius, 0));

  /// <summary>White image stretched over the element, in the color of its text.</summary>
  /// <param name="image">Image to show.</param>
  /// <param name="border">Pixels of the image, from each edge, that keep their size instead of stretching.</param>
  /// <param name="opacity">From 0, invisible, to 1.</param>
  public static Fill Mask(ImageFile image, float border = 0, float opacity = 1) {
    var fill = Image(image, border, opacity: opacity);
    return new Fill(fill.Look with { IsMask = true });
  }

  /// <summary>Image stretched over the element.</summary>
  /// <param name="image">Image to show.</param>
  /// <param name="border">Pixels of the image, from each edge, that keep their size instead of stretching.</param>
  /// <param name="tint">Color, written as 0xRRGGBB, that multiplies the ones of the image.</param>
  /// <param name="opacity">From 0, invisible, to 1.</param>
  public static Fill Image(ImageFile image, float border = 0, uint tint = 0xFFFFFF, float opacity = 1) {
    ArgumentNullException.ThrowIfNull(image);
    ArgumentOutOfRangeException.ThrowIfNegative(border);
    return new Fill(new FillLook(image, UiColor.FromRgb(tint, opacity), 0, border));
  }
}
