// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using System.Runtime.InteropServices;

namespace Sylphie.Graphics;

/// <summary>Per-instance vertex data: 80 bytes, in the order the shader declares.</summary>
/// <param name="World">Matrix that takes points from the mesh to the world.</param>
/// <param name="Tint">Linear color that multiplies the ones of the mesh, with the opacity in W.</param>
[StructLayout(LayoutKind.Sequential)]
public readonly record struct MeshInstance(Matrix4x4 World, Vector4 Tint);
