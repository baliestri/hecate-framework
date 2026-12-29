// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using System.Runtime.InteropServices;

namespace Sylphie.Graphics;

/// <summary>Light that shines in every direction from a point, without shadows.</summary>
/// <param name="Position">Place in the world.</param>
/// <param name="Radius">Distance from which it lights nothing.</param>
/// <param name="Color">Linear color, which can go above one.</param>
[StructLayout(LayoutKind.Sequential)]
public readonly record struct PointLight(Vector3 Position, float Radius, Vector3 Color);
