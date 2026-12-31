// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Sylphie.Core;
using Sylphie.Graphics;

namespace Prototype.Hd2d;

/// <summary>The effects of the image by day and by night, with a clear sky and with rain.</summary>
public static class Looks {
  private readonly static Look _day = new(new AmbientOcclusion(0.6f, 1.3f), new Bloom(1, 0.22f),
    new Fog(new Vector3(0.42f, 0.56f, 0.66f), 0.022f, 4), new Air(new Vector3(1, 0.94f, 0.8f), 0.01f, 0, 5),
    new DepthOfField(0, 5, 0.1f), new ColorGrading(-0.06f, 0.1f, 0.04f, Tint(0xFFF4E4, 0.4f)));

  private readonly static Look _rainyDay = _day with {
    Fog = new Fog(new Vector3(0.24f, 0.3f, 0.36f), 0.04f, 0), Air = new Air(new Vector3(0.8f, 0.9f, 1), 0.012f, 0, 5),
    Colors = new ColorGrading(0, 0.08f, -0.12f, Tint(0xDCE8FF, 0.5f))
  };

  private readonly static Look _night = new(new AmbientOcclusion(0.6f, 1.3f), new Bloom(0.8f, 0.55f),
    new Fog(new Vector3(0.012f, 0.022f, 0.06f), 0.05f, 2), new Air(new Vector3(1, 0.8f, 0.6f), 0.025f, 0, 3.2f),
    new DepthOfField(0, 5, 0.1f), new ColorGrading(0.2f, 0.15f, 0.06f, Tint(0xE4E8FF, 0.4f)));

  private readonly static Look _rainyNight = _night with {
    Fog = new Fog(new Vector3(0.015f, 0.022f, 0.045f), 0.06f, 0),
    Colors = new ColorGrading(0.2f, 0.12f, -0.08f, Tint(0xD0DEFF, 0.5f))
  };

  /// <summary>Returns the values of a moment.</summary>
  /// <param name="isNight">Whether it is night.</param>
  /// <param name="rain">How much the clouds of the rain cover the sky, from 0 to 1.</param>
  public static Look Get(bool isNight, float rain)
    => isNight ? Look.Mix(_night, _rainyNight, rain) : Look.Mix(_day, _rainyDay, rain);

  private static Vector4 Tint(uint rgb, float amount)
    => LinearColor.FromRgb(rgb) with { W = amount };
}
