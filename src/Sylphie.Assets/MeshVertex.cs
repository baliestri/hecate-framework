// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using System.Runtime.InteropServices;

namespace Sylphie.Assets;

/// <summary>
///   Vertex shared by every model. Color is linear; its W component is the emission strength, or the foam of a liquid.
/// </summary>
/// <param name="Position">Position relative to the mesh.</param>
/// <param name="Normal">Unit vector that points out of the surface.</param>
/// <param name="Color">Linear color, with the emission, or the foam of a liquid, in W.</param>
[StructLayout(LayoutKind.Sequential)]
public readonly record struct MeshVertex(Vector3 Position, Vector3 Normal, Vector4 Color) {
  /// <summary>
  ///   Point of the image of the mesh, from (0, 0) at the top left to (1, 1) at the bottom right. The image repeats itself
  ///   outside of that.
  /// </summary>
  public Vector2 TextureCoordinate { get; init; }
}
