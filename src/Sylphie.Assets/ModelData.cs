// Copyright (c) Bruno Sales <me@baliestri.dev>. All rights reserved.
// See the LICENSE file in the repository root for full license text.

namespace Sylphie.Assets;

public sealed record ModelData(
  IReadOnlyList<ModelNode> Nodes,
  IReadOnlyList<MeshData> Meshes,
  IReadOnlyList<AnimationData> Animations);
