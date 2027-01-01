// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Drawing;
using Sylphie.Assets;

namespace Sylphie.UI;

/// <summary>Images with the distances to each character of a font.</summary>
internal sealed class GlyphDistances {
  /// <param name="font">Characters, drawn at the size to use.</param>
  /// <param name="reach">How far from them an outline can go, in pixels of their image.</param>
  internal GlyphDistances(FontData font, float reach) {
    // An outline has at least a pixel, even in a small window.
    reach = MathF.Max(1, reach);
    Margin = (int)MathF.Ceiling(reach) + 1;
    Range = (reach + 1) / DistanceField.EDGE;
    Characters = [.. font.Glyphs.Where(glyph => glyph.Value.Source.Width > 0).Select(glyph => glyph.Key)];
    Images = new ImageData[Characters.Length];
    Parallel.For(0, Characters.Length, index => Images[index] =
      DistanceField.Draw(font.Image, Rectangle.Truncate(font.Glyphs[Characters[index]].Source), Margin, Range));
  }

  /// <summary>Characters that have something to draw, in the order of the images.</summary>
  internal int[] Characters { get; }

  internal ImageData[] Images { get; }

  /// <summary>How much larger than its character each image is at each side, in pixels.</summary>
  internal int Margin { get; }

  /// <summary>Distance between the lightest and the darkest values of the images, in pixels.</summary>
  internal float Range { get; }
}
