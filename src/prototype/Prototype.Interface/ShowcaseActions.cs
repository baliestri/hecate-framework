// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Sylphie.Input;
using Sylphie.UI;

namespace Prototype.Interface;

/// <summary>Input of the showcase. The interface brings almost every action that it needs.</summary>
public static class ShowcaseActions {
  private readonly static ActionMap _map = new("Showcase");

  /// <summary>Removes the row where the player is.</summary>
  public readonly static ButtonAction Remove = _map.Button("Remove", Key.Delete, GamepadButton.North);

  /// <summary>Returns the input of the player, with the action of the showcase already active.</summary>
  public static PlayerInput CreatePlayer(InputState state) {
    var player = new PlayerInput(state, _map, InterfaceActions.Map, InterfaceActions.DragMap, InterfaceActions.TextMap);
    player.Activate(_map);
    return player;
  }
}
