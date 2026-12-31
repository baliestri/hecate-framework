// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Sylphie.Core;
using Sylphie.Particles;

namespace Prototype.Hd2d;

/// <summary>Every effect of the village. There is no code in them, only what the particles are like.</summary>
/// <remarks>
///   No particle grows or turns, because its pixels would not be the size of the other ones. The smoke grows by going
///   from one effect to the next one.
/// </remarks>
public static class Effects {
  /// <summary>Height from which the rain falls.</summary>
  public const float SKY = 9.6f;

  /// <summary>Smoke that just left the fire, which still has some of its light.</summary>
  public static ParticleEffect SmallSmoke { get; } = Draw(EffectPart.SmallPuff, new ParticleEffect {
    Capacity = 6,
    Rate = 3.4f,
    Lifetime = new FloatRange(1.1f, 1.6f),
    Shape = EmitterShape.Cone(0.14f, 0.16f),
    Speed = new FloatRange(0.8f, 1.1f),
    Color = new ColorCurve((0, Rgb(0xE8B48C) * 1.4f), (0.6f, new Vector3(1.5f))),
    Opacity = new Curve((0, 0), (0.15f, 0.8f), (0.75f, 0.7f), (1, 0)),
    Emission = new Curve((0, 0.22f), (0.7f, 0.04f), (1, 0)),
    Lighting = ParticleLighting.Ambient
  });

  /// <summary>Smoke over the fire.</summary>
  public static ParticleEffect MediumSmoke { get; } = Draw(EffectPart.MediumPuff, new ParticleEffect {
    Capacity = 5,
    Rate = 1.9f,
    Lifetime = new FloatRange(1.8f, 2.6f),
    Shape = EmitterShape.Cone(0.14f, 0.22f),
    Speed = new FloatRange(0.7f, 0.95f),
    Color = new ColorCurve(new Vector3(1.6f)),
    Opacity = new Curve((0, 0), (0.2f, 0.66f), (0.7f, 0.52f), (1, 0)),
    Emission = new Curve(0.03f),
    Lighting = ParticleLighting.Ambient
  });

  /// <summary>Smoke that is going away.</summary>
  public static ParticleEffect LargeSmoke { get; } = Draw(EffectPart.LargePuff, new ParticleEffect {
    Capacity = 5,
    Rate = 1.15f,
    Lifetime = new FloatRange(2.8f, 4),
    Shape = EmitterShape.Cone(0.18f, 0.35f),
    Speed = new FloatRange(0.6f, 0.85f),
    Color = new ColorCurve(new Vector3(1.7f)),
    Opacity = new Curve((0, 0), (0.25f, 0.5f), (0.6f, 0.36f), (1, 0)),
    Emission = new Curve(0.03f),
    Lighting = ParticleLighting.Ambient
  });

  /// <summary>Small lights that leave the fire.</summary>
  public static ParticleEffect Embers { get; } = Draw(EffectPart.Ember, new ParticleEffect {
    Capacity = 40,
    Rate = 14,
    Lifetime = new FloatRange(1, 2.4f),
    Shape = EmitterShape.Cone(0.4f, 0.28f),
    Speed = new FloatRange(0.8f, 2),
    SpeedOverLife = new Curve((0, 1), (1, 0.4f)),
    Color = new ColorCurve((0, Rgb(0xFFD070)), (0.5f, Rgb(0xFF8A30)), (1, Rgb(0xD23A14))),
    Emission = new Curve((0, 2.5f), (1, 0.8f))
  });

  /// <summary>A few larger ones, which die sooner.</summary>
  public static ParticleEffect LargeEmbers { get; } = Embers with {
    Capacity = 12,
    Rate = 5,
    Lifetime = new FloatRange(0.6f, 1.2f),
    Size = GetSize(EffectPart.LargeEmber),
    Source = Pictures.GetPart(EffectPart.LargeEmber)
  };

  /// <summary>
  ///   Drops that fall side by side. The emitter is turned down and spreads them, because its disc has only one meter.
  ///   Each one reaches the ground at the end of its life.
  /// </summary>
  public static ParticleEffect Rain { get; } = CreateRain(EffectPart.Drop, 1300, 12, 0.5f);

  /// <summary>Short drops that can barely be seen, and that fall slower.</summary>
  public static ParticleEffect LightRain { get; } = CreateRain(EffectPart.ShortDrop, 1300, 10, 0.3f);

  /// <summary>A few long drops.</summary>
  public static ParticleEffect HeavyRain { get; } = CreateRain(EffectPart.LongDrop, 380, 14.5f, 0.65f);

  /// <summary>What the drops leave on the ground.</summary>
  public static ParticleEffect Splashes { get; } = Draw(EffectPart.Splash, new ParticleEffect {
    Capacity = 200,
    Rate = 900,
    Lifetime = new FloatRange(0.12f, 0.22f),
    Shape = EmitterShape.Cone(0, 1),
    Color = new ColorCurve(new Vector3(1.9f, 2.1f, 2.4f)),
    Opacity = new Curve(0.55f),
    Lighting = ParticleLighting.Ambient
  });

  /// <summary>Lights that go up around the altar.</summary>
  public static ParticleEffect Motes { get; } = Draw(EffectPart.Ember, new ParticleEffect {
    Capacity = 110,
    Rate = 32,
    Lifetime = new FloatRange(1.8f, 3.2f),
    Shape = EmitterShape.Cone(0.08f, 0.95f),
    Speed = new FloatRange(0.4f, 0.9f),
    SpeedOverLife = new Curve((0, 0.4f), (1, 1.3f)),
    Color = new ColorCurve((0, Rgb(0x8AE0FF)), (1, Rgb(0xB48CFF))),
    Opacity = new Curve((0, 0), (0.15f, 1), (0.8f, 1), (1, 0)),
    Emission = new Curve(1.2f),
    IsAdditive = true
  });

  /// <summary>Lights that shine around the crystal for a moment.</summary>
  public static ParticleEffect Stars { get; } = Draw(EffectPart.Star, new ParticleEffect {
    Capacity = 8,
    Rate = 3,
    Lifetime = new FloatRange(0.4f, 0.8f),
    Shape = EmitterShape.Cone(MathF.PI, 0.35f),
    Speed = new FloatRange(0.1f, 0.5f),
    Color = new ColorCurve(Rgb(0xD0C0FF)),
    Opacity = new Curve((0, 0.3f), (0.3f, 1), (0.6f, 1), (1, 0.2f)),
    Emission = new Curve(0.6f),
    IsAdditive = true
  });

  /// <summary>Smaller ones, around the whole altar.</summary>
  public static ParticleEffect Crosses { get; } = Stars with {
    Capacity = 16,
    Rate = 8,
    Shape = EmitterShape.Cone(MathF.PI, 0.9f),
    Color = new ColorCurve(Rgb(0x9ADCFF)),
    Size = GetSize(EffectPart.Cross),
    Source = Pictures.GetPart(EffectPart.Cross)
  };

  /// <summary>Rays that go up from the stones.</summary>
  public static ParticleEffect Rays { get; } = Draw(EffectPart.Beam, new ParticleEffect {
    Capacity = 28,
    Rate = 9,
    Lifetime = new FloatRange(1.2f, 2.4f),
    Shape = EmitterShape.Cone(0, 0.9f),
    Speed = new FloatRange(0.1f, 0.3f),
    Color = new ColorCurve((0, Rgb(0x7ACBFF)), (1, Rgb(0xA98CFF))),
    Opacity = new Curve((0, 0), (0.3f, 0.45f), (0.7f, 0.4f), (1, 0)),
    IsAdditive = true
  });

  private static ParticleEffect CreateRain(EffectPart part, float rate, float speed, float opacity)
    => Draw(part, new ParticleEffect {
      Capacity = (int)MathF.Ceiling(rate * SKY / speed) + 1,
      Rate = rate,
      Lifetime = new FloatRange(SKY / speed),
      Shape = EmitterShape.Cone(0, 1),
      Speed = new FloatRange(speed),
      Color = new ColorCurve(new Vector3(1.9f, 2.1f, 2.4f)),
      Opacity = new Curve(opacity),
      Lighting = ParticleLighting.Ambient
    });

  /// <summary>Gives an effect a drawing, with the size that its pixels have in the village.</summary>
  private static ParticleEffect Draw(EffectPart part, ParticleEffect effect) {
    var pixels = Pictures.GetPartPixels(part);
    return effect with {
      Size = GetSize(part), Aspect = (float)pixels.Width / pixels.Height, Source = Pictures.GetPart(part)
    };
  }

  private static FloatRange GetSize(EffectPart part)
    => new(Pictures.GetPartPixels(part).Height / Pictures.PIXELS_PER_METER);

  private static Vector3 Rgb(uint rgb) {
    var color = LinearColor.FromRgb(rgb);
    return new Vector3(color.X, color.Y, color.Z);
  }
}
