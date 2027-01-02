// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using System.Runtime.InteropServices;

namespace Hecate.Particles;

/// <summary>What a particle looks like at a moment.</summary>
/// <param name="Position">Place of its center in the world.</param>
/// <param name="Size">Width and height in meters.</param>
/// <param name="Rotation">Radians that it is turned on the screen, counterclockwise.</param>
/// <param name="Color">Linear color, with the opacity in W.</param>
/// <param name="Emission">Light of its own.</param>
[StructLayout(LayoutKind.Auto)]
public readonly record struct Particle(
  Vector3 Position,
  Vector2 Size,
  float Rotation,
  Vector4 Color,
  float Emission
);
