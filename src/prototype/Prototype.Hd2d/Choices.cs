// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Collections.Immutable;
using Sylphie.Core;
using Sylphie.Engine;
using Sylphie.Input;

namespace Prototype.Hd2d;

/// <summary>What the player chose to see, which the shortcuts and the panel change in the same way.</summary>
/// <remarks>It has signals so that the panel only changes with them.</remarks>
public sealed class Choices {
  /// <summary>Starts with what the command line asked for.</summary>
  public Choices(in VillageOptions options) {
    IsNight = new Signal<bool>(options.IsNight);
    IsRaining = new Signal<bool>(options.IsRaining);
    HasPerspective = new Signal<bool>(options.HasPerspective);
    Amount = new Signal<float>(options.Particles / 100f);
    var chosen = options.Effects;
    Effects = [.. Enum.GetValues<ImageEffect>().Select(effect => new Signal<bool>(chosen.Contains(effect)))];
    (Bloom, Fog) = (new Signal<float>(options.Bloom / 100f), new Signal<float>(options.Fog / 100f));
    Pixels = new Signal<PixelSize>(options.Pixels);
  }

  /// <summary>Whether it is night.</summary>
  public Signal<bool> IsNight { get; }

  /// <summary>Whether it rains.</summary>
  public Signal<bool> IsRaining { get; }

  /// <summary>Whether what is far looks smaller, as in <see cref="VillageCamera.HasPerspective" />.</summary>
  public Signal<bool> HasPerspective { get; }

  /// <summary>How many particles are born, as in <see cref="VillageEffects.Amount" />.</summary>
  public Signal<float> Amount { get; }

  /// <summary>Whether each effect of the image is on, in the order of <see cref="ImageEffect" />.</summary>
  public ImmutableArray<Signal<bool>> Effects { get; }

  /// <summary>Strength of the glow, as in <see cref="ImageMix.Bloom" />.</summary>
  public Signal<float> Bloom { get; }

  /// <summary>Density of the fog, as in <see cref="ImageMix.Fog" />.</summary>
  public Signal<float> Fog { get; }

  /// <summary>Size of the pixels of the village.</summary>
  public Signal<PixelSize> Pixels { get; }

  /// <summary>Whether the time of the village is stopped. The camera does not follow it.</summary>
  public Signal<bool> IsStopped { get; } = new(false);

  /// <summary>Does what the shortcuts say, except for walking.</summary>
  /// <param name="player">Input of the player.</param>
  /// <param name="camera">Camera that sees the village.</param>
  /// <param name="isPointerTaken">Whether the pointer is over the panel, so that its wheel is not for the camera.</param>
  public void Respond(PlayerInput player, ICamera camera, bool isPointerTaken) {
    ArgumentNullException.ThrowIfNull(player);
    ArgumentNullException.ThrowIfNull(camera);
    if (player.WasPressed(ShowcaseActions.Light)) { IsNight.Value = !IsNight.Value; }

    if (player.WasPressed(ShowcaseActions.Rain)) { IsRaining.Value = !IsRaining.Value; }

    if (player.WasPressed(ShowcaseActions.Camera)) { HasPerspective.Value = !HasPerspective.Value; }

    if (player.WasPressed(ShowcaseActions.Pause)) { IsStopped.Value = !IsStopped.Value; }

    camera.Turn((player.WasPressed(ShowcaseActions.TurnRight) ? 1 : 0) -
                (player.WasPressed(ShowcaseActions.TurnLeft) ? 1 : 0));
    if (!isPointerTaken) { camera.Zoom(player.Read(ShowcaseActions.Zoom)); }
  }

  /// <summary>Gives the choices to the village and to its camera.</summary>
  public void Apply(VillageStage stage, VillageCamera camera) {
    ArgumentNullException.ThrowIfNull(stage);
    ArgumentNullException.ThrowIfNull(camera);
    camera.HasPerspective = HasPerspective.Value;
    (stage.IsNight, stage.Effects.IsRaining, stage.Effects.Amount) = (IsNight.Value, IsRaining.Value, Amount.Value);
    for (var index = 0; index < Effects.Length; index++) stage.Image.Set((ImageEffect)index, Effects[index].Value);

    (stage.Image.Bloom, stage.Image.Fog, stage.Image.Pixels) = (Bloom.Value, Fog.Value, Pixels.Value);
  }
}
