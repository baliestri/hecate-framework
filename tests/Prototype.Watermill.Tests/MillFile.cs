// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Sylphie.Assets;

namespace Prototype.Watermill.Tests;

/// <summary>The model of the showcase, which is read once.</summary>
internal static class MillFile {
  private readonly static byte[] _content = File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, Stage.FILE));

  public static string[] People { get; } = ["Miller", "Elder", "Traveler", "Boy"];

  public static ModelData Model { get; } = ModelLoader.Read(_content, Stage.FILE);

  public static MeshData[] Meshes { get; } = VertexColors.Apply(Model, _content);

  public static ModelNode GetNode(string name)
    => Model.Nodes.Single(node => string.Equals(node.Name, name, StringComparison.Ordinal));

  public static MeshData GetMesh(string name)
    => Meshes.Single(mesh => string.Equals(mesh.Name, name, StringComparison.Ordinal));
}
