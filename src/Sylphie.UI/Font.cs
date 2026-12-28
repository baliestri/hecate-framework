// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Drawing;
using System.Text;
using Sylphie.Assets;

namespace Sylphie.UI;

/// <summary>Measures and breaks text.</summary>
/// <param name="data">Characters drawn at the size to use.</param>
public sealed class Font(FontData data) {
  private readonly Size _imageSize = new(data.Image.Width, data.Image.Height);
  private readonly Point _origin;
  private readonly Glyph _unknown = data.Glyphs[new Rune('?').Value];

  /// <summary>Font whose characters were copied to a larger image.</summary>
  internal Font(FontData data, Point origin, Size imageSize) : this(data)
    => (_origin, _imageSize) = (origin, imageSize);

  /// <summary>Characters and their image.</summary>
  public FontData Data { get; } = data;

  /// <summary>Distance between two lines, in pixels.</summary>
  public float LineHeight => Data.LineHeight;

  /// <summary>Returns a question mark for characters that the font does not have.</summary>
  public Glyph GetGlyph(Rune character)
    => Data.Glyphs.GetValueOrDefault(character.Value, _unknown);

  /// <summary>Converts an area of the image of the font to fractions of the image that the canvas draws with.</summary>
  internal RectangleF GetSource(RectangleF area)
    => new((_origin.X + area.X) / _imageSize.Width, (_origin.Y + area.Y) / _imageSize.Height,
      area.Width / _imageSize.Width, area.Height / _imageSize.Height);

  /// <summary>Returns the width of a line, in pixels.</summary>
  public float Measure(ReadOnlySpan<char> text) {
    var width = 0f;
    foreach (var character in text.EnumerateRunes()) width += GetGlyph(character).Advance;

    return width;
  }

  /// <summary>Breaks text at spaces, or inside words that are wider than a line.</summary>
  public IReadOnlyList<string> Wrap(string text, float width) {
    ArgumentNullException.ThrowIfNull(text);
    ArgumentOutOfRangeException.ThrowIfNegativeOrZero(width);
    var lines = new List<string>();
    var rest = text.AsSpan().Trim();
    while (!rest.IsEmpty) {
      var length = GetLineLength(rest, width);
      lines.Add(rest[..length].TrimEnd().ToString());
      rest = rest[length..].TrimStart();
    }

    return lines;
  }

  private int GetLineLength(ReadOnlySpan<char> text, float width) {
    var (length, lastBreak, used) = (0, 0, 0f);
    foreach (var character in text.EnumerateRunes()) {
      if (Rune.IsWhiteSpace(character)) { lastBreak = length; }

      used += GetGlyph(character).Advance;
      if (used > width &&
          length > 0) { return lastBreak > 0 ? lastBreak : length; }

      length += character.Utf16SequenceLength;
    }

    return length;
  }
}
