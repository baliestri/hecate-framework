// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Sylphie.UI;

/// <summary>Background of an element: a color, a gradient, or an image.</summary>
public sealed record Fill {
  private Fill(FillLook look)
    => Look = look;

  internal FillLook Look { get; }

  /// <summary>Plain color.</summary>
  /// <param name="rgb">Color written as 0xRRGGBB.</param>
  /// <param name="radius">Radius of the corners, up to half of the smallest side.</param>
  /// <param name="opacity">From 0, invisible, to 1.</param>
  public static Fill Color(uint rgb, Corners radius = default, float opacity = 1)
    => new(new FillLook(null, UiColor.FromRgb(rgb, opacity), radius, 0));

  /// <summary>Color that changes little by little from one side of the element to the other.</summary>
  /// <param name="from">Color where it starts, written as 0xRRGGBB.</param>
  /// <param name="to">Color where it ends, written as 0xRRGGBB.</param>
  /// <param name="direction">Where it goes to.</param>
  /// <param name="radius">Radius of the corners, up to half of the smallest side.</param>
  /// <param name="fromOpacity">Opacity where it starts, from 0, invisible, to 1.</param>
  /// <param name="toOpacity">Opacity where it ends, from 0, invisible, to 1.</param>
  public static Fill Gradient(uint from, uint to, FillDirection direction = FillDirection.Down,
    Corners radius = default,
    float fromOpacity = 1, float toOpacity = 1)
    => new(new FillLook(null, UiColor.FromRgb(from, fromOpacity), radius, 0) {
      EndColor = UiColor.FromRgb(to, toOpacity), Direction = VerifyDirection(direction)
    });

  /// <summary>Returns a direction that a gradient can have.</summary>
  /// <exception cref="ArgumentOutOfRangeException">It goes around the center.</exception>
  internal static FillDirection VerifyDirection(FillDirection direction)
    => direction is not FillDirection.Clockwise
      ? direction
      : throw new ArgumentOutOfRangeException(nameof(direction), direction, "A gradient goes from side to side.");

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
  /// <param name="radius">Radius of the corners, for an image without a border.</param>
  /// <exception cref="ArgumentException">There are both a border and a radius.</exception>
  public static Fill Image(ImageFile image, float border = 0, uint tint = 0xFFFFFF, float opacity = 1,
    Corners radius = default) {
    ArgumentNullException.ThrowIfNull(image);
    ArgumentOutOfRangeException.ThrowIfNegative(border);
    if (border > 0 &&
        radius != default) {
      throw new ArgumentException("An image with a border already has its corners.", nameof(radius));
    }

    return new Fill(new FillLook(image, UiColor.FromRgb(tint, opacity), radius, border));
  }
}
