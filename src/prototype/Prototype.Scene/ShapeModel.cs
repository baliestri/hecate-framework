// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Roxy.Entities;
using Sylphie.Assets;
using Sylphie.Engine;
using Sylphie.Graphics;

namespace Prototype.Scene;

/// <summary>The shapes of a scene, with their meshes already in the renderer.</summary>
public sealed class ShapeModel {
  /// <summary>Name of the shape that <see cref="BlockField" /> copies.</summary>
  public const string BLOCK = "Block";

  /// <summary>Name of the frame that goes around a block.</summary>
  public const string MARKER = "Marker";

  private readonly (ModelNode Node, MeshId Mesh)[] _shapes;

  /// <summary>Joins the nodes of the files to their meshes.</summary>
  /// <param name="files">Content of the files.</param>
  /// <param name="meshes">Identifiers of all their meshes, in the same order.</param>
  public ShapeModel(IReadOnlyList<ModelData> files, IReadOnlyList<MeshId> meshes) {
    ArgumentNullException.ThrowIfNull(files);
    ArgumentNullException.ThrowIfNull(meshes);
    var shapes = new List<(ModelNode, MeshId)>();
    var first = 0;
    foreach (var file in files) {
      foreach (var node in file.Nodes)
        if (node.Mesh is { } mesh) { shapes.Add((node, meshes[first + mesh])); }

      first += file.Meshes.Count;
    }

    _shapes = [.. shapes];
  }

  /// <summary>Creates one entity for each shape that stays where its file puts it, and returns them by name.</summary>
  /// <remarks>World matrices already include the parents, because entities have no hierarchy.</remarks>
  public IReadOnlyDictionary<string, Entity> Place(World world) {
    ArgumentNullException.ThrowIfNull(world);
    var entities = new Dictionary<string, Entity>(StringComparer.Ordinal);
    foreach (var (node, mesh) in _shapes) {
      if (node.Name is BLOCK or MARKER) { continue; }

      var entity = world.Create();
      world.Add(entity, new Transform { World = node.World });
      world.Add(entity, new MeshRenderer { Mesh = mesh, Tint = Vector4.One });
      entities.Add(node.Name, entity);
    }

    return entities;
  }

  /// <summary>Returns the mesh of a shape.</summary>
  /// <exception cref="AssetException">No file has a shape with this name.</exception>
  public MeshId GetMesh(string name) {
    foreach (var (node, mesh) in _shapes)
      if (string.Equals(node.Name, name, StringComparison.Ordinal)) { return mesh; }

    throw new AssetException($"The files have no shape called '{name}'.");
  }
}
