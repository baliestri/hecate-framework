// Copyright (c) Bruno Sales <me@baliestri.dev>. All rights reserved.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Roxy.Entities;
using Sylphie.Assets;
using Sylphie.Engine;
using Sylphie.Graphics;

namespace Prototype.Scene;

/// <summary>The model file of the showcase, with its meshes already in the renderer.</summary>
/// <param name="data">Content of the file.</param>
/// <param name="meshes">Identifiers of its meshes, in the same order.</param>
public sealed class ShapeModel(ModelData data, IReadOnlyList<MeshId> meshes) {
  /// <summary>Name of the shape that <see cref="BlockField" /> copies.</summary>
  public const string BLOCK = "Block";

  /// <summary>Name of the frame that goes around a block.</summary>
  public const string MARKER = "Marker";

  /// <summary>Creates one entity for each node that stays where the file puts it, and returns them by name.</summary>
  /// <remarks>World matrices already include the parents, because entities have no hierarchy.</remarks>
  public IReadOnlyDictionary<string, Entity> Place(World world) {
    ArgumentNullException.ThrowIfNull(world);
    var entities = new Dictionary<string, Entity>(StringComparer.Ordinal);
    foreach (var node in data.Nodes) {
      if (node.Mesh is not { } mesh ||
          node.Name is BLOCK or MARKER) { continue; }

      var entity = world.Create();
      world.Add(entity, new Transform { World = node.World });
      world.Add(entity, new MeshRenderer { Mesh = meshes[mesh], Tint = Vector4.One });
      entities.Add(node.Name, entity);
    }

    return entities;
  }

  /// <summary>Returns the mesh of a node.</summary>
  /// <exception cref="AssetException">The file has no node with this name and a mesh.</exception>
  public MeshId GetMesh(string name)
    => data.Nodes.FirstOrDefault(node => string.Equals(node.Name, name, StringComparison.Ordinal))?.Mesh is { } mesh
      ? meshes[mesh]
      : throw new AssetException($"The model has no shape called '{name}'.");
}
