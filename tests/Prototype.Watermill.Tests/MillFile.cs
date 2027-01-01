// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Sylphie.Assets;

namespace Prototype.Watermill.Tests;

/// <summary>The model of the showcase, which is read once.</summary>
internal static class MillFile {
  public static string[] People { get; } = ["Miller", "Elder", "Traveler", "Boy"];

  public static ModelData Model { get; } = ModelLoader.Load(Path.Combine(AppContext.BaseDirectory, Stage.FILE));

  public static ModelNode GetNode(string name)
    => Model.Nodes.Single(node => string.Equals(node.Name, name, StringComparison.Ordinal));

  public static MeshData GetMesh(string name)
    => Model.Meshes.Single(mesh => string.Equals(mesh.Name, name, StringComparison.Ordinal));
}
