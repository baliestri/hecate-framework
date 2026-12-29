// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Sylphie.Graphics;

namespace Prototype.Effects;

/// <summary>The effects that a game has, which are on or off, and keep their values while they are off.</summary>
public sealed class EffectMix {
  private const float MOST_OCCLUSION = 4;
  private const float MOST_BLOOM = 2;
  private const float MOST_FOG = 0.5f;
  private readonly bool[] _isOn = [true, true, true];
  private AmbientOcclusion _ambientOcclusion = AmbientOcclusion.Default;
  private Bloom _bloom = Bloom.Default;
  private Fog _fog;

  /// <summary>Starts with the effects that suit the scene of one of them, unless others are given.</summary>
  /// <param name="shown">Effect that the scene shows. Only the one of the fog starts with fog.</param>
  /// <param name="fogStart">Meters from the camera where the fog of the scene starts.</param>
  /// <param name="occlusion">Values in place of the ones of the scene, which can be the disabled ones.</param>
  /// <param name="bloom">Values in place of the ones of the scene, which can be the disabled ones.</param>
  /// <param name="fog">Values in place of the ones of the scene, which can be the disabled ones.</param>
  public EffectMix(ImageEffect shown, float fogStart, AmbientOcclusion? occlusion = null, Bloom? bloom = null,
    Fog? fog = null) {
    _fog = new Fog(FogColor, 0.08f, fogStart);
    _isOn[(int)ImageEffect.Fog] = shown is ImageEffect.Fog;
    if (occlusion is { } givenOcclusion) {
      _ambientOcclusion = Choose(ImageEffect.Occlusion, givenOcclusion, AmbientOcclusion.Disabled, _ambientOcclusion);
    }

    if (bloom is { } givenBloom) { _bloom = Choose(ImageEffect.Bloom, givenBloom, Bloom.Disabled, _bloom); }

    if (fog is { } givenFog) { _fog = Choose(ImageEffect.Fog, givenFog, Fog.Disabled, _fog); }
  }

  /// <summary>Linear color of the fog in every scene.</summary>
  public static Vector3 FogColor => new(0.3f, 0.38f, 0.5f);

  /// <summary>Whether an effect is on.</summary>
  public bool IsOn(ImageEffect effect)
    => _isOn[(int)effect];

  /// <summary>Turns an effect on or off.</summary>
  public void Toggle(ImageEffect effect)
    => _isOn[(int)effect] = !_isOn[(int)effect];

  /// <summary>Makes an effect stronger, or weaker when negative. One goes through a quarter of what it can have.</summary>
  public void Strengthen(ImageEffect effect, float amount) {
    switch (effect) {
      case ImageEffect.Occlusion:
        _ambientOcclusion = _ambientOcclusion with { Strength = Move(_ambientOcclusion.Strength, MOST_OCCLUSION) };
        break;
      case ImageEffect.Bloom:
        _bloom = _bloom with { Strength = Move(_bloom.Strength, MOST_BLOOM) };
        break;
      case ImageEffect.Fog:
        _fog = _fog with { Density = Move(_fog.Density, MOST_FOG) };
        break;
      default:
        throw new ArgumentOutOfRangeException(nameof(effect), effect, "There is no such effect.");
    }

    float Move(float value, float most) {
      return Math.Clamp(value + amount * most / 4, 0, most);
    }
  }

  /// <summary>Gives the effects to a frame. The renderer does no work for the ones that are off.</summary>
  public void Fill(RenderFrame frame) {
    ArgumentNullException.ThrowIfNull(frame);
    frame.AmbientOcclusion = IsOn(ImageEffect.Occlusion) ? _ambientOcclusion : AmbientOcclusion.Disabled;
    frame.Bloom = IsOn(ImageEffect.Bloom) ? _bloom : Bloom.Disabled;
    frame.Fog = IsOn(ImageEffect.Fog) ? _fog : Fog.Disabled;
  }

  /// <summary>Values that turn an effect off leave the ones of the scene, for when it is turned on again.</summary>
  private T Choose<T>(ImageEffect effect, T given, T disabled, T initial) where T : struct, IEquatable<T> {
    var isOn = !given.Equals(disabled);
    _isOn[(int)effect] = isOn;
    return isOn ? given : initial;
  }
}
