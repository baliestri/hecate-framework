// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Sylphie.Assets;

namespace Prototype.Particles;

/// <summary>Builds the meshes around the particles in code, so that the showcase needs no model file.</summary>
/// <remarks>Both are white and one meter wide. The instance gives them a size, a place, and a color.</remarks>
public static class Shapes {
  private readonly static Vector4 _white = new(1, 1, 1, 0);

  private readonly static (Vector3 Normal, Vector3 Right, Vector3 Up)[] _faces = [
    (Vector3.UnitX, Vector3.UnitY, Vector3.UnitZ), (-Vector3.UnitX, Vector3.UnitZ, Vector3.UnitY),
    (Vector3.UnitY, Vector3.UnitZ, Vector3.UnitX), (-Vector3.UnitY, Vector3.UnitX, Vector3.UnitZ),
    (Vector3.UnitZ, Vector3.UnitX, Vector3.UnitY), (-Vector3.UnitZ, Vector3.UnitY, Vector3.UnitX)
  ];

  /// <summary>Returns the meshes to send to the renderer: a box, and a stone.</summary>
  public static MeshData[] CreateAll()
    => [CreateBox(), CreateStone()];

  /// <summary>Creates a cube that stands on the ground.</summary>
  private static MeshData CreateBox() {
    var vertices = new List<MeshVertex>();
    var indices = new List<uint>();
    foreach (var (normal, right, up) in _faces) {
      var middle = new Vector3(0, 0.5f, 0) + normal / 2;
      AddFace(vertices, indices, middle - (right + up) / 2, middle + (right - up) / 2, middle + (right + up) / 2,
        middle - (right - up) / 2);
    }

    return new MeshData("Box", [.. vertices], [.. indices]);
  }

  /// <summary>Creates a ball around the origin with few flat faces.</summary>
  private static MeshData CreateStone() {
    const int RINGS = 5;
    const int SEGMENTS = 7;
    var vertices = new List<MeshVertex>();
    var indices = new List<uint>();
    for (var ring = 0; ring < RINGS; ring++)
      for (var segment = 0; segment < SEGMENTS; segment++)
        AddFace(vertices, indices, GetPoint(ring, segment), GetPoint(ring, segment + 1),
          GetPoint(ring + 1, segment + 1),
          GetPoint(ring + 1, segment));

    return new MeshData("Stone", [.. vertices], [.. indices]);

    static Vector3 GetPoint(int ring, int segment) {
      var (reach, height) = MathF.SinCos(MathF.PI * ring / RINGS);
      var (sine, cosine) = MathF.SinCos(MathF.Tau * (segment % SEGMENTS) / SEGMENTS);
      return new Vector3(reach * cosine, height, reach * sine) / 2;
    }
  }

  /// <summary>Adds a flat face, whose corners go counterclockwise when seen from the front.</summary>
  private static void AddFace(List<MeshVertex> vertices, List<uint> indices, params ReadOnlySpan<Vector3> corners) {
    var first = (uint)vertices.Count;
    // The diagonals, because at the ends of a ball two corners are the same point.
    var normal = Vector3.Normalize(Vector3.Cross(corners[2] - corners[0], corners[3] - corners[1]));
    foreach (var corner in corners) vertices.Add(new MeshVertex(corner, normal, _white));

    indices.AddRange([first, first + 1, first + 2, first, first + 2, first + 3]);
  }
}
