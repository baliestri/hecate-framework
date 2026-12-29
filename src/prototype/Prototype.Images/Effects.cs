// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Sylphie.Core;
using Sylphie.Particles;

namespace Prototype.Images;

/// <summary>The particles that are among the images.</summary>
public static class Effects {
  /// <summary>Flames, which add their light.</summary>
  public static ParticleEffect Fire { get; } = new() {
    Capacity = 60,
    Rate = 36,
    Lifetime = new FloatRange(0.6f, 1.1f),
    Shape = EmitterShape.Cone(0.16f, 0.26f),
    Speed = new FloatRange(0.9f, 1.6f),
    Size = new FloatRange(0.6f, 1),
    SizeOverLife = new Curve((0, 0.7f), (0.25f, 1), (1, 0.2f)),
    Aspect = 0.7f,
    Color = new ColorCurve((0, Rgb(0xFFC24A)), (0.5f, Rgb(0xFF7A1E)), (1, Rgb(0xC22A0C))),
    Opacity = new Curve((0, 0), (0.15f, 0.8f), (1, 0)),
    Emission = new Curve(0.6f),
    IsAdditive = true
  };

  /// <summary>Smoke that the wind takes across the images.</summary>
  public static ParticleEffect Smoke { get; } = new() {
    Capacity = 80,
    Rate = 11,
    Lifetime = new FloatRange(3, 5),
    Shape = EmitterShape.Cone(0.2f, 0.25f),
    Speed = new FloatRange(0.5f, 0.9f),
    Acceleration = new Vector3(0.22f, 0, 0.1f),
    Size = new FloatRange(1.2f, 2),
    SizeOverLife = new Curve((0, 0.4f), (1, 1.7f)),
    Color = new ColorCurve(Rgb(0xC4C0BC) * 1.5f),
    Opacity = new Curve((0, 0), (0.2f, 0.65f), (0.6f, 0.4f), (1, 0)),
    Lighting = ParticleLighting.Ambient
  };

  private static Vector3 Rgb(uint rgb) {
    var color = LinearColor.FromRgb(rgb);
    return new Vector3(color.X, color.Y, color.Z);
  }
}
