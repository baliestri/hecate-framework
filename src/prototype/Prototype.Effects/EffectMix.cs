// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Sylphie.Core;
using Sylphie.Graphics;

namespace Prototype.Effects;

/// <summary>The effects that a game has, which are on or off, and keep their values while they are off.</summary>
public sealed class EffectMix {
  private const float MOST_OCCLUSION = 4;
  private const float MOST_BLOOM = 2;
  private const float MOST_FOG = 0.5f;
  private const float MOST_BLUR = 1;
  private const float MOST_GRADING = 2;
  private const float MOST_AIR = 0.4f;
  private const float HIGHEST_AIR = 10;

  // A cold night, from the light of a day.
  private readonly ColorGrading _grading = new(-1, 0.15f, -0.2f, LinearColor.FromRgb(0x86A8FF) with { W = 0.8f });
  private readonly bool _isFocusGiven;
  private readonly bool _isFogGiven;
  private readonly bool[] _isOn = [true, true, true, true, true, true];
  private Air _air = new(new Vector3(1, 0.98f, 0.94f), 0.05f, 0, 4);
  private AmbientOcclusion _ambientOcclusion = AmbientOcclusion.Default;
  private Bloom _bloom = Bloom.Default;
  private DepthOfField _focus;
  private Fog _fog;
  private float _gradingAmount = 1;

  /// <summary>Starts with the effects that suit the scene of one of them, unless others are given.</summary>
  /// <param name="shown">Effect that the scene shows. Only their own scenes start with fog, blur, other colors, and air.</param>
  /// <param name="distance">Meters from the camera to what it looks at, where the fog starts and the image is sharp.</param>
  /// <param name="occlusion">Values in place of the ones of the scene, which can be the disabled ones.</param>
  /// <param name="bloom">Values in place of the ones of the scene, which can be the disabled ones.</param>
  /// <param name="fog">Values in place of the ones of the scene, which can be the disabled ones.</param>
  /// <param name="focus">Values in place of the ones of the scene, which can be the disabled ones.</param>
  /// <param name="grading">Values in place of the ones of the scene, which can be the disabled ones.</param>
  /// <param name="air">Values in place of the ones of the scene, which can be the disabled ones.</param>
  public EffectMix(ImageEffect shown, float distance, AmbientOcclusion? occlusion = null, Bloom? bloom = null,
    Fog? fog = null, DepthOfField? focus = null, ColorGrading? grading = null, Air? air = null) {
    _fog = new Fog(FogColor, 0.08f, distance);
    _focus = new DepthOfField(distance, 3, 0.3f);
    foreach (var effect in new[] {
               ImageEffect.Fog, ImageEffect.DepthOfField, ImageEffect.ColorGrading, ImageEffect.Air
             })
      _isOn[(int)effect] = shown == effect;

    if (occlusion is { } givenOcclusion) {
      _ambientOcclusion = Choose(ImageEffect.Occlusion, givenOcclusion, AmbientOcclusion.Disabled, _ambientOcclusion);
    }

    if (bloom is { } givenBloom) { _bloom = Choose(ImageEffect.Bloom, givenBloom, Bloom.Disabled, _bloom); }

    if (fog is { } givenFog) {
      _fog = Choose(ImageEffect.Fog, givenFog, Fog.Disabled, _fog);
      _isFogGiven = IsOn(ImageEffect.Fog);
    }

    if (focus is { } givenFocus) {
      _focus = Choose(ImageEffect.DepthOfField, givenFocus, DepthOfField.Disabled, _focus);
      _isFocusGiven = IsOn(ImageEffect.DepthOfField);
    }

    if (grading is { } givenGrading) {
      _grading = Choose(ImageEffect.ColorGrading, givenGrading, ColorGrading.Disabled, _grading);
    }

    if (air is { } givenAir) { _air = Choose(ImageEffect.Air, givenAir, Air.Disabled, _air); }
  }

  /// <summary>Linear color of the fog in every scene.</summary>
  public static Vector3 FogColor => new(0.3f, 0.38f, 0.5f);

  /// <summary>Shape of the blur. It stays while the blur is off, and any values of the blur can have it.</summary>
  public BlurShape Shape { get; set; }

  /// <summary>
  ///   Starts the fog and puts the focus at the target again, because the zoom of a camera with perspective changes the
  ///   distance. Values that were given in place of the ones of the scene stay as they are.
  /// </summary>
  /// <param name="distance">Meters from the camera to what it looks at.</param>
  public void Follow(float distance) {
    if (!_isFogGiven) { _fog = _fog with { Start = distance }; }

    if (!_isFocusGiven) { _focus = _focus with { Distance = distance }; }
  }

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
      case ImageEffect.DepthOfField:
        _focus = _focus with { Strength = Move(_focus.Strength, MOST_BLUR) };
        break;
      case ImageEffect.ColorGrading:
        _gradingAmount = Move(_gradingAmount, MOST_GRADING);
        break;
      case ImageEffect.Air:
        _air = _air with { Density = Move(_air.Density, MOST_AIR) };
        break;
      default:
        throw new ArgumentOutOfRangeException(nameof(effect), effect, "There is no such effect.");
    }

    float Move(float value, float most) {
      return Math.Clamp(value + amount * most / 4, 0, most);
    }
  }

  /// <summary>Moves the top of the air up, or down when negative, in meters. It stops at the bottom.</summary>
  public void RaiseAir(float meters)
    => _air = _air with { Top = Math.Clamp(_air.Top + meters, _air.Bottom, MathF.Max(HIGHEST_AIR, _air.Top)) };

  /// <summary>Gives the effects to a frame. The renderer does no work for the ones that are off.</summary>
  public void Fill(RenderFrame frame) {
    ArgumentNullException.ThrowIfNull(frame);
    frame.AmbientOcclusion = IsOn(ImageEffect.Occlusion) ? _ambientOcclusion : AmbientOcclusion.Disabled;
    frame.Bloom = IsOn(ImageEffect.Bloom) ? _bloom : Bloom.Disabled;
    frame.Fog = IsOn(ImageEffect.Fog) ? _fog : Fog.Disabled;
    frame.DepthOfField = IsOn(ImageEffect.DepthOfField) ? _focus with { Shape = Shape } : DepthOfField.Disabled;
    frame.ColorGrading = IsOn(ImageEffect.ColorGrading) ? GetGrading() : ColorGrading.Disabled;
    frame.Air = IsOn(ImageEffect.Air) ? _air : Air.Disabled;
  }

  /// <summary>
  ///   Gives a frame the effects that need textures of their own, even while they are off, for the renderer to prepare.
  /// </summary>
  public void FillToPrepare(RenderFrame frame) {
    ArgumentNullException.ThrowIfNull(frame);
    frame.DepthOfField = _focus;
    frame.Air = _air;
  }

  /// <summary>Returns the changes of the colors by the current amount. All of them are nothing at zero.</summary>
  private ColorGrading GetGrading()
    => new(Math.Clamp(_grading.Exposure * _gradingAmount, -10, 10),
      Math.Clamp(_grading.Contrast * _gradingAmount, -1, 1),
      Math.Clamp(_grading.Saturation * _gradingAmount, -1, 1),
      _grading.Tint with { W = Math.Clamp(_grading.Tint.W * _gradingAmount, 0, 1) });

  /// <summary>Values that turn an effect off leave the ones of the scene, for when it is turned on again.</summary>
  private T Choose<T>(ImageEffect effect, T given, T disabled, T initial) where T : struct, IEquatable<T> {
    var isOn = !given.Equals(disabled);
    _isOn[(int)effect] = isOn;
    return isOn ? given : initial;
  }
}
