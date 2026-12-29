// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Sylphie.Input;
using Sylphie.UI;

namespace Prototype.Audio;

/// <summary>Input of the showcase. The arrows and the left stick belong to the interface.</summary>
public static class ShowcaseActions {
  private readonly static ActionMap _map = new("Floor");

  /// <summary>Moves the disc.</summary>
  public readonly static StickAction Move = _map.Stick("Move", StickBinding.Buttons(Key.W, Key.S, Key.A, Key.D),
    StickBinding.Stick(GamepadStick.Right));

  /// <summary>Turns the camera to one side.</summary>
  public readonly static ButtonAction TurnLeft = _map.Button("TurnLeft", Key.Q, GamepadButton.LeftShoulder);

  /// <summary>Turns the camera to the other side.</summary>
  public readonly static ButtonAction TurnRight = _map.Button("TurnRight", Key.E, GamepadButton.RightShoulder);

  /// <summary>Returns the input of the player, with the actions of the floor already active.</summary>
  public static PlayerInput CreatePlayer(InputState state) {
    var player = new PlayerInput(state, _map, InterfaceActions.Map);
    player.Activate(_map);
    return player;
  }
}
