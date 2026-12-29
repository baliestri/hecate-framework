// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Sylphie.Assets;

namespace Prototype.Particles;

/// <summary>Builds the meshes around the particles in code, so that the showcase needs no model file.</summary>
/// <remarks>All of them are white and one meter wide. The instance gives them a size, a place, and a color.</remarks>
public static class Shapes {
  private readonly static (Vector3 Normal, Vector3 Right, Vector3 Up)[] _faces = [
    (Vector3.UnitX, Vector3.UnitY, Vector3.UnitZ), (-Vector3.UnitX, Vector3.UnitZ, Vector3.UnitY),
    (Vector3.UnitY, Vector3.UnitZ, Vector3.UnitX), (-Vector3.UnitY, Vector3.UnitX, Vector3.UnitZ),
    (Vector3.UnitZ, Vector3.UnitX, Vector3.UnitY), (-Vector3.UnitZ, Vector3.UnitY, Vector3.UnitX)
  ];

  /// <summary>Returns the meshes to send to the renderer: a box, a stone, and a circle.</summary>
  public static MeshData[] CreateAll()
    => [CreateBox(), CreateStone(), CreateCircle()];

  /// <summary>Creates a cube that stands on the ground.</summary>
  private static MeshData CreateBox() {
    var vertices = new List<MeshVertex>();
    var indices = new List<uint>();
    foreach (var (normal, right, up) in _faces) {
      var middle = new Vector3(0, 0.5f, 0) + normal / 2;
      AddFace(vertices, indices, 0, middle - (right + up) / 2, middle + (right - up) / 2, middle + (right + up) / 2,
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
        AddFace(vertices, indices, 0, GetPoint(ring, segment), GetPoint(ring, segment + 1),
          GetPoint(ring + 1, segment + 1),
          GetPoint(ring + 1, segment));

    return new MeshData("Stone", [.. vertices], [.. indices]);

    static Vector3 GetPoint(int ring, int segment) {
      var (reach, height) = MathF.SinCos(MathF.PI * ring / RINGS);
      var (sine, cosine) = MathF.SinCos(MathF.Tau * (segment % SEGMENTS) / SEGMENTS);
      return new Vector3(reach * cosine, height, reach * sine) / 2;
    }
  }

  /// <summary>Creates the lines of a magic circle, which lie flat, look up, and glow.</summary>
  private static MeshData CreateCircle() {
    var vertices = new List<MeshVertex>();
    var indices = new List<uint>();
    foreach (var (inner, outer) in new[] { (0.488f, 0.5f), (0.4f, 0.407f), (0.3f, 0.31f) })
      AddArc(inner, outer, 0, MathF.Tau, 96);

    // Marks between the two rings of the outside, long and short in turns.
    for (var mark = 0; mark < 24; mark++) {
      var angle = MathF.Tau * mark / 24;
      if (mark % 2 == 0) { AddArc(0.425f, 0.47f, angle - 0.05f, angle + 0.05f, 2); }
      else { AddArc(0.44f, 0.455f, angle - 0.015f, angle + 0.015f, 1); }
    }

    // Two triangles, whose corners touch the ring in the middle.
    for (var corner = 0; corner < 6; corner++) {
      var from = GetPoint(0.4f, MathF.Tau * corner / 6);
      var to = GetPoint(0.4f, MathF.Tau * (corner + 2) / 6);
      var side = Vector3.Normalize(Vector3.Cross(Vector3.UnitY, to - from)) * 0.004f;
      AddFace(vertices, indices, 1, from + side, from - side, to - side, to + side);
    }

    return new MeshData("Circle", [.. vertices], [.. indices]);

    void AddArc(float inner, float outer, float from, float to, int parts) {
      for (var part = 0; part < parts; part++) {
        var (start, end) = (float.Lerp(from, to, (float)part / parts), float.Lerp(from, to, (part + 1f) / parts));
        AddFace(vertices, indices, 1, GetPoint(inner, start), GetPoint(inner, end), GetPoint(outer, end),
          GetPoint(outer, start));
      }
    }

    static Vector3 GetPoint(float radius, float angle) {
      var (sine, cosine) = MathF.SinCos(angle);
      return new Vector3(cosine, 0, sine) * radius;
    }
  }

  /// <summary>Adds a flat face, whose corners go counterclockwise when seen from the front.</summary>
  private static void AddFace(List<MeshVertex> vertices, List<uint> indices, float emission,
    params ReadOnlySpan<Vector3> corners) {
    var first = (uint)vertices.Count;
    // The diagonals, because at the ends of a ball two corners are the same point.
    var normal = Vector3.Normalize(Vector3.Cross(corners[2] - corners[0], corners[3] - corners[1]));
    foreach (var corner in corners) vertices.Add(new MeshVertex(corner, normal, new Vector4(1, 1, 1, emission)));

    indices.AddRange([first, first + 1, first + 2, first, first + 2, first + 3]);
  }
}
