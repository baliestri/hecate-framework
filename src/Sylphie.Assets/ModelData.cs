// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Sylphie.Assets;

public sealed record ModelData(
  IReadOnlyList<ModelNode> Nodes,
  IReadOnlyList<MeshData> Meshes,
  IReadOnlyList<AnimationData> Animations);
