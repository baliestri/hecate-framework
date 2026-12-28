// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Sylphie.Assets;

/// <summary>Characters of a font drawn at one size into a single image, in white.</summary>
/// <param name="Image">Image with every character.</param>
/// <param name="Ascent">Distance from the top of a line to its baseline.</param>
/// <param name="LineHeight">Distance between two lines.</param>
/// <param name="Glyphs">Image of each character, by its Unicode code point.</param>
/// <remarks>The pixels from (0, 0) to (2, 2) are always solid, so that plain shapes can use the same image.</remarks>
public sealed record FontData(
  ImageData Image,
  float Ascent,
  float LineHeight,
  IReadOnlyDictionary<int, Glyph> Glyphs);
