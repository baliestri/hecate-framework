// Copyright (c) Bruno Sales <me@baliestri.dev>. All rights reserved.
// See the LICENSE file in the repository root for full license text.

namespace Sylphie.Graphics;

/// <summary>Identifies a mesh uploaded to a <c>SceneRenderer</c>.</summary>
/// <param name="Index">Order in which the mesh was added.</param>
public readonly record struct MeshId(int Index);
