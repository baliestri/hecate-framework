// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Sylphie.Assets;

/// <summary>Characters of a font drawn at one size into a single image, with one byte of coverage per pixel.</summary>
/// <remarks>The pixels from (0, 0) to (2, 2) are always solid, so that plain shapes can use the same image.</remarks>
public sealed record FontData(
  int Width,
  int Height,
  byte[] Pixels,
  float Ascent,
  float LineHeight,
  IReadOnlyDictionary<int, Glyph> Glyphs);
