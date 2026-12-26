// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Drawing;
using System.Numerics;

namespace Sylphie.UI;

/// <summary>Collects the rectangles of one frame, from back to front. Positions are in pixels from the top left.</summary>
public sealed class Canvas(Font font) {
  private readonly List<UiQuad> _quads = [];

  public Font Font { get; } = font;
  public Vector2 Size { get; private set; }
  public IReadOnlyList<UiQuad> Quads => _quads;

  /// <summary>Discards the previous frame.</summary>
  public void Begin(Vector2 size) {
    Size = size;
    _quads.Clear();
  }

  public void Fill(RectangleF area, Vector4 color, float radius = 0) {
    var solid = new RectangleF(1.5f / Font.Data.Width, 1.5f / Font.Data.Height, 0, 0);
    _quads.Add(new UiQuad(area, solid, color, radius));
  }

  /// <summary>Writes one line, whose top left is the given position.</summary>
  public void Write(ReadOnlySpan<char> text, Vector2 position, Vector4 color) {
    var data = Font.Data;
    var pen = position.X;
    var baseline = MathF.Round(position.Y + data.Ascent);
    foreach (var character in text.EnumerateRunes()) {
      var glyph = Font.GetGlyph(character);
      var source = glyph.Source;
      if (source.Width > 0) {
        // Whole pixels keep the characters as sharp as they were drawn.
        var area = source with { X = MathF.Round(pen) + glyph.Offset.X, Y = baseline + glyph.Offset.Y };
        _quads.Add(new UiQuad(area,
          new RectangleF(source.X / data.Width, source.Y / data.Height, source.Width / data.Width,
            source.Height / data.Height), color, 0));
      }

      pen += glyph.Advance;
    }
  }
}
