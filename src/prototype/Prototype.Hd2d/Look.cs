// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using System.Runtime.InteropServices;
using Sylphie.Graphics;

namespace Prototype.Hd2d;

/// <summary>Values of every effect of the image at a moment, for a camera that is at any distance.</summary>
/// <param name="Occlusion">Shade between things.</param>
/// <param name="Bloom">Glow of what is bright.</param>
/// <param name="Fog">Color of what is far, which starts this many meters after what the camera follows.</param>
/// <param name="Air">Light that the air shows.</param>
/// <param name="Focus">Blur, whose distance is from what the camera follows, and not from the camera.</param>
/// <param name="Colors">Mood of the image.</param>
[StructLayout(LayoutKind.Auto)]
public readonly record struct Look(
  AmbientOcclusion Occlusion,
  Bloom Bloom,
  Fog Fog,
  Air Air,
  DepthOfField Focus,
  ColorGrading Colors) {
  /// <summary>Returns what is between two of them.</summary>
  /// <param name="from">What it is at 0.</param>
  /// <param name="to">What it is at 1.</param>
  /// <param name="amount">How far it is from the first one, from 0 to 1.</param>
  public static Look Mix(in Look from, in Look to, float amount)
    => new(
      new AmbientOcclusion(float.Lerp(from.Occlusion.Radius, to.Occlusion.Radius, amount),
        float.Lerp(from.Occlusion.Strength, to.Occlusion.Strength, amount)),
      new Bloom(float.Lerp(from.Bloom.Threshold, to.Bloom.Threshold, amount),
        float.Lerp(from.Bloom.Strength, to.Bloom.Strength, amount)),
      new Fog(Vector3.Lerp(from.Fog.Color, to.Fog.Color, amount), float.Lerp(from.Fog.Density, to.Fog.Density, amount),
        float.Lerp(from.Fog.Start, to.Fog.Start, amount)),
      new Air(Vector3.Lerp(from.Air.Color, to.Air.Color, amount), float.Lerp(from.Air.Density, to.Air.Density, amount),
        float.Lerp(from.Air.Bottom, to.Air.Bottom, amount), float.Lerp(from.Air.Top, to.Air.Top, amount)),
      new DepthOfField(float.Lerp(from.Focus.Distance, to.Focus.Distance, amount),
        float.Lerp(from.Focus.Range, to.Focus.Range, amount),
        float.Lerp(from.Focus.Strength, to.Focus.Strength, amount)),
      new ColorGrading(float.Lerp(from.Colors.Exposure, to.Colors.Exposure, amount),
        float.Lerp(from.Colors.Contrast, to.Colors.Contrast, amount),
        float.Lerp(from.Colors.Saturation, to.Colors.Saturation, amount),
        Vector4.Lerp(from.Colors.Tint, to.Colors.Tint, amount)));
}
