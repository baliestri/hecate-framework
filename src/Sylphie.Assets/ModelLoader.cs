// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using SharpGLTF.Schema2;

namespace Sylphie.Assets;

public static class ModelLoader {
  public static ModelData Load(string path) {
    ArgumentException.ThrowIfNullOrWhiteSpace(path);
    try {
      var root = ModelRoot.Load(path);
      return new ModelData([.. root.LogicalNodes.Select(ReadNode)], [.. root.LogicalMeshes.Select(ReadMesh)]);
    }
    catch (Exception error) when (error is not OutOfMemoryException) {
      throw new AssetException($"Cannot load model '{path}': {error.Message}", error);
    }
  }

  private static ModelNode ReadNode(Node node)
    => new(
      node.Name ?? $"Node{node.LogicalIndex}", node.VisualParent?.LogicalIndex, node.LocalMatrix, node.WorldMatrix,
      node.Mesh?.LogicalIndex);

  private static MeshData ReadMesh(Mesh mesh) {
    var vertices = new List<MeshVertex>();
    var indices = new List<uint>();
    foreach (var primitive in mesh.Primitives) {
      var positions = primitive.GetVertexAccessor("POSITION")?.AsVector3Array()
                      ?? throw new InvalidDataException($"Mesh '{mesh.Name}' has no positions.");
      var normals = primitive.GetVertexAccessor("NORMAL")?.AsVector3Array()
                    ?? throw new InvalidDataException($"Mesh '{mesh.Name}' has no normals.");
      var color = ReadColor(primitive.Material);
      var offset = (uint)vertices.Count;
      for (var index = 0; index < positions.Count; index++)
        vertices.Add(new MeshVertex(positions[index], normals[index], color));

      foreach (var (first, second, third) in primitive.GetTriangleIndices()) {
        indices.Add(offset + (uint)first);
        indices.Add(offset + (uint)second);
        indices.Add(offset + (uint)third);
      }
    }

    return new MeshData(mesh.Name ?? $"Mesh{mesh.LogicalIndex}", [.. vertices], [.. indices]);
  }

  private static Vector4 ReadColor(Material? material) {
    if (material is null) { return new Vector4(1, 1, 1, 0); }

    var color = material.FindChannel("BaseColor")?.Color ?? Vector4.One;
    var emission = 0f;
    if (material.FindChannel("Emissive") is { } channel) {
      var tint = channel.Color;
      emission = MathF.Max(tint.X, MathF.Max(tint.Y, tint.Z)) > 0 ? channel.GetFactor("EmissiveStrength") : 0;
    }

    return color with { W = emission };
  }
}
