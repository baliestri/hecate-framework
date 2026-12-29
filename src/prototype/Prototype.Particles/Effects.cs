// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Sylphie.Core;
using Sylphie.Particles;

namespace Prototype.Particles;

/// <summary>Every effect of the showcase. There is no code in them, only what the particles are like.</summary>
public static class Effects {
  private const float GRAVITY = -9.8f;

  /// <summary>Flames that add to each other, so the middle of the fire is the brightest part.</summary>
  public static ParticleEffect Fire { get; } = new() {
    Capacity = 200,
    Rate = 70,
    Lifetime = new FloatRange(0.6f, 1.1f),
    Shape = EmitterShape.Cone(0.16f, 0.28f),
    Speed = new FloatRange(1.2f, 2),
    SpeedOverLife = new Curve((0, 0.6f), (0.4f, 1), (1, 0.7f)),
    Size = new FloatRange(0.55f, 0.85f),
    SizeOverLife = new Curve((0, 0.5f), (0.25f, 1), (1, 0.15f)),
    Rotation = new FloatRange(0, MathF.Tau),
    Spin = new FloatRange(-1.5f, 1.5f),
    Color = new ColorCurve((0, Rgb(0xFFC46B)), (0.35f, Rgb(0xFF8A2B)), (1, Rgb(0xD92B0B))),
    Opacity = new Curve((0, 0), (0.15f, 0.55f), (0.6f, 0.4f), (1, 0)),
    Emission = new Curve((0, 1.5f), (0.5f, 0.6f), (1, 0)),
    IsAdditive = true,
    Source = Atlas.Puff
  };

  /// <summary>Smoke that covers what is behind it and gets darker with the scene.</summary>
  public static ParticleEffect Smoke { get; } = new() {
    Capacity = 120,
    Rate = 14,
    Lifetime = new FloatRange(3, 4.5f),
    Shape = EmitterShape.Cone(0.14f, 0.2f),
    Speed = new FloatRange(0.9f, 1.3f),
    SpeedOverLife = new Curve((0, 1), (1, 0.55f)),
    Acceleration = new Vector3(0.09f, 0, -0.04f), // A light wind.
    Size = new FloatRange(0.8f, 1.2f),
    SizeOverLife = new Curve((0, 0.45f), (1, 2.1f)),
    Rotation = new FloatRange(0, MathF.Tau),
    Spin = new FloatRange(-0.5f, 0.5f),
    SpinOverLife = new Curve((0, 1), (1, 0.3f)),
    Color = new ColorCurve((0, Rgb(0x8F8A86)), (1, Rgb(0xC4C6CC) * 1.8f)),
    Opacity = new Curve((0, 0), (0.2f, 0.34f), (0.6f, 0.2f), (1, 0)),
    Lighting = ParticleLighting.Ambient,
    Source = Atlas.Puff
  };

  /// <summary>Small lights that leave the fire now and then.</summary>
  public static ParticleEffect Embers { get; } = new() {
    Capacity = 60,
    Rate = 12,
    Lifetime = new FloatRange(1.2f, 2.4f),
    Shape = EmitterShape.Cone(0.35f, 0.25f),
    Speed = new FloatRange(1.2f, 2.4f),
    SpeedOverLife = new Curve((0, 1), (1, 0.4f)),
    Acceleration = new Vector3(0.15f, 0, -0.07f),
    Size = new FloatRange(0.05f, 0.09f),
    SizeOverLife = new Curve((0, 1), (0.7f, 0.8f), (1, 0)),
    Color = new ColorCurve((0, Rgb(0xFFB45A)), (1, Rgb(0xFF4A14))),
    Emission = new Curve((0, 5), (1, 1)),
    IsAdditive = true,
    Source = Atlas.Glow
  };

  /// <summary>One burst, which falls by its acceleration and glows while it is new.</summary>
  public static ParticleEffect Sparks { get; } = new() {
    Capacity = 240,
    Burst = 80,
    Rate = 160,
    Duration = 0.25f, // It goes on for a moment after the burst.
    Lifetime = new FloatRange(0.5f, 1.2f),
    Shape = EmitterShape.Cone(1.1f),
    Speed = new FloatRange(2.5f, 6.5f),
    SpeedOverLife = new Curve((0, 1), (1, 0.5f)),
    Acceleration = new Vector3(0, GRAVITY, 0),
    Size = new FloatRange(0.07f, 0.14f),
    SizeOverLife = new Curve((0, 1), (1, 0.3f)),
    Color = new ColorCurve((0, Rgb(0xFFE9B8)), (0.3f, Rgb(0xFFB040)), (1, Rgb(0xFF3A0A))),
    Opacity = new Curve((0, 1), (0.7f, 1), (1, 0)),
    Emission = new Curve((0, 9), (0.4f, 4), (1, 0.5f)),
    IsAdditive = true,
    Source = Atlas.Glow
  };

  /// <summary>Drops that fall side by side from a wide disc. The emitter is turned down.</summary>
  public static ParticleEffect Rain { get; } = new() {
    Capacity = 2500,
    Rate = 2200,
    Lifetime = new FloatRange(0.8f),
    Shape = EmitterShape.Cone(0, 11),
    Speed = new FloatRange(12, 13.5f),
    Size = new FloatRange(0.45f, 0.75f),
    Aspect = 0.045f,
    Color = new ColorCurve(Rgb(0xC9DCF2) * 3),
    Opacity = new Curve(0.8f),
    Lighting = ParticleLighting.Ambient,
    Source = Atlas.Drop
  };

  /// <summary>What a drop leaves on the ground.</summary>
  public static ParticleEffect Splashes { get; } = new() {
    Capacity = 600,
    Rate = 900,
    Lifetime = new FloatRange(0.2f, 0.35f),
    Shape = EmitterShape.Cone(0.6f, 10),
    Speed = new FloatRange(0.6f, 1.3f),
    Acceleration = new Vector3(0, GRAVITY, 0),
    Size = new FloatRange(0.06f, 0.1f),
    Color = new ColorCurve(Rgb(0xC9DCF2) * 2),
    Opacity = new Curve((0, 0.7f), (1, 0)),
    Lighting = ParticleLighting.Ambient,
    Source = Atlas.Glow
  };

  /// <summary>Lights that go up around the altar.</summary>
  public static ParticleEffect Motes { get; } = new() {
    Capacity = 200,
    Rate = 40,
    Lifetime = new FloatRange(2, 3.5f),
    Shape = EmitterShape.Cone(0.05f, 1.3f),
    Speed = new FloatRange(0.5f, 1.2f),
    SpeedOverLife = new Curve((0, 0.2f), (1, 1.3f)),
    Size = new FloatRange(0.08f, 0.2f),
    SizeOverLife = new Curve((0, 0), (0.3f, 1), (1, 0)),
    Color = new ColorCurve((0, Rgb(0x4DE1FF)), (1, Rgb(0x9A5CFF))),
    Emission = new Curve((0, 3), (1, 1.5f)),
    IsAdditive = true,
    Source = Atlas.Glow
  };

  /// <summary>Signs that turn, and that follow the emitter that carries them.</summary>
  public static ParticleEffect Signs { get; } = new() {
    Capacity = 12,
    Rate = 1.5f,
    Lifetime = new FloatRange(4),
    Shape = EmitterShape.Cone(0, 1),
    IsLocal = true,
    Speed = new FloatRange(0.35f),
    Size = new FloatRange(0.7f, 1),
    SizeOverLife = new Curve((0, 0.3f), (0.3f, 1), (1, 1.15f)),
    Rotation = new FloatRange(0, MathF.Tau),
    Spin = new FloatRange(0.8f, 1.4f),
    SpinOverLife = new Curve((0, 2), (0.5f, 0.4f), (1, 0.4f)),
    Color = new ColorCurve((0, Rgb(0x9A5CFF)), (0.5f, Rgb(0x4DE1FF)), (1, Rgb(0x4D7CFF))),
    Opacity = new Curve((0, 0), (0.25f, 0.8f), (0.7f, 0.6f), (1, 0)),
    Emission = new Curve(1.2f),
    IsAdditive = true,
    Source = Atlas.Sign
  };

  /// <summary>The same particles for the two emitters that move.</summary>
  public static ParticleEffect Trail { get; } = new() {
    Capacity = 200,
    Rate = 50,
    Lifetime = new FloatRange(2),
    Shape = EmitterShape.Cone(0.25f, 0.1f),
    Speed = new FloatRange(0.6f, 1),
    Size = new FloatRange(0.25f, 0.4f),
    SizeOverLife = new Curve((0, 0.4f), (0.3f, 1), (1, 0)),
    Color = new ColorCurve(Rgb(0xFFB45A)),
    Opacity = new Curve((0, 0.9f), (1, 0)),
    Source = Atlas.Glow
  };

  /// <summary>A few large clouds that do not move, to see what is in front of what.</summary>
  public static ParticleEffect Cloud { get; } = new() {
    Capacity = 3,
    Burst = 3,
    Lifetime = new FloatRange(100_000),
    Shape = EmitterShape.Cone(0, 0.35f),
    Size = new FloatRange(1.7f, 2.1f),
    Rotation = new FloatRange(0, MathF.Tau),
    Color = new ColorCurve(Rgb(0xE8E8E8)),
    Opacity = new Curve(0.75f),
    Source = Atlas.Puff
  };

  /// <summary>Dust that spreads in the first seconds and stays there, so that nothing dies or is born.</summary>
  public static ParticleEffect CreateMany(int count)
    => new() {
      Capacity = count,
      Burst = count,
      Lifetime = new FloatRange(3600),
      Shape = EmitterShape.Cone(MathF.PI, 5),
      Speed = new FloatRange(0, 2),
      SpeedOverLife = new Curve((0, 1), (0.001f, 0)),
      Size = new FloatRange(0.05f, 0.2f),
      Rotation = new FloatRange(0, MathF.Tau),
      Spin = new FloatRange(-1, 1),
      Color = new ColorCurve((0, Rgb(0xFFD9A0)), (1, Rgb(0xA0C8FF))),
      Opacity = new Curve((0, 0.8f), (0.5f, 0.6f), (1, 0)),
      Source = Atlas.Glow
    };

  /// <summary>The same dust with short lives and more births than places, so it is always full.</summary>
  public static ParticleEffect CreateChurn(int count)
    => CreateMany(count) with {
      Burst = 0,
      Rate = count * 4,
      Lifetime = new FloatRange(0.3f, 0.6f),
      SpeedOverLife = new Curve((0, 1), (1, 0))
    };

  private static Vector3 Rgb(uint rgb) {
    var color = LinearColor.FromRgb(rgb);
    return new Vector3(color.X, color.Y, color.Z);
  }
}
