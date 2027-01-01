// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using System.Runtime.InteropServices;

namespace Sylphie.Graphics;

/// <summary>
///   Air in one place of the world, which takes the same light as the <see cref="Air" /> of the frame and adds to it. It
///   gets weaker from its center to its edge, where there is nothing left.
/// </summary>
/// <param name="Position">Center, in the world.</param>
/// <param name="Radius">Meters from the center to the edge along each axis of the world.</param>
/// <param name="Color">Linear color, which is how much of each light it gives back. It can go above one.</param>
/// <param name="Density">How fast it covers what is behind, for each meter, at the center. Zero turns it off.</param>
[StructLayout(LayoutKind.Sequential)]
public readonly record struct AirPatch(Vector3 Position, Vector3 Radius, Vector3 Color, float Density) {
  internal bool IsEnabled => Density > 0;
}
