// Copyright (c) Bruno Sales <me@baliestri.dev>. All rights reserved.
// See the LICENSE file in the repository root for full license text.

using System.Drawing;
using System.Numerics;
using System.Runtime.InteropServices;

namespace Sylphie.UI;

/// <summary>Values of a <see cref="Fill" />, which may be between two of them.</summary>
/// <param name="Image">Image to show, or null for a plain color.</param>
/// <param name="Color">Color and opacity, which multiply the ones of the image.</param>
/// <param name="Radius">Radius of the corners.</param>
/// <param name="Border">Pixels of the image, from each edge, that keep their size.</param>
[StructLayout(LayoutKind.Auto)]
internal readonly record struct FillLook(ImageFile? Image, Vector4 Color, float Radius, float Border) {
  /// <summary>
  ///   Returns what is between two backgrounds, where nothing is an invisible one. Between different images, or between
  ///   an image and a color, it is already the second.
  /// </summary>
  internal static FillLook? Mix(FillLook? from, FillLook? to, float amount) {
    if ((from ?? to) is not { } first ||
        (to ?? from) is not { } second) { return null; }

    if (from is null) { first = first with { Color = first.Color with { W = 0 } }; }

    if (to is null) { second = second with { Color = second.Color with { W = 0 } }; }

    return first.Image != second.Image
      ? second
      : second with {
        Color = Mix(first.Color, second.Color, amount), Radius = float.Lerp(first.Radius, second.Radius, amount)
      };
  }

  internal void Draw(Canvas canvas, Screen screen, RectangleF area) {
    if (Color.W <= 0) { return; }

    if (Image is null) { canvas.Fill(area, Color, Radius * screen.Scale); }
    else if (Border > 0) { canvas.Paint(screen.Atlas.GetImage(Image), area, Color, Border, screen.Scale); }
    else { canvas.Paint(screen.Atlas.GetImage(Image), area, Color); }
  }

  /// <summary>The most visible color weighs more, so that a faint one does not tint the way.</summary>
  private static Vector4 Mix(Vector4 from, Vector4 to, float amount) {
    var opacity = float.Lerp(from.W, to.W, amount);
    return opacity <= 0
      ? to with { W = 0 }
      : (Vector4.Lerp(from * from.W, to * to.W, amount) / opacity) with { W = opacity };
  }
}
