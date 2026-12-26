// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Text;
using Sylphie.Assets;

namespace Sylphie.UI;

/// <summary>Measures and breaks text.</summary>
public sealed class Font(FontData data) {
  private readonly Glyph _unknown = data.Glyphs[new Rune('?').Value];

  public FontData Data { get; } = data;
  public float LineHeight => Data.LineHeight;

  /// <summary>Returns a question mark for characters that the font does not have.</summary>
  public Glyph GetGlyph(Rune character)
    => Data.Glyphs.GetValueOrDefault(character.Value, _unknown);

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
