// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Drawing;
using System.Globalization;
using System.Text;
using Hecate.Assets;

namespace Hecate.UI;

/// <summary>Measures and breaks text.</summary>
/// <param name="data">Characters drawn at the size to use.</param>
public sealed class Font(FontData data) {
  /// <summary>Distance that nobody sees, in pixels of a screen that is 1080 pixels tall.</summary>
  private const float TOLERANCE = 0.01f;

  /// <summary>Character shown in the place of the ones that the font does not have.</summary>
  private const int UNKNOWN = '?';

  private readonly IReadOnlyDictionary<int, Point>? _distances;
  private readonly FontFace? _face;
  private readonly Size _imageSize = new(data.Image.Width, data.Image.Height);
  private readonly Point _origin;
  private readonly Glyph _unknown = data.Glyphs[UNKNOWN];

  /// <summary>Font whose characters were copied to a larger image.</summary>
  /// <param name="data">Characters and their image.</param>
  /// <param name="face">What the game asked for.</param>
  /// <param name="ratio">Size to use, divided by the one that the characters were drawn for.</param>
  /// <param name="origin">Place of the image of the font in the larger one.</param>
  /// <param name="imageSize">Size of the larger image.</param>
  internal Font(FontData data, FontFace face, float ratio, Point origin, Size imageSize) : this(data)
    => (_face, Ratio, _origin, _imageSize) = (face, ratio, origin, imageSize);

  /// <summary>Font that also has images with the distances to its characters.</summary>
  /// <param name="data">Characters and their image.</param>
  /// <param name="face">What the game asked for.</param>
  /// <param name="ratio">Size to use, divided by the one that the characters were drawn for.</param>
  /// <param name="origin">Place of the image of the font in the larger one.</param>
  /// <param name="imageSize">Size of the larger image.</param>
  /// <param name="distances">Place in the larger image of the distances to each character.</param>
  /// <param name="margin">How much larger than the character they are at each side, in pixels of the image.</param>
  /// <param name="range">Distance between their lightest and darkest values, in pixels of the image.</param>
  internal Font(FontData data, FontFace face, float ratio, Point origin, Size imageSize,
    IReadOnlyDictionary<int, Point> distances, int margin, float range) : this(data, face, ratio, origin, imageSize)
    => (_distances, Margin, Range) = (distances, margin, range);

  /// <summary>Characters and their image, as they were drawn, which may be for another size.</summary>
  public FontData Data { get; } = data;

  /// <summary>Size of the font divided by the one that its characters were drawn for.</summary>
  internal float Ratio { get; } = 1;

  /// <summary>Distance from the top of a line to its baseline, in pixels.</summary>
  internal float Ascent => Data.Ascent * Ratio;

  /// <summary>Distance between two lines, in pixels.</summary>
  public float LineHeight => Data.LineHeight * Ratio;

  /// <summary>How much larger than a character the image of its distances is at each side, in pixels of the image.</summary>
  internal int Margin { get; }

  /// <summary>Distance between the lightest and the darkest values of the images of distances, in pixels of the image.</summary>
  internal float Range { get; }

  /// <summary>Returns a question mark for characters that the font does not have.</summary>
  /// <remarks>
  ///   The offset and the advance are in pixels of the font. The source is in pixels of the image, which are others when
  ///   the characters were drawn for another size.
  /// </remarks>
  public Glyph GetGlyph(Rune character) {
    var glyph = Data.Glyphs.GetValueOrDefault(character.Value, _unknown);
    return glyph with { Offset = glyph.Offset * Ratio, Advance = glyph.Advance * Ratio };
  }

  /// <summary>Converts an area of the image of the font to fractions of the image that the canvas draws with.</summary>
  internal RectangleF GetSource(RectangleF area)
    => new((_origin.X + area.X) / _imageSize.Width, (_origin.Y + area.Y) / _imageSize.Height,
      area.Width / _imageSize.Width, area.Height / _imageSize.Height);

  /// <summary>Returns where the distances to a character are, as fractions of the image that the canvas draws with.</summary>
  internal RectangleF GetDistances(Rune character) {
    var (place, size) = (_distances!.GetValueOrDefault(character.Value, _distances![UNKNOWN]),
      GetGlyph(character).Source.Size);
    return new RectangleF((float)place.X / _imageSize.Width, (float)place.Y / _imageSize.Height,
      (size.Width + Margin * 2) / _imageSize.Width, (size.Height + Margin * 2) / _imageSize.Height);
  }

  /// <summary>Checks that an outline or a shadow fits, in pixels of a screen that is 1080 pixels tall.</summary>
  /// <exception cref="InvalidOperationException">It is larger than the reach of the font.</exception>
  internal void VerifyReach(float needed) {
    // In the middle of a motion, a value may pass the one of both ends by the last digit.
    if (needed > (_face?.Reach ?? 0) + TOLERANCE) {
      throw new InvalidOperationException(string.Create(CultureInfo.InvariantCulture,
        $"An outline or a shadow needs a font with a {nameof(FontFace.Reach)} of {needed}, and the one of the font '{
          _face?.Path}' of size {_face?.Size} is {_face?.Reach}."));
    }
  }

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
