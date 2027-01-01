// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Drawing;
using System.Numerics;
using System.Runtime.InteropServices;

namespace Sylphie.UI;

/// <summary>Values of an <see cref="Outline" />, which may be between two of them.</summary>
/// <param name="Color">Color and opacity.</param>
/// <param name="Thickness">Thickness, in pixels of a screen that is 1080 pixels tall.</param>
[StructLayout(LayoutKind.Auto)]
internal readonly record struct OutlineLook(Vector4 Color, float Thickness) {
  /// <summary>Returns what is between two outlines. One that appears or disappears only changes its opacity.</summary>
  internal static OutlineLook? Mix(OutlineLook? from, OutlineLook? to, float amount) {
    if ((from ?? to) is not { } first ||
        (to ?? from) is not { } second) { return null; }

    if (from is null) { first = first with { Color = first.Color with { W = 0 } }; }

    if (to is null) { second = second with { Color = second.Color with { W = 0 } }; }

    return new OutlineLook(UiColor.Mix(first.Color, second.Color, amount),
      float.Lerp(first.Thickness, second.Thickness, amount));
  }

  /// <summary>Draws the outline, with at least a pixel, which small windows would otherwise lose.</summary>
  /// <param name="canvas">Where to draw.</param>
  /// <param name="scale">Pixels of the window for each one of the style.</param>
  /// <param name="area">Place of the element.</param>
  /// <param name="radius">Radius of the corners, in pixels of the style.</param>
  /// <param name="slant">Angle of the sides, in radians.</param>
  internal void Draw(Canvas canvas, float scale, RectangleF area, Corners radius, float slant) {
    if (Color.W > 0 &&
        Thickness > 0) { canvas.Outline(area, Color, MathF.Max(1, Thickness * scale), radius.Scale(scale), slant); }
  }
}
