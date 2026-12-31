// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Sylphie.Assets;

/// <summary>Content of a model file. Items refer to each other by their index in these lists.</summary>
/// <param name="Nodes">Hierarchy of the model.</param>
/// <param name="Meshes">Meshes that the nodes use.</param>
/// <param name="Animations">Animations of the nodes.</param>
public sealed record ModelData(
  IReadOnlyList<ModelNode> Nodes,
  IReadOnlyList<MeshData> Meshes,
  IReadOnlyList<AnimationData> Animations) {
  /// <summary>Images that the meshes use, once for each way of using them.</summary>
  public IReadOnlyList<ModelImage> Images { get; init; } = [];
}
