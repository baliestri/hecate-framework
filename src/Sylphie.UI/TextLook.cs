// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using System.Runtime.InteropServices;

namespace Sylphie.UI;

/// <summary>What a text takes from the elements around it, besides the font.</summary>
/// <param name="Color">Color and opacity.</param>
/// <param name="Outline">Line around the characters, or null for none.</param>
/// <param name="Shadow">Shadow of the characters, or null for none.</param>
[StructLayout(LayoutKind.Auto)]
internal readonly record struct TextLook(Vector4 Color, OutlineLook? Outline, ShadowLook? Shadow) {
  /// <summary>Look of a text without any style.</summary>
  internal static TextLook Default => new(Vector4.One, null, null);

  /// <summary>Returns the look inside an element with a style.</summary>
  internal TextLook Inside(Style style)
    => new(style.TextColor is { } color ? UiColor.FromRgb(color) : Color, style.TextOutline switch {
      null => Outline,
      { Thickness: > 0, Opacity: > 0 } outline => outline.Look,
      var _ => null
    }, style.TextShadow switch {
      null => Shadow,
      { Opacity: > 0 } shadow => shadow.Look,
      var _ => null
    });

  /// <summary>Draws a line, with what is around every character below all of them.</summary>
  /// <param name="canvas">Where to draw.</param>
  /// <param name="font">Font of the text.</param>
  /// <param name="text">Text without line breaks.</param>
  /// <param name="position">Top left of the line, in pixels of the window.</param>
  /// <param name="scale">Pixels of the window for each one of the style.</param>
  /// <param name="stretch">How much the characters stretch.</param>
  internal void Draw(Canvas canvas, Font font, ReadOnlySpan<char> text, Vector2 position, float scale, float stretch) {
    DrawShadow(canvas, font, text, position, scale, stretch);
    DrawOutline(canvas, font, text, position, scale, stretch);
    canvas.Write(font, text, position, Color, stretch);
  }

  /// <summary>Draws only the shadow of a line.</summary>
  /// <inheritdoc cref="Draw" />
  internal void DrawShadow(Canvas canvas, Font font, ReadOnlySpan<char> text, Vector2 position, float scale,
    float stretch) {
    if (Shadow is not { Color.W: > 0 } shadow) { return; }

    if (shadow is { Blur: 0, Spread: 0 }) {
      canvas.Write(font, text, position + shadow.Offset * scale, shadow.Color, stretch);
      return;
    }

    font.VerifyReach(MathF.Max(0, shadow.Spread) + shadow.Blur);
    canvas.WriteAround(font, text, position, shadow.Color, stretch, shadow.Spread * scale, shadow.Blur * scale,
      shadow.Offset * scale);
  }

  /// <summary>Draws only the outline of a line, with at least a pixel, which small windows would otherwise lose.</summary>
  /// <inheritdoc cref="Draw" />
  internal void DrawOutline(Canvas canvas, Font font, ReadOnlySpan<char> text, Vector2 position, float scale,
    float stretch) {
    if (Outline is not { Color.W: > 0, Thickness: > 0 } outline) { return; }

    font.VerifyReach(outline.Thickness);
    canvas.WriteAround(font, text, position, outline.Color, stretch, MathF.Max(1, outline.Thickness * scale), 0);
  }
}
