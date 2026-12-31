// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Sylphie.Assets;

namespace Prototype.Effects;

/// <summary>Builds the meshes of the showcase in code, so that it needs no model file.</summary>
/// <remarks>Every shape is white and one meter wide. The instance gives it a size, a place, and a color.</remarks>
public static class Shapes {
  private readonly static (Vector3 Normal, Vector3 Right, Vector3 Up)[] _faces = [
    (Vector3.UnitX, Vector3.UnitY, Vector3.UnitZ), (-Vector3.UnitX, Vector3.UnitZ, Vector3.UnitY),
    (Vector3.UnitY, Vector3.UnitZ, Vector3.UnitX), (-Vector3.UnitY, Vector3.UnitX, Vector3.UnitZ),
    (Vector3.UnitZ, Vector3.UnitX, Vector3.UnitY), (-Vector3.UnitZ, Vector3.UnitY, Vector3.UnitX)
  ];

  /// <summary>Returns the meshes to send to the renderer: a box that stands on the ground, a ball, and one that glows.</summary>
  public static MeshData[] CreateAll()
    => [CreateBox(), CreateBall("Ball", 0), CreateBall("Lamp", 1)];

  private static MeshData CreateBox() {
    var vertices = new List<MeshVertex>();
    var indices = new List<uint>();
    foreach (var (normal, right, up) in _faces) {
      var middle = new Vector3(0, 0.5f, 0) + normal / 2;
      var first = (uint)vertices.Count;
      foreach (var corner in new[] { -right - up, right - up, right + up, up - right })
        vertices.Add(new MeshVertex(middle + corner / 2, normal, new Vector4(1, 1, 1, 0)));

      indices.AddRange([first, first + 1, first + 2, first, first + 2, first + 3]);
    }

    return new MeshData("Box", [.. vertices], [.. indices]);
  }

  private static MeshData CreateBall(string name, float emission) {
    const int RINGS = 24;
    const int SEGMENTS = 48;
    var vertices = new List<MeshVertex>();
    var indices = new List<uint>();
    for (var ring = 0; ring <= RINGS; ring++) {
      var (reach, level) = MathF.SinCos(MathF.PI * ring / RINGS);
      for (var segment = 0; segment < SEGMENTS; segment++) {
        var (sine, cosine) = MathF.SinCos(MathF.Tau * segment / SEGMENTS);
        var outward = new Vector3(reach * cosine, level, reach * sine);
        vertices.Add(new MeshVertex(outward / 2, outward, new Vector4(1, 1, 1, emission)));
      }
    }

    for (var ring = 0; ring < RINGS; ring++) {
      for (var segment = 0; segment < SEGMENTS; segment++) {
        var here = (uint)(ring * SEGMENTS + segment);
        var next = (uint)(ring * SEGMENTS + (segment + 1) % SEGMENTS);
        // The first and the last ring are single points, where a square has only one triangle.
        if (ring > 0) { indices.AddRange([here, next, here + SEGMENTS]); }

        if (ring < RINGS - 1) { indices.AddRange([next, next + SEGMENTS, here + SEGMENTS]); }
      }
    }

    return new MeshData(name, [.. vertices], [.. indices]);
  }
}
