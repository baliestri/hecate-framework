// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Sylphie.Core;
using Sylphie.Particles;

namespace Prototype.Particles;

/// <summary>Every effect of the showcase. There is no code in them, only what the particles are like.</summary>
public static class Effects {
  private const float GRAVITY = -9.8f;
  private readonly static Vector3 _wind = new(0.09f, 0, -0.04f);

  /// <summary>The hottest part of the fire, small and always there.</summary>
  public static ParticleEffect Core { get; } = new() {
    Capacity = 40,
    Rate = 16,
    Lifetime = new FloatRange(0.5f, 0.8f),
    Shape = EmitterShape.Cone(0.1f, 0.1f),
    IsLocal = true,
    Speed = new FloatRange(0.3f, 0.5f),
    Size = new FloatRange(0.4f, 0.55f),
    SizeOverLife = new Curve((0, 0.6f), (0.3f, 1), (1, 0.5f)),
    Aspect = 0.85f,
    Color = new ColorCurve(Rgb(0xFFE9A0)),
    Opacity = new Curve((0, 0), (0.25f, 0.16f), (1, 0)),
    Emission = new Curve(0.6f),
    IsAdditive = true,
    Source = Atlas.Glow
  };

  /// <summary>Flames near the center, thin and yellow.</summary>
  public static ParticleEffect InnerFlames { get; } = new() {
    Capacity = 40,
    Rate = 9,
    Lifetime = new FloatRange(0.5f, 0.85f),
    Shape = EmitterShape.Cone(0.12f, 0.2f),
    IsLocal = true,
    Speed = new FloatRange(0.5f, 0.9f),
    Size = new FloatRange(0.8f, 1.25f),
    SizeOverLife = new Curve((0, 0.45f), (0.3f, 1), (1, 0.7f)),
    Aspect = 0.62f,
    Rotation = new FloatRange(-0.14f, 0.14f),
    Color = new ColorCurve((0, Rgb(0xFFD65A)), (0.5f, Rgb(0xFFB02E)), (1, Rgb(0xFF7A1A))),
    Opacity = new Curve((0, 0), (0.15f, 0.42f), (0.6f, 0.3f), (1, 0)),
    Emission = new Curve((0, 0.8f), (1, 0.2f)),
    IsAdditive = true,
    Source = Atlas.ThinFlame
  };

  /// <summary>
  ///   Flames that give the fire its shape. They cover what is behind them, because ones that add up lose their edges in
  ///   a white spot.
  /// </summary>
  public static ParticleEffect OuterFlames { get; } = new() {
    Capacity = 40,
    Rate = 8,
    Lifetime = new FloatRange(0.7f, 1.15f),
    Shape = EmitterShape.Cone(0.16f, 0.3f),
    IsLocal = true,
    Speed = new FloatRange(0.6f, 1.1f),
    Size = new FloatRange(1.5f, 2.2f),
    SizeOverLife = new Curve((0, 0.4f), (0.3f, 1), (1, 0.6f)),
    Aspect = 0.72f,
    Rotation = new FloatRange(-0.2f, 0.2f),
    Color = new ColorCurve((0, Rgb(0xFF9A26)), (0.45f, Rgb(0xFF6A14)), (1, Rgb(0xC92A0C))),
    Opacity = new Curve((0, 0), (0.15f, 0.92f), (0.6f, 0.8f), (1, 0)),
    Emission = new Curve((0, 0.7f), (0.6f, 0.3f), (1, 0)),
    Source = Atlas.WideFlame
  };

  /// <summary>Small lights that leave the fire and spread.</summary>
  public static ParticleEffect Embers { get; } = new() {
    Capacity = 70,
    Rate = 14,
    Lifetime = new FloatRange(1.2f, 2.8f),
    Shape = EmitterShape.Cone(0.45f, 0.3f),
    Speed = new FloatRange(0.9f, 2.2f),
    SpeedOverLife = new Curve((0, 1), (1, 0.4f)),
    Acceleration = new Vector3(0.15f, 0, -0.07f),
    Size = new FloatRange(0.05f, 0.11f),
    SizeOverLife = new Curve((0, 1), (0.7f, 0.8f), (1, 0)),
    Color = new ColorCurve((0, Rgb(0xFF9A3C)), (1, Rgb(0xF03208))),
    Emission = new Curve((0, 4), (1, 1)),
    IsAdditive = true,
    Source = Atlas.Glow
  };

  /// <summary>Smoke that leaves the fire, which gets darker and lighter with the scene.</summary>
  public static ParticleEffect DenseSmoke { get; } = new() {
    Capacity = 60,
    Rate = 5,
    Lifetime = new FloatRange(2.2f, 3.6f),
    Shape = EmitterShape.Cone(0.16f, 0.16f),
    Speed = new FloatRange(0.7f, 1.3f),
    SpeedOverLife = new Curve((0, 1), (1, 0.6f)),
    Acceleration = _wind,
    Size = new FloatRange(0.8f, 1.5f),
    SizeOverLife = new Curve((0, 0.4f), (1, 1.7f)),
    Rotation = new FloatRange(0, MathF.Tau),
    Spin = new FloatRange(-0.45f, 0.45f),
    SpinOverLife = new Curve((0, 1), (1, 0.3f)),
    Color = new ColorCurve((0, Rgb(0xB8B2AC) * 1.3f), (1, Rgb(0xD6D8DE) * 2.4f)),
    Opacity = new Curve((0, 0), (0.2f, 0.62f), (0.6f, 0.36f), (1, 0)),
    Lighting = ParticleLighting.Ambient,
    Source = Atlas.DenseSmoke
  };

  /// <summary>Threads of smoke that go higher and farther.</summary>
  public static ParticleEffect ThinSmoke { get; } = DenseSmoke with {
    Rate = 4,
    Lifetime = new FloatRange(3.2f, 5),
    Shape = EmitterShape.Cone(0.26f, 0.2f),
    Speed = new FloatRange(0.8f, 1.5f),
    Size = new FloatRange(1.1f, 2),
    SizeOverLife = new Curve((0, 0.4f), (1, 1.9f)),
    Spin = new FloatRange(-0.3f, 0.3f),
    Opacity = new Curve((0, 0), (0.3f, 0.5f), (0.6f, 0.32f), (1, 0)),
    Source = Atlas.ThinSmoke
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

  /// <summary>
  ///   Drops that fall side by side from a wide disc. The emitter is turned down. Every drop of an effect has the same
  ///   opacity, so there are three effects: this one, a weak one, and a strong one.
  /// </summary>
  public static ParticleEffect Rain { get; } = new() {
    Capacity = 1200,
    Rate = 1050,
    Lifetime = new FloatRange(0.8f),
    Shape = EmitterShape.Cone(0, 12),
    Speed = new FloatRange(11.5f, 13.5f),
    Size = new FloatRange(0.35f, 0.75f),
    Aspect = 0.05f,
    Color = new ColorCurve(Rgb(0xC9DCF2) * 2.2f),
    Opacity = new Curve(0.5f),
    Lighting = ParticleLighting.Ambient,
    Source = Atlas.Drop
  };

  /// <summary>Short drops that can barely be seen, and that fall slower.</summary>
  public static ParticleEffect LightRain { get; } = Rain with {
    Capacity = 1500,
    Rate = 1150,
    Lifetime = new FloatRange(0.95f),
    Speed = new FloatRange(9.5f, 11),
    Size = new FloatRange(0.2f, 0.45f),
    Opacity = new Curve(0.28f)
  };

  /// <summary>A few long drops.</summary>
  public static ParticleEffect HeavyRain { get; } = Rain with {
    Capacity = 250,
    Rate = 240,
    Lifetime = new FloatRange(0.68f),
    Speed = new FloatRange(14, 15.5f),
    Size = new FloatRange(0.8f, 1.35f),
    Aspect = 0.035f,
    Opacity = new Curve(0.62f)
  };

  /// <summary>What a drop leaves on the ground.</summary>
  public static ParticleEffect Splashes { get; } = new() {
    Capacity = 400,
    Rate = 700,
    Lifetime = new FloatRange(0.18f, 0.32f),
    Shape = EmitterShape.Cone(0.6f, 12),
    Speed = new FloatRange(0.6f, 1.2f),
    Acceleration = new Vector3(0, GRAVITY, 0),
    Size = new FloatRange(0.05f, 0.09f),
    Color = new ColorCurve(Rgb(0xC9DCF2) * 2),
    Opacity = new Curve((0, 0.45f), (1, 0)),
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

  /// <summary>Rays that go up from the circle on the ground.</summary>
  public static ParticleEffect Rays { get; } = new() {
    Capacity = 60,
    Rate = 16,
    Lifetime = new FloatRange(1.4f, 2.6f),
    Shape = EmitterShape.Cone(0, 3),
    Speed = new FloatRange(0.15f, 0.4f),
    Size = new FloatRange(1.4f, 2.8f),
    SizeOverLife = new Curve((0, 0.7f), (1, 1)),
    Aspect = 0.055f,
    Color = new ColorCurve((0, Rgb(0x4DE1FF)), (1, Rgb(0x6A7CFF))),
    Opacity = new Curve((0, 0), (0.3f, 0.6f), (1, 0)),
    Emission = new Curve(0.8f),
    IsAdditive = true,
    Source = Atlas.Beam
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
    Source = Atlas.DenseSmoke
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
