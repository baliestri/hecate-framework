// Copyright (c) Bruno Sales <me@baliestri.dev>. All rights reserved.
// See the LICENSE file in the repository root for full license text.

using System.Drawing;
using System.Numerics;
using StbTrueTypeSharp;

namespace Sylphie.Assets;

/// <summary>Reads TrueType fonts.</summary>
public static unsafe class FontLoader {
  private const int WIDTH = 512;
  private const int GAP = 1;
  private const int SOLID_SIZE = 3;

  /// <summary>Latin letters with accents, digits and the punctuation used in texts.</summary>
  private readonly static int[] _characters = [
    .. Enumerable.Range(0x20, 0x5F), .. Enumerable.Range(0xA0, 0xE0), .. "–—‘’“”•…€".Select(character => (int)character)
  ];

  /// <summary>Draws the characters of a TrueType font with the given line size in pixels.</summary>
  public static FontData Load(string path, float size) {
    ArgumentException.ThrowIfNullOrWhiteSpace(path);
    ArgumentOutOfRangeException.ThrowIfNegativeOrZero(size);
    try { return Draw(File.ReadAllBytes(path), size); }
    catch (Exception error) when (error is IOException or UnauthorizedAccessException or InvalidDataException) {
      throw new AssetException($"Cannot load font '{path}': {error.Message}", error);
    }
  }

  private static FontData Draw(byte[] file, float size) {
    fixed (byte* data = file) {
      using var info = new StbTrueType.stbtt_fontinfo();
      if (file.Length < 12 ||
          StbTrueType.stbtt_InitFont(info, data, 0) == 0) {
        throw new InvalidDataException("It is not a TrueType font.");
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

      return new FontData(Whiten(WIDTH, height, pixels), ascent * scale, (ascent - descent + gap) * scale, glyphs);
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
