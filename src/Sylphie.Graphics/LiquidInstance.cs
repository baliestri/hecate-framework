// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using System.Runtime.InteropServices;

namespace Sylphie.Graphics;

/// <summary>A liquid of a frame.</summary>
/// <param name="Mesh">Surface of the liquid.</param>
/// <param name="World">Matrix that takes points from the mesh to the world.</param>
/// <param name="Liquid">How it looks.</param>
[StructLayout(LayoutKind.Auto)]
internal readonly record struct LiquidInstance(MeshId Mesh, Matrix4x4 World, Liquid Liquid);
