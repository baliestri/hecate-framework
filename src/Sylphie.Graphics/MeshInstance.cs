// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using System.Runtime.InteropServices;

namespace Sylphie.Graphics;

/// <summary>Per-instance vertex data: 80 bytes, in the order the shader declares.</summary>
[StructLayout(LayoutKind.Sequential)]
public readonly record struct MeshInstance(Matrix4x4 World, Vector4 Tint);
