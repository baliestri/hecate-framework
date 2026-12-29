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
