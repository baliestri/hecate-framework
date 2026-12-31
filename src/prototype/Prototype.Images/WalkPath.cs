// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using System.Runtime.InteropServices;

namespace Prototype.Images;

/// <summary>Rectangle on the ground, around the origin, that someone walks along.</summary>
/// <param name="Width">Meters along X.</param>
/// <param name="Depth">Meters along Z.</param>
[StructLayout(LayoutKind.Auto)]
public readonly record struct WalkPath(float Width, float Depth) {
  /// <summary>Meters of a whole turn.</summary>
  public float Length => 2 * (Width + Depth);

  /// <summary>Returns the place and the direction after some meters, from the corner with the least X and Z.</summary>
  public (Vector3 Place, Vector3 Direction) Follow(float meters) {
    var corner = new Vector3(-Width / 2, 0, -Depth / 2);
    var rest = meters % Length;
    if (rest < Depth) { return (corner + Vector3.UnitZ * rest, Vector3.UnitZ); }

    rest -= Depth;
    if (rest < Width) { return (corner + new Vector3(rest, 0, Depth), Vector3.UnitX); }

    rest -= Width;
    return rest < Depth
      ? (corner + new Vector3(Width, 0, Depth - rest), -Vector3.UnitZ)
      : (corner + new Vector3(Width - (rest - Depth), 0, 0), -Vector3.UnitX);
  }
}
