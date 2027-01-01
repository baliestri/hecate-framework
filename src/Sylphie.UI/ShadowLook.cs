// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Drawing;
using System.Numerics;
using System.Runtime.InteropServices;

namespace Sylphie.UI;

/// <summary>Values of a <see cref="Shadow" />, which may be between two of them.</summary>
/// <param name="Color">Color and opacity.</param>
/// <param name="Blur">Distance from the edges at which it disappears.</param>
/// <param name="Offset">Distance from the element.</param>
/// <param name="Spread">How much larger than the element it is, at each side.</param>
[StructLayout(LayoutKind.Auto)]
internal readonly record struct ShadowLook(Vector4 Color, float Blur, Vector2 Offset, float Spread) {
  /// <summary>Returns what is between two shadows. One that appears or disappears only changes its opacity.</summary>
  internal static ShadowLook? Mix(ShadowLook? from, ShadowLook? to, float amount) {
    if ((from ?? to) is not { } first ||
        (to ?? from) is not { } second) { return null; }

    if (from is null) { first = first with { Color = first.Color with { W = 0 } }; }

    if (to is null) { second = second with { Color = second.Color with { W = 0 } }; }

    return new ShadowLook(UiColor.Mix(first.Color, second.Color, amount), float.Lerp(first.Blur, second.Blur, amount),
      Vector2.Lerp(first.Offset, second.Offset, amount), float.Lerp(first.Spread, second.Spread, amount));
  }

  /// <summary>Draws the shadow. Behind an image, which may have invisible parts, it is also inside the element.</summary>
  /// <param name="canvas">Where to draw.</param>
  /// <param name="scale">Pixels of the window for each one of the style.</param>
  /// <param name="area">Place of the element.</param>
  /// <param name="background">Background of the element, whose corners it follows.</param>
  /// <param name="slant">Angle of the sides, in radians.</param>
  internal void Draw(Canvas canvas, float scale, RectangleF area, FillLook? background, float slant) {
    if (Color.W > 0) {
      canvas.Shadow(area, Color, Blur * scale, Offset * scale, Spread * scale,
        (background?.Radius ?? default).Scale(scale), background is { Image: null }, slant);
    }
  }
}
