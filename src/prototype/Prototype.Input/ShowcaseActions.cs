// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Sylphie.Input;
using Sylphie.UI;

namespace Prototype.Input;

/// <summary>Every action of the showcase.</summary>
public static class ShowcaseActions {
  /// <summary>Returns the input of the player, with the actions of the piece already active.</summary>
  public static PlayerInput CreatePlayer(InputState state) {
    var player = new PlayerInput(state, GeneralActions.Map, PieceActions.Map, InterfaceActions.Map);
    player.Activate(GeneralActions.Map);
    player.Activate(PieceActions.Map);
    return player;
  }
}
