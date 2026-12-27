// Copyright (c) Bruno Sales <me@baliestri.dev>. All rights reserved.
// See the LICENSE file in the repository root for full license text.

using System.Drawing;
using System.Numerics;

namespace Sylphie.UI;

/// <summary>Background of an element: a color or an image.</summary>
public sealed record Fill {
  private readonly float _border;
  private readonly Vector4 _color;
  private readonly ImageFile? _image;
  private readonly float _radius;

  private Fill(ImageFile? image, Vector4 color, float radius, float border)
    => (_image, _color, _radius, _border) = (image, color, radius, border);

  /// <summary>Plain color.</summary>
  /// <param name="rgb">Color written as 0xRRGGBB.</param>
  /// <param name="radius">Radius of the corners.</param>
  /// <param name="opacity">From 0, invisible, to 1.</param>
  public static Fill Color(uint rgb, float radius = 0, float opacity = 1)
    => new(null, UiColor.FromRgb(rgb, opacity), radius, 0);

  /// <summary>Image stretched over the element.</summary>
  /// <param name="image">Image to show.</param>
  /// <param name="border">Pixels of the image, from each edge, that keep their size instead of stretching.</param>
  /// <param name="tint">Color, written as 0xRRGGBB, that multiplies the ones of the image.</param>
  /// <param name="opacity">From 0, invisible, to 1.</param>
  public static Fill Image(ImageFile image, float border = 0, uint tint = 0xFFFFFF, float opacity = 1) {
    ArgumentNullException.ThrowIfNull(image);
    ArgumentOutOfRangeException.ThrowIfNegative(border);
    return new Fill(image, UiColor.FromRgb(tint, opacity), 0, border);
  }

  internal void Draw(Canvas canvas, Screen screen, RectangleF area) {
    if (_image is null) { canvas.Fill(area, _color, _radius * screen.Scale); }
    else if (_border > 0) { canvas.Paint(screen.Atlas.GetImage(_image), area, _color, _border, screen.Scale); }
    else { canvas.Paint(screen.Atlas.GetImage(_image), area, _color); }
  }
}
