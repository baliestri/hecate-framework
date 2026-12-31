// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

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
    Amount = new Signal<float>(options.Particles / 100f);
  }

  /// <summary>Whether it is night.</summary>
  public Signal<bool> IsNight { get; }

  /// <summary>Whether it rains.</summary>
  public Signal<bool> IsRaining { get; }

  /// <summary>How many particles are born, as in <see cref="VillageEffects.Amount" />.</summary>
  public Signal<float> Amount { get; }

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

    if (player.WasPressed(ShowcaseActions.Pause)) { IsStopped.Value = !IsStopped.Value; }

    camera.Turn((player.WasPressed(ShowcaseActions.TurnRight) ? 1 : 0) -
                (player.WasPressed(ShowcaseActions.TurnLeft) ? 1 : 0));
    if (!isPointerTaken) { camera.Zoom(player.Read(ShowcaseActions.Zoom)); }
  }

  /// <summary>Gives the choices to the village.</summary>
  public void Apply(VillageStage stage) {
    ArgumentNullException.ThrowIfNull(stage);
    (stage.IsNight, stage.Effects.IsRaining, stage.Effects.Amount) = (IsNight.Value, IsRaining.Value, Amount.Value);
  }
}
