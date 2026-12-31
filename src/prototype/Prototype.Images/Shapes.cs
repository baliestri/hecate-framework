// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Sylphie.Assets;

namespace Prototype.Images;

/// <summary>Builds the meshes around the images in code, so that the showcase needs no model file.</summary>
public static class Shapes {
  private readonly static (Vector3 Normal, Vector3 Right, Vector3 Up)[] _faces = [
    (Vector3.UnitX, Vector3.UnitY, Vector3.UnitZ), (-Vector3.UnitX, Vector3.UnitZ, Vector3.UnitY),
    (Vector3.UnitY, Vector3.UnitZ, Vector3.UnitX), (-Vector3.UnitY, Vector3.UnitX, Vector3.UnitZ),
    (Vector3.UnitZ, Vector3.UnitX, Vector3.UnitY), (-Vector3.UnitZ, Vector3.UnitY, Vector3.UnitX)
  ];

  /// <summary>
  ///   Returns the meshes to send to the renderer: a box and one that glows. Both are white, have sides of one meter, and
  ///   stand on the ground.
  /// </summary>
  public static MeshData[] CreateAll()
    => [CreateBox("Box", 0), CreateBox("Bulb", 1)];

  /// <summary>
  ///   Returns a floor of 16 by 16 meters for <see cref="Picture.Tiles" />. It is one rectangle, and the image repeats on
  ///   it, with 12 pixels in each meter.
  /// </summary>
  public static MeshData CreateFloor() {
    const float HALF = 8;
    const float REPETITIONS = 12;
    return new MeshData("Floor",
      [Create(-1, 1), Create(1, 1), Create(1, -1), Create(-1, -1)], [0, 1, 2, 0, 2, 3]);

    static MeshVertex Create(int x, int z) {
      return new MeshVertex(new Vector3(x, 0, z) * HALF, Vector3.UnitY, new Vector4(1, 1, 1, 0)) {
        TextureCoordinate = new Vector2(x + 1, z + 1) / 2 * REPETITIONS
      };
    }
  }

  private static MeshData CreateBox(string name, float emission) {
    var vertices = new List<MeshVertex>();
    var indices = new List<uint>();
    foreach (var (normal, right, up) in _faces) {
      var middle = new Vector3(0, 0.5f, 0) + normal / 2;
      var first = (uint)vertices.Count;
      foreach (var corner in new[] { -right - up, right - up, right + up, up - right })
        vertices.Add(new MeshVertex(middle + corner / 2, normal, new Vector4(1, 1, 1, emission)));

      indices.AddRange([first, first + 1, first + 2, first, first + 2, first + 3]);
    }

    return new MeshData(name, [.. vertices], [.. indices]);
  }
}
