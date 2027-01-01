// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Sylphie.Assets;

namespace Prototype.Liquids;

/// <summary>Meshes of the water.</summary>
/// <param name="Slope">From the start to the edge of the fall.</param>
/// <param name="Fall">From there to the pool.</param>
/// <param name="Pool">The pool, and what runs from it.</param>
public sealed record RiverParts(MeshData Slope, MeshData Fall, MeshData Pool);
