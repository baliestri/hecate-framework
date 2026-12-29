// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Sylphie.Core;
using Sylphie.Engine;
using Sylphie.Graphics;
using Sylphie.Input;

namespace Prototype.Particles;

/// <summary>What the player chose to see, which the shortcuts and the panel change in the same way.</summary>
/// <remarks>It has signals so that the panel only changes with them.</remarks>
public sealed class Playground {
  private readonly SceneLight? _chosenLight;
  private readonly int _count;
  private readonly MeshId[] _meshes;

  /// <summary>Starts with what the command line asked for.</summary>
  /// <param name="meshes">The meshes of <see cref="Shapes.CreateAll" />, in the same order.</param>
  /// <param name="options">What was asked for.</param>
  public Playground(IReadOnlyList<MeshId> meshes, in ParticleOptions options) {
    (_meshes, _count, _chosenLight) = ([.. meshes], options.Count, options.Light);
    Preset = new Signal<ParticlePreset>(options.Preset);
    Light = new Signal<SceneLight>(GetLight(options.Preset));
    Camera.Zoom(options.Zoom + ParticleStage.GetDefaultZoom(options.Preset));
    Camera.Turn(options.Turns);
    Camera.Update(options.Turns * OrbitCamera.TURN_SECONDS + 2); // Enough to finish the turns and the zoom.
    Stage = CreateStage();
  }

  /// <summary>Every preset, in the order of the keys.</summary>
  public static IReadOnlyList<ParticlePreset> Presets { get; } = Enum.GetValues<ParticlePreset>();

  /// <summary>Every light, in the order of the key that changes it.</summary>
  public static IReadOnlyList<SceneLight> Lights { get; } = Enum.GetValues<SceneLight>();

  /// <summary>Where the scene is seen from.</summary>
  public OrbitCamera Camera { get; } = new() { Target = new Vector3(0, 1.4f, 0) };

  /// <summary>The emitters and the shapes of the current preset.</summary>
  public ParticleStage Stage { get; private set; }

  /// <summary>Current preset. <see cref="Show" /> changes it.</summary>
  public Signal<ParticlePreset> Preset { get; }

  /// <summary>Current light.</summary>
  public Signal<SceneLight> Light { get; }

  /// <summary>How many particles are born, where 1 is what the effects say. <see cref="ChangeRate" /> changes it.</summary>
  public Signal<float> Rate { get; } = new(1);

  /// <summary>How fast the time of the scene goes. The camera does not follow it.</summary>
  public Signal<float> Speed { get; } = new(1);

  /// <summary>Whether the time of the scene is stopped.</summary>
  public Signal<bool> IsPaused { get; } = new(false);

  /// <summary>Whether the emitters are stopped. <see cref="Toggle" /> changes it.</summary>
  public Signal<bool> IsStopped { get; } = new(false);

  /// <summary>Changes the preset, and the light to the one that suits it. The rate and the speed stay.</summary>
  public void Show(ParticlePreset preset) {
    Camera.Zoom(ParticleStage.GetDefaultZoom(preset) - ParticleStage.GetDefaultZoom(Preset.Value));
    Preset.Value = preset;
    Light.Value = GetLight(preset);
    Stage = CreateStage();
    IsStopped.Value = false;
  }

  /// <summary>Changes how many particles are born, which creates the emitters again.</summary>
  public void ChangeRate(float rate) {
    if (rate.Equals(Rate.Value)) { return; }

    Stage.ChangeRate(rate);
    Rate.Value = rate;
  }

  /// <summary>Stops the emitters, whose particles go on to the end, or starts them again.</summary>
  public void Toggle() {
    Stage.Toggle();
    IsStopped.Value = Stage.IsStopped;
  }

  /// <summary>Starts the emitters from the beginning, and changes nothing else.</summary>
  public void Restart() {
    Stage.Restart();
    IsStopped.Value = false;
  }

  /// <summary>Does what the shortcuts say.</summary>
  /// <param name="player">Input of the player.</param>
  /// <param name="isPointerTaken">Whether the pointer is over the panel, so that its wheel is not for the camera.</param>
  public void Respond(PlayerInput player, bool isPointerTaken) {
    ArgumentNullException.ThrowIfNull(player);
    for (var index = 0; index < Presets.Count; index++)
      if (player.State.WasPressed(Key.Digit1 + index)) { Show(Presets[index]); }

    if (player.WasPressed(ShowcaseActions.Light)) {
      Light.Value = Lights[((int)Light.Value + 1) % Lights.Count];
    }

    if (player.WasPressed(ShowcaseActions.Emitters)) { Toggle(); }

    if (player.WasPressed(ShowcaseActions.Pause)) { IsPaused.Value = !IsPaused.Value; }

    if (player.WasPressed(ShowcaseActions.TurnLeft)) { Camera.Turn(-1); }

    if (player.WasPressed(ShowcaseActions.TurnRight)) { Camera.Turn(1); }

    if (!isPointerTaken) { Camera.Zoom(player.State.Wheel); }
  }

  /// <summary>Advances the emitters, unless the time is stopped.</summary>
  public void Update(float seconds) {
    Stage.Viewer = Camera.Direction;
    if (!IsPaused.Value) { Stage.Update(seconds * Speed.Value); }
  }

  /// <summary>Fills an empty frame with everything but the particles.</summary>
  /// <param name="frame">Frame to fill.</param>
  /// <param name="aspect">Width of the window divided by its height.</param>
  public void FillScene(RenderFrame frame, float aspect) {
    ArgumentNullException.ThrowIfNull(frame);
    frame.View = Camera.View;
    frame.Projection = Camera.GetProjection(aspect);
    Stage.FillScene(frame, Light.Value);
  }

  private SceneLight GetLight(ParticlePreset preset)
    => _chosenLight ?? ParticleStage.GetDefaultLight(preset);

  private ParticleStage CreateStage()
    => new(_meshes, Preset.Value, _count, Rate.Value) { Viewer = Camera.Direction };
}
