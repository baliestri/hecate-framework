// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Sylphie.Input;
using Sylphie.UI;

namespace Prototype.Hd2d;

/// <summary>
///   What the player can do, and what triggers it. The arrows, <c>Enter</c>, and the buttons at the bottom and at the
///   right of the controller belong to the panel, and so does the left stick while the panel is visible.
/// </summary>
public static class ShowcaseActions {
  /// <summary>Meters of zoom in each second, with the stick at its end.</summary>
  private const float ZOOM_SPEED = 8;

  private readonly static ActionMap _map = new("Showcase");

  /// <summary>Walks, in the directions of the screen.</summary>
  public readonly static StickAction Walk = _map.Stick("Walk", StickBinding.Buttons(Key.W, Key.S, Key.A, Key.D),
    StickBinding.Stick(GamepadStick.Left));

  /// <summary>Brings the camera closer, or takes it away.</summary>
  public readonly static AxisAction Zoom =
    _map.Axis("Zoom", AxisBinding.Wheel, AxisBinding.Gamepad(GamepadAxis.RightY, ZOOM_SPEED));

  /// <summary>Turns the camera to one side.</summary>
  public readonly static ButtonAction TurnLeft = _map.Button("TurnLeft", Key.Q, GamepadButton.LeftShoulder);

  /// <summary>Turns the camera to the other side.</summary>
  public readonly static ButtonAction TurnRight = _map.Button("TurnRight", Key.E, GamepadButton.RightShoulder);

  /// <summary>Goes from the day to the night, and back.</summary>
  public readonly static ButtonAction Light = _map.Button("Light", Key.L);

  /// <summary>Starts the rain, or stops it.</summary>
  public readonly static ButtonAction Rain = _map.Button("Rain", Key.R);

  /// <summary>Goes from one camera to the other.</summary>
  public readonly static ButtonAction Camera = _map.Button("Camera", Key.K);

  /// <summary>Shows or hides the panel.</summary>
  public readonly static ButtonAction Panel = _map.Button("Panel", Key.F1, GamepadButton.Start);

  /// <summary>Stops the time, or lets it go on.</summary>
  public readonly static ButtonAction Pause = _map.Button("Pause", Key.Space, GamepadButton.North);

  /// <summary>Closes the showcase while the panel is hidden. With the panel, the key arrives through it.</summary>
  public readonly static ButtonAction Quit = _map.Button("Quit", Key.Escape);

  /// <summary>Returns the input of the player, with the actions already active.</summary>
  public static PlayerInput CreatePlayer(InputState state) {
    var player = new PlayerInput(state, _map, InterfaceActions.Map);
    player.Activate(_map);
    return player;
  }
}
