// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Drawing;
using Hecate.Assets;

namespace Hecate.UI;

/// <summary>Images with the distances to each character of a font.</summary>
internal sealed class GlyphDistances {
  /// <param name="font">Characters and their image.</param>
  /// <param name="reach">How far from them an outline can go, in pixels of the window.</param>
  /// <param name="pixel">Pixels of the image of the font in one of the window.</param>
  internal GlyphDistances(FontData font, float reach, float pixel) {
    // An outline has at least a pixel, even in a small window.
    reach = MathF.Max(1, reach);
    // The soft edge takes another one.
    Margin = (int)MathF.Ceiling(reach * pixel) + (int)MathF.Ceiling(pixel);
    Range = (reach + 1) * pixel / DistanceField.EDGE;
    Characters =
      [.. font.Glyphs.Where(glyph => glyph.Value.Source is { Width: > 0, Height: > 0 }).Select(glyph => glyph.Key)];
    Images = new ImageData[Characters.Length];
    Parallel.For(0, Characters.Length, index => Images[index] =
      DistanceField.Draw(font.Image, Rectangle.Truncate(font.Glyphs[Characters[index]].Source), Margin, Range));
  }

  /// <summary>Characters that have something to draw, in the order of the images.</summary>
  internal int[] Characters { get; }

  internal ImageData[] Images { get; }

  /// <summary>How much larger than its character each image is at each side, in pixels of the image.</summary>
  internal int Margin { get; }

  /// <summary>Distance between the lightest and the darkest values of the images, in pixels of the image.</summary>
  internal float Range { get; }
}
