// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using System.Runtime.InteropServices;

namespace Sylphie.Graphics;

/// <summary>Blurs what is closer or farther than a distance from the camera. A strength of zero turns it off.</summary>
/// <param name="Distance">Meters from the camera to what is sharp, in the direction that it looks.</param>
/// <param name="Range">Meters that are also sharp, to each side of the distance.</param>
/// <param name="Strength">
///   How fast the blur grows after the range: its radius for each meter, as a percentage of the height of the image. It
///   stops growing at 2%.
/// </param>
[StructLayout(LayoutKind.Sequential)]
public readonly record struct DepthOfField(float Distance, float Range, float Strength) {
  /// <summary>Greatest radius, as a part of the height of the image. DepthOfField.hlsl has the same number.</summary>
  internal const float GREATEST_RADIUS = 0.02f;

  /// <summary>Blurs nothing and takes no time. Same as the default value of the type, and the one of a new frame.</summary>
  public static DepthOfField Disabled => default;

  /// <summary>Shape that a small light has when it is out of focus. The default is a disc.</summary>
  public BlurShape Shape { get; init; }

  internal bool IsEnabled => Strength > 0;

  /// <summary>Part of the greatest radius that the blur grows for each meter.</summary>
  internal float Growth => Strength / 100 / GREATEST_RADIUS;

  /// <summary>
  ///   Returns the radius at a distance from the camera, from zero to one, which is the greatest. It is in X for what is
  ///   closer than the focus, and in Y for what is farther.
  /// </summary>
  internal Vector2 GetBlur(float depth) {
    if (!IsEnabled) { return Vector2.Zero; }

    var radius = MathF.Min(MathF.Max(MathF.Abs(depth - Distance) - Range, 0) * Growth, 1);
    return depth < Distance ? new Vector2(radius, 0) : new Vector2(0, radius);
  }
}
