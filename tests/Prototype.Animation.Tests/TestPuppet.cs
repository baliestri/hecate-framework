// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Sylphie.Assets;
using Sylphie.Graphics;

namespace Prototype.Animation.Tests;

/// <summary>The model of the showcase, without a renderer.</summary>
internal static class TestPuppet {
  public readonly static ModelData Data = ModelLoader.Load(Path.Combine(AppContext.BaseDirectory, "puppet.glb"));

  /// <summary>Its mesh identifiers are the positions in the file.</summary>
  public readonly static PuppetModel Model = new(Data, GetMeshes());

  public static MeshId[] GetMeshes()
    => [.. Enumerable.Range(0, Data.Meshes.Count).Select(index => new MeshId(index))];

  /// <summary>Returns the position of a node, which is also its joint.</summary>
  public static int GetJoint(string name)
    => Data.Nodes.Index().Single(node => string.Equals(node.Item.Name, name, StringComparison.Ordinal)).Index;
}
