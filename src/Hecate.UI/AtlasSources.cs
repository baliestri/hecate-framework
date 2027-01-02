// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Drawing;
using System.Numerics;
using Hecate.Assets;

namespace Hecate.UI;

/// <summary>Gets what an atlas draws, from a game or from the disk, and checks it.</summary>
/// <remarks>Without the check, wrong content would only fail far from its cause, or show something else.</remarks>
internal sealed class AtlasSources(
  Func<FontFace, float, FontData>? getFont,
  Func<ImageFile, ImageData>? getImage
) {
  private const int UNKNOWN = '?';

  /// <summary>Pixels at each side of the white corner of a font, which everything without an image is drawn with.</summary>
  private const int SOLID_SIZE = 3;

  /// <summary>Returns the characters of each font, in the same order.</summary>
  /// <param name="faces">Fonts to get, each one once.</param>
  /// <param name="scale">Pixels of the window for each one of the interface.</param>
  /// <exception cref="AssetException">A font cannot be loaded, or cannot be used.</exception>
  internal FontData[] GetFonts(IReadOnlyList<FontFace> faces, float scale) {
    // Every size is known to be right before the first one is asked for.
    foreach (var face in faces)
      if (face.Size * scale is not (> 0 and < float.PositiveInfinity)) {
        throw new AssetException($"The font '{face.Path}' cannot be drawn with the size {face.Size}.");
      }

    // The sizes of a font come from the same file.
    var files = new Dictionary<string, byte[]>(StringComparer.Ordinal);
    return [.. faces.Select(face => GetFont(face, face.Size * scale, files))];
  }

  /// <exception cref="AssetException">The image cannot be loaded, or cannot be used.</exception>
  internal ImageData GetImage(ImageFile file) {
    var image = Load("image", file.Path, () => getImage?.Invoke(file) ?? (getImage is null
      ? ImageLoader.Load(GetPath(file.Path))
      : throw new InvalidDataException("There is no such image.")));
    return FindProblem(image) is { } problem
      ? throw new AssetException($"The image '{file.Path}' cannot be used: {problem}.")
      : image;
  }

  private FontData GetFont(FontFace face, float size, Dictionary<string, byte[]> files) {
    var font = Load("font", face.Path, () => getFont is null
      ? ReadFont()
      : getFont(face, size) ?? throw new InvalidDataException("There is no such font."));
    return FindProblem(font, size, face.Reach > 0) is { } problem
      ? throw new AssetException($"The font '{face.Path}' of size {face.Size} cannot be used: {problem}.")
      : font;

    FontData ReadFont() {
      var path = GetPath(face.Path);
      if (!files.TryGetValue(path, out var file)) { files.Add(path, file = File.ReadAllBytes(path)); }

      return FontLoader.Read(file, path, size);
    }
  }

  private static T Load<T>(string kind, string name, Func<T> load) {
    try { return load(); }
    catch (Exception error) when (error is not (AssetException or OutOfMemoryException)) {
      throw new AssetException($"Cannot load {kind} '{name}': {error.Message}", error);
    }
  }

  private static string? FindProblem(FontData font, float size, bool hasReach) {
    if (FindProblem(font.Image) is { } problem) { return problem; }

    if (font.Size is not (> 0 and < float.PositiveInfinity) ||
        size / font.Size is not (> 0 and < float.PositiveInfinity)) {
      return $"it says that it was drawn for the size {font.Size}";
    }

    if (font.LineHeight is not (> 0 and < float.PositiveInfinity)) { return $"its line height is {font.LineHeight}"; }

    if (!float.IsFinite(font.Ascent)) { return $"its ascent is {font.Ascent}"; }

    if (font is { Glyphs: null }) { return "it has no characters"; }

    foreach (var (character, glyph) in font.Glyphs)
      if (!IsInside(glyph.Source, font.Image) ||
          !IsFinite(glyph.Offset) ||
          !float.IsFinite(glyph.Advance)) {
        return $"the place or the size of the character U+{character:X4} is wrong";
      }

    if (!font.Glyphs.TryGetValue(UNKNOWN, out var unknown)) {
      return "it needs a question mark, for the characters that it does not have";
    }

    if (hasReach && unknown.Source is not { Width: > 0, Height: > 0 }) {
      return "its question mark needs something to draw, because of the reach";
    }

    return IsSolid(font.Image)
      ? null
      : $"the first {SOLID_SIZE} × {SOLID_SIZE} pixels of its image must be white and opaque";
  }

  private static string? FindProblem(ImageData? image)
    => image switch {
      null => "it has no image",
      { Pixels: null } => "its image has no pixels",
      { Width: <= 0 } or { Height: <= 0 } => $"its image has {image.Width} × {image.Height} pixels",
      // A large image has more bytes than an integer counts.
      var _ when image.Pixels.Length % 4 != 0 || image.Pixels.Length / 4 != (long)image.Width * image.Height =>
        $"its image has {image.Pixels.Length} bytes, and {image.Width} × {image.Height} pixels need 4 each",
      var _ => null
    };

  private static bool IsInside(RectangleF area, ImageData image)
    => float.IsInteger(area.X) && float.IsInteger(area.Y) && float.IsInteger(area.Width) &&
       float.IsInteger(area.Height) && area is { X: >= 0, Y: >= 0, Width: >= 0, Height: >= 0 } &&
       (double)area.X + area.Width <= image.Width && (double)area.Y + area.Height <= image.Height;

  private static bool IsFinite(Vector2 value)
    => float.IsFinite(value.X) && float.IsFinite(value.Y);

  private static bool IsSolid(ImageData image) {
    if (image.Width < SOLID_SIZE ||
        image.Height < SOLID_SIZE) { return false; }

    for (var row = 0; row < SOLID_SIZE; row++)
      if (image.Pixels.AsSpan(row * image.Width * 4, SOLID_SIZE * 4).ContainsAnyExcept(byte.MaxValue)) { return false; }

    return true;
  }

  private static string GetPath(string path)
    => Path.Combine(AppContext.BaseDirectory, path);
}
