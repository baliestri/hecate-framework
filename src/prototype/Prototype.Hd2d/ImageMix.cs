// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Sylphie.Assets;
using Sylphie.Graphics;

namespace Prototype.Hd2d;

/// <summary>The effects of the image that are on, and how strong they are. All of them start on.</summary>
public sealed class ImageMix {
  /// <summary>Greatest <see cref="Bloom" /> and <see cref="Fog" />.</summary>
  public const float MOST = 2;

  /// <summary>Least height of the village with large pixels, in pixels.</summary>
  private const int LARGE_HEIGHT = 360;

  private readonly bool[] _isOff = new bool[Enum.GetValues<ImageEffect>().Length];

  /// <summary>Strength of the glow, where 1 is the one of the <see cref="Looks" />.</summary>
  public float Bloom { get; set; } = 1;

  /// <summary>Density of the fog, where 1 is the one of the <see cref="Looks" />.</summary>
  public float Fog { get; set; } = 1;

  /// <summary>Size of the pixels of the village.</summary>
  public PixelSize Pixels { get; set; }

  /// <summary>Whether an effect is on.</summary>
  public bool IsOn(ImageEffect effect)
    => !_isOff[(int)effect];

  /// <summary>Turns an effect on or off. The renderer does no work for the ones that are off.</summary>
  public void Set(ImageEffect effect, bool isOn)
    => _isOff[(int)effect] = !isOn;

  /// <summary>Gives the effects to a frame.</summary>
  /// <param name="frame">Frame to change.</param>
  /// <param name="look">Values of the moment.</param>
  /// <param name="distance">
  ///   Meters from the camera to what it follows, which the zoom of a camera with perspective changes.
  /// </param>
  public void Fill(RenderFrame frame, in Look look, float distance) {
    ArgumentNullException.ThrowIfNull(frame);
    frame.AmbientOcclusion = IsOn(ImageEffect.Occlusion) ? look.Occlusion : AmbientOcclusion.Disabled;
    frame.Bloom = IsOn(ImageEffect.Bloom)
      ? look.Bloom with { Strength = look.Bloom.Strength * Bloom }
      : Sylphie.Graphics.Bloom.Disabled;
    frame.Fog = IsOn(ImageEffect.Fog)
      ? look.Fog with { Density = look.Fog.Density * Fog, Start = distance + look.Fog.Start }
      : Sylphie.Graphics.Fog.Disabled;
    frame.Air = IsOn(ImageEffect.Air) ? look.Air : Air.Disabled;
    frame.DepthOfField = IsOn(ImageEffect.Focus)
      ? look.Focus with { Distance = distance + look.Focus.Distance }
      : DepthOfField.Disabled;
    frame.ColorGrading = IsOn(ImageEffect.Colors) ? look.Colors : ColorGrading.Disabled;
    frame.Resolution = GetResolution();
  }

  /// <summary>
  ///   Gives a frame everything that needs textures of its own, even what is off, for the renderer to prepare.
  /// </summary>
  public void FillToPrepare(RenderFrame frame, in Look look, float distance) {
    ArgumentNullException.ThrowIfNull(frame);
    frame.Air = look.Air;
    frame.DepthOfField = look.Focus with { Distance = distance + look.Focus.Distance };
    frame.Resolution = GetResolution();
  }

  private SceneResolution GetResolution()
    => Pixels switch {
      PixelSize.Half => SceneResolution.FromScale(0.5f),
      PixelSize.Large => SceneResolution.FromHeight(LARGE_HEIGHT, ImageFilter.Nearest),
      var _ => SceneResolution.Window
    };
}
