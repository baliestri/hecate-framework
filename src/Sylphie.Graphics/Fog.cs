// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using System.Runtime.InteropServices;

namespace Sylphie.Graphics;

/// <summary>Color that covers what is far from the camera, in the direction that it looks. A density of zero turns it off.</summary>
/// <param name="Color">Linear color, which can go above one.</param>
/// <param name="Density">How fast it covers, for each meter. After 1 / density meters, it covers 63%.</param>
/// <param name="Start">Distance from the camera, in meters, where it starts.</param>
[StructLayout(LayoutKind.Sequential)]
public readonly record struct Fog(Vector3 Color, float Density, float Start) {
  /// <summary>Covers nothing. Same as the default value of the type, and the one of a new frame.</summary>
  public static Fog Disabled => default;

  internal bool IsEnabled => Density > 0;

  /// <summary>Returns how much of the color of something is still seen at a distance from the camera, from zero to one.</summary>
  internal float GetTransmittance(float depth)
    => IsEnabled ? MathF.Exp(-Density * MathF.Max(depth - Start, 0)) : 1;

  /// <summary>Covers the color of what is as far as the camera sees.</summary>
  internal Vector3 CoverBackground(Vector3 color, in Matrix4x4 projection)
    => Vector3.Lerp(Color, color, GetTransmittance(GetFarthestDepth(projection)));

  /// <summary>Returns the distance of the farthest plane that a projection shows, which can be infinite.</summary>
  internal static float GetFarthestDepth(in Matrix4x4 projection) {
    // Where the depth of the screen, which is Z / W, is 1. The camera looks at -Z.
    var change = projection.M33 - projection.M34;
    return change == 0 ? float.PositiveInfinity : (projection.M43 - projection.M44) / change;
  }
}
