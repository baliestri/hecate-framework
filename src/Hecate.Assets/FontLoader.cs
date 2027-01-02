// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Buffers.Binary;
using System.Drawing;
using System.Numerics;
using StbTrueTypeSharp;

namespace Hecate.Assets;

/// <summary>Reads TrueType fonts.</summary>
public static unsafe class FontLoader {
  private const int WIDTH = 512;
  private const int GAP = 1;
  private const int SOLID_SIZE = 3;
  private const int HEADER = 12;
  private const uint CHECKSUM = 0xB1B0AFBA; // Of any font: each file has a number that makes its sum end in this one.

  /// <summary>Latin letters with accents, digits and the punctuation used in texts.</summary>
  private readonly static int[] _characters = [
    .. Enumerable.Range(0x20, 0x5F), .. Enumerable.Range(0xA0, 0xE0), .. "–—‘’“”•…€".Select(character => (int)character)
  ];

  /// <summary>Draws the characters of a TrueType font with the given line size in pixels.</summary>
  /// <exception cref="AssetException">The file cannot be read, is damaged, or is not a font.</exception>
  public static FontData Load(string path, float size) {
    ArgumentOutOfRangeException.ThrowIfNegativeOrZero(size);
    return Read(AssetFile.Read(path, "font"), path, size);
  }

  /// <summary>Draws the characters of a TrueType font that is already in memory.</summary>
  /// <param name="content">Whole content of the file, which does not change.</param>
  /// <param name="name">Name of the file, for the message of an error.</param>
  /// <param name="size">Size of a line, in pixels.</param>
  /// <exception cref="AssetException">The content is damaged or is not a font.</exception>
  public static FontData Read(byte[] content, string name, float size) {
    ArgumentNullException.ThrowIfNull(content);
    ArgumentException.ThrowIfNullOrWhiteSpace(name);
    ArgumentOutOfRangeException.ThrowIfNegativeOrZero(size);
    try { return Draw(content, size); }
    // The decoder reports what it does not support with a plain exception.
    catch (Exception error) when (error is not OutOfMemoryException) {
      throw new AssetException($"Cannot load font '{name}': {error.Message}", error);
    }
  }

  private static FontData Draw(byte[] file, float size) {
    Check(file);
    fixed (byte* data = file) {
      using var info = new StbTrueType.stbtt_fontinfo();
      if (StbTrueType.stbtt_InitFont(info, data, 0) == 0) {
        throw new InvalidDataException("It does not have what a TrueType font needs.");
      }

      var scale = StbTrueType.stbtt_ScaleForPixelHeight(info, size);
      int ascent, descent, gap;
      StbTrueType.stbtt_GetFontVMetrics(info, &ascent, &descent, &gap);
      var glyphs = Arrange(info, scale, out var height);
      var pixels = new byte[WIDTH * height];
      for (var row = 0; row < SOLID_SIZE; row++) pixels.AsSpan(row * WIDTH, SOLID_SIZE).Fill(byte.MaxValue);

      fixed (byte* target = pixels) {
        foreach (var (character, glyph) in glyphs)
          StbTrueType.stbtt_MakeCodepointBitmap(info, target + (int)glyph.Source.Y * WIDTH + (int)glyph.Source.X,
            (int)glyph.Source.Width, (int)glyph.Source.Height, WIDTH, scale, scale, character);
      }

      return new FontData(Whiten(WIDTH, height, pixels), size, ascent * scale, (ascent - descent + gap) * scale,
        glyphs);
    }
  }

  /// <summary>
  ///   Checks that the font is as it was written. The decoder trusts the file: a wrong byte can make it read outside the
  ///   memory of the file, which ends the program without an exception that could be caught.
  /// </summary>
  private static void Check(ReadOnlySpan<byte> file) {
    if (file.Length < HEADER ||
        !(file.StartsWith("\0\u0001\0\0"u8) || file.StartsWith("true"u8) || file.StartsWith("OTTO"u8))) {
      throw new InvalidDataException("It is not a TrueType font.");
    }

    var sum = 0u;
    for (; file.Length >= sizeof(uint); file = file[sizeof(uint)..]) sum += BinaryPrimitives.ReadUInt32BigEndian(file);

    Span<byte> last = stackalloc byte[sizeof(uint)]; // What is left, completed with zeros.
    last.Clear();
    file.CopyTo(last);
    if (sum + BinaryPrimitives.ReadUInt32BigEndian(last) != CHECKSUM) {
      throw new InvalidDataException("It is damaged or not complete.");
    }
  }

  /// <summary>Turns coverage into white with that much alpha.</summary>
  private static ImageData Whiten(int width, int height, byte[] coverage) {
    var pixels = new byte[coverage.Length * 4];
    for (var index = 0; index < coverage.Length; index++) pixels.AsSpan(index * 4, 4).Fill(coverage[index]);

    return new ImageData(width, height, pixels);
  }

  /// <summary>Places the characters in rows, from the left to the right.</summary>
  private static Dictionary<int, Glyph> Arrange(StbTrueType.stbtt_fontinfo info, float scale, out int height) {
    var glyphs = new Dictionary<int, Glyph>();
    var (x, y, rowHeight) = (SOLID_SIZE + GAP, 0, SOLID_SIZE);
    foreach (var character in _characters) {
      if (StbTrueType.stbtt_FindGlyphIndex(info, character) == 0) { continue; }

      int advance, bearing, left, top, right, bottom;
      StbTrueType.stbtt_GetCodepointHMetrics(info, character, &advance, &bearing);
      StbTrueType.stbtt_GetCodepointBitmapBox(info, character, scale, scale, &left, &top, &right, &bottom);
      var (width, rows) = (right - left, bottom - top);
      if (x + width > WIDTH) { (x, y, rowHeight) = (0, y + rowHeight + GAP, 0); }

      glyphs.Add(character,
        new Glyph(new RectangleF(x, y, width, rows), new Vector2(left, top), advance * scale));
      x += width + GAP;
      rowHeight = Math.Max(rowHeight, rows);
    }

    height = y + rowHeight;
    return glyphs;
  }
}
