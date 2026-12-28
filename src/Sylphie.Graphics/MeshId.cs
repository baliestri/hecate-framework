// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Sylphie.Graphics;

/// <summary>Identifies a mesh uploaded to a <c>SceneRenderer</c>.</summary>
/// <param name="Index">Number of the mesh, which no other one receives, even after it is removed.</param>
public readonly record struct MeshId(int Index);
