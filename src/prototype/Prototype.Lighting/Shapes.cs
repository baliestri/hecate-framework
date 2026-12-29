// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Sylphie.Assets;

namespace Prototype.Lighting;

/// <summary>Builds the meshes of the showcase in code, so that it needs no model file.</summary>
/// <remarks>Every shape is white and one meter wide. The instance gives it a size, a place, and a color.</remarks>
public static class Shapes {
  private readonly static (Vector3 Normal, Vector3 Right, Vector3 Up)[] _faces = [
    (Vector3.UnitX, Vector3.UnitY, Vector3.UnitZ), (-Vector3.UnitX, Vector3.UnitZ, Vector3.UnitY),
    (Vector3.UnitY, Vector3.UnitZ, Vector3.UnitX), (-Vector3.UnitY, Vector3.UnitX, Vector3.UnitZ),
    (Vector3.UnitZ, Vector3.UnitX, Vector3.UnitY), (-Vector3.UnitZ, Vector3.UnitY, Vector3.UnitX)
  ];

  /// <summary>Creates a cube that stands on the ground, with flat faces.</summary>
  public static MeshData CreateBox(string name) {
    var color = new Vector4(1, 1, 1, 0);
    var center = new Vector3(0, 0.5f, 0);
    var vertices = new List<MeshVertex>();
    var indices = new List<uint>();
    foreach (var (normal, right, up) in _faces) {
      var first = (uint)vertices.Count;
      var middle = center + normal * 0.5f;
      vertices.Add(new MeshVertex(middle - right * 0.5f - up * 0.5f, normal, color));
      vertices.Add(new MeshVertex(middle + right * 0.5f - up * 0.5f, normal, color));
      vertices.Add(new MeshVertex(middle + right * 0.5f + up * 0.5f, normal, color));
      vertices.Add(new MeshVertex(middle - right * 0.5f + up * 0.5f, normal, color));
      indices.AddRange([first, first + 1, first + 2, first, first + 2, first + 3]);
    }

    return new MeshData(name, [.. vertices], [.. indices]);
  }

  /// <summary>Creates a cylinder that stands on the ground, round on the side and flat on both ends.</summary>
  public static MeshData CreateColumn(string name, int sides) {
    ArgumentOutOfRangeException.ThrowIfLessThan(sides, 3);
    var color = new Vector4(1, 1, 1, 0);
    var vertices = new List<MeshVertex>();
    var indices = new List<uint>();
    for (var side = 0; side < sides; side++) {
      var (sine, cosine) = MathF.SinCos(MathF.Tau * side / sides);
      var outward = new Vector3(cosine, 0, sine);
      vertices.Add(new MeshVertex(outward * 0.5f, outward, color));
      vertices.Add(new MeshVertex(outward * 0.5f + Vector3.UnitY, outward, color));
      vertices.Add(new MeshVertex(outward * 0.5f + Vector3.UnitY, Vector3.UnitY, color));
      vertices.Add(new MeshVertex(outward * 0.5f, -Vector3.UnitY, color));
    }

    var top = (uint)vertices.Count;
    vertices.Add(new MeshVertex(Vector3.UnitY, Vector3.UnitY, color));
    vertices.Add(new MeshVertex(Vector3.Zero, -Vector3.UnitY, color));
    for (var side = 0; side < sides; side++) {
      var here = (uint)side * 4;
      var next = (uint)((side + 1) % sides) * 4;
      indices.AddRange([here, here + 1, next + 1, here, next + 1, next]);
      indices.AddRange([top, next + 2, here + 2]);
      indices.AddRange([top + 1, here + 3, next + 3]);
    }

    return new MeshData(name, [.. vertices], [.. indices]);
  }

  /// <summary>Creates a ring that lies on the ground, as thick as the hole is wide.</summary>
  public static MeshData CreateRing(string name, int segments, int sides) {
    const float TUBE = 1 / 6f;
    ArgumentOutOfRangeException.ThrowIfLessThan(segments, 3);
    ArgumentOutOfRangeException.ThrowIfLessThan(sides, 3);
    var color = new Vector4(1, 1, 1, 0);
    var vertices = new List<MeshVertex>();
    var indices = new List<uint>();
    for (var segment = 0; segment < segments; segment++) {
      var (sine, cosine) = MathF.SinCos(MathF.Tau * segment / segments);
      var outward = new Vector3(cosine, 0, sine);
      for (var side = 0; side < sides; side++) {
        var (height, reach) = MathF.SinCos(MathF.Tau * side / sides);
        var normal = outward * reach + Vector3.UnitY * height;
        vertices.Add(new MeshVertex(outward * (0.5f - TUBE) + Vector3.UnitY * TUBE + normal * TUBE, normal, color));
        var here = (uint)(segment * sides + side);
        var above = (uint)(segment * sides + (side + 1) % sides);
        var next = (uint)((segment + 1) % segments * sides + side);
        var nextAbove = (uint)((segment + 1) % segments * sides + (side + 1) % sides);
        indices.AddRange([here, above, nextAbove, here, nextAbove, next]);
      }
    }

    return new MeshData(name, [.. vertices], [.. indices]);
  }

  /// <summary>Creates a sphere around the origin, which glows when the emission is above zero.</summary>
  public static MeshData CreateBall(string name, int rings, int segments, float emission) {
    ArgumentOutOfRangeException.ThrowIfLessThan(rings, 2);
    ArgumentOutOfRangeException.ThrowIfLessThan(segments, 3);
    var color = new Vector4(1, 1, 1, emission);
    var vertices = new List<MeshVertex>();
    var indices = new List<uint>();
    for (var ring = 0; ring <= rings; ring++) {
      var (height, level) = MathF.SinCos(MathF.PI * ring / rings);
      for (var segment = 0; segment < segments; segment++) {
        var (sine, cosine) = MathF.SinCos(MathF.Tau * segment / segments);
        var outward = new Vector3(height * cosine, level, height * sine);
        vertices.Add(new MeshVertex(outward * 0.5f, outward, color));
      }
    }

    for (var ring = 0; ring < rings; ring++) {
      for (var segment = 0; segment < segments; segment++) {
        var here = (uint)(ring * segments + segment);
        var next = (uint)(ring * segments + (segment + 1) % segments);
        var below = here + (uint)segments;
        var belowNext = next + (uint)segments;
        // The first and the last ring are single points, where a square has only one triangle.
        if (ring > 0) { indices.AddRange([here, next, below]); }

        if (ring < rings - 1) { indices.AddRange([next, belowNext, below]); }
      }
    }

    return new MeshData(name, [.. vertices], [.. indices]);
  }
}
