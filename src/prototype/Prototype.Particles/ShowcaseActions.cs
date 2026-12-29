// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Sylphie.Input;
using Sylphie.UI;

namespace Prototype.Particles;

/// <summary>
///   Shortcuts of the showcase. The arrows, <c>Enter</c>, the left stick, and the buttons at the bottom and at the right
///   of the controller belong to the panel.
/// </summary>
public static class ShowcaseActions {
  private readonly static ActionMap _map = new("Showcase");

  /// <summary>Shows or hides the panel.</summary>
  public readonly static ButtonAction Panel = _map.Button("Panel", Key.F1, GamepadButton.Start);

  /// <summary>Stops the emitters, or starts them again.</summary>
  public readonly static ButtonAction Emitters = _map.Button("Emitters", Key.T, GamepadButton.West);

  /// <summary>Stops the time, or lets it go on.</summary>
  public readonly static ButtonAction Pause = _map.Button("Pause", Key.Space, GamepadButton.North);

  /// <summary>Goes to the next light.</summary>
  public readonly static ButtonAction Light = _map.Button("Light", Key.L);

  /// <summary>Shows the image, or only the colors.</summary>
  public readonly static ButtonAction Image = _map.Button("Image", Key.I);

  /// <summary>Turns the camera to one side.</summary>
  public readonly static ButtonAction TurnLeft = _map.Button("TurnLeft", Key.Q, GamepadButton.LeftShoulder);

  /// <summary>Turns the camera to the other side.</summary>
  public readonly static ButtonAction TurnRight = _map.Button("TurnRight", Key.E, GamepadButton.RightShoulder);

  /// <summary>Closes the showcase while the panel is hidden. With the panel, the key arrives through it.</summary>
  public readonly static ButtonAction Quit = _map.Button("Quit", Key.Escape);

  /// <summary>Returns the input of the player, with the shortcuts already active.</summary>
  public static PlayerInput CreatePlayer(InputState state) {
    var player = new PlayerInput(state, _map, InterfaceActions.Map);
    player.Activate(_map);
    return player;
  }
}
