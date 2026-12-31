// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Sylphie.Assets;

/// <summary>Triangles of a mesh.</summary>
/// <param name="Name">Name in the file.</param>
/// <param name="Vertices">Vertices, which triangles can share.</param>
/// <param name="Indices">Three vertices per triangle, counterclockwise when seen from the front.</param>
public sealed record MeshData(string Name, MeshVertex[] Vertices, uint[] Indices) {
  /// <summary>Place of its image in <see cref="ModelData.Images" />, or null without one.</summary>
  public int? Image { get; init; }

  /// <summary>
  ///   Least alpha of the image that appears, or null without a mask, which ignores the alpha. With 0 everything appears,
  ///   and above 1 nothing does.
  /// </summary>
  public float? AlphaCutoff { get; init; }
}
