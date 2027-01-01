// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Sylphie.Tests.Assets;

/// <summary>Colors for the three corners of some of the triangles of a <see cref="TestModel" />.</summary>
/// <param name="Format">The type and the kind of number, as in the file.</param>
/// <param name="Data">The colors, with the same number of bytes for each corner.</param>
/// <param name="Triangles">Which triangles have them.</param>
internal sealed record TestColors(string Format, byte[] Data, params int[] Triangles) {
  /// <summary>Gives the first triangle colors in floating point, with their alpha.</summary>
  public static TestColors Create(params float[] colors)
    => new("\"componentType\":5126,\"type\":\"VEC4\"", [.. colors.SelectMany(BitConverter.GetBytes)], 0);
}
