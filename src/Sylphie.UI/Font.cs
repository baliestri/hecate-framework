// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Drawing;
using System.Globalization;
using System.Text;
using Sylphie.Assets;

namespace Sylphie.UI;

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
  /// <param name="data">Characters drawn at the size to use.</param>
  /// <param name="face">What the game asked for.</param>
  /// <param name="origin">Place of the image of the font in the larger one.</param>
  /// <param name="imageSize">Size of the larger image.</param>
  internal Font(FontData data, FontFace face, Point origin, Size imageSize) : this(data)
    => (_face, _origin, _imageSize) = (face, origin, imageSize);

  /// <summary>Font that also has images with the distances to its characters.</summary>
  /// <param name="data">Characters drawn at the size to use.</param>
  /// <param name="face">What the game asked for.</param>
  /// <param name="origin">Place of the image of the font in the larger one.</param>
  /// <param name="imageSize">Size of the larger image.</param>
  /// <param name="distances">Place in the larger image of the distances to each character.</param>
  /// <param name="margin">How much larger than the character they are at each side, in pixels.</param>
  /// <param name="range">Distance between their lightest and darkest values, in pixels.</param>
  internal Font(FontData data, FontFace face, Point origin, Size imageSize, IReadOnlyDictionary<int, Point> distances,
    int margin, float range) : this(data, face, origin, imageSize)
    => (_distances, Margin, Range) = (distances, margin, range);

  /// <summary>Characters and their image.</summary>
  public FontData Data { get; } = data;

  /// <summary>Distance between two lines, in pixels.</summary>
  public float LineHeight => Data.LineHeight;

  /// <summary>How much larger than a character the image of its distances is at each side, in pixels.</summary>
  internal int Margin { get; }

  /// <summary>Distance between the lightest and the darkest values of the images of distances, in pixels.</summary>
  internal float Range { get; }

  /// <summary>Returns a question mark for characters that the font does not have.</summary>
  public Glyph GetGlyph(Rune character)
    => Data.Glyphs.GetValueOrDefault(character.Value, _unknown);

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
