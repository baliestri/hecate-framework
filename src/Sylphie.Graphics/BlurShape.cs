// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Runtime.InteropServices;

namespace Sylphie.Graphics;

/// <summary>
///   Shape that a small light has when it is out of focus. All of them have the same area, so the image is as blurred
///   with any of them.
/// </summary>
/// <param name="Sides">
///   Sides of a regular polygon, from <see cref="LEAST_SIDES" /> to <see cref="GREATEST_SIDES" />, or 0 for a disc.
/// </param>
/// <param name="Rotation">
///   Radians that it is turned on the screen, counterclockwise. With 0, a corner points up. It does not change a disc.
/// </param>
[StructLayout(LayoutKind.Sequential)]
public readonly record struct BlurShape(int Sides, float Rotation = 0) {
  /// <summary>Fewest sides of a polygon.</summary>
  public const int LEAST_SIDES = 3;

  /// <summary>Most sides of a polygon. With more, it would look like a disc.</summary>
  public const int GREATEST_SIDES = 8;

  /// <summary>A disc. Same as the default value of the type.</summary>
  public static BlurShape Disc => default;

  internal bool IsDisc => Sides is 0;
}
