// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using System.Runtime.InteropServices;

namespace Sylphie.Graphics;

/// <summary>Changes the colors of the whole scene, before tone mapping. Zero in every value leaves them as they are.</summary>
/// <param name="Exposure">How much lighter, from -10 to 10. One doubles the light, and minus one halves it.</param>
/// <param name="Contrast">How much farther from a middle gray, from -1, where all is that gray, to 1.</param>
/// <param name="Saturation">How much farther from gray, from -1, where there is no color, to 1.</param>
/// <param name="Tint">Linear color that multiplies the scene, and in W how much of it, all from 0 to 1.</param>
[StructLayout(LayoutKind.Sequential)]
public readonly record struct ColorGrading(float Exposure, float Contrast, float Saturation, Vector4 Tint) {
  internal const float GREATEST_EXPOSURE = 10;

  /// <summary>Changes nothing and takes no time. Same as the default value of the type, and the one of a new frame.</summary>
  public static ColorGrading Disabled => default;

  internal bool IsEnabled => Exposure != 0 || Contrast != 0 || Saturation != 0 || Tint.W != 0;

  /// <summary>Returns what multiplies the light: the exposure and the tint.</summary>
  internal Vector3 GetFilter()
    => Vector3.Lerp(Vector3.One, new Vector3(Tint.X, Tint.Y, Tint.Z), Tint.W) * MathF.Pow(2, Exposure);
}
