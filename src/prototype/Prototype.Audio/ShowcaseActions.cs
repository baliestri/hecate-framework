// Copyright (c) Bruno Sales <me@baliestri.dev>. All rights reserved.
// See the LICENSE file in the repository root for full license text.

using Sylphie.Input;
using Sylphie.UI;

namespace Prototype.Audio;

/// <summary>Input of the showcase. The interface brings every action that it needs.</summary>
public static class ShowcaseActions {
  /// <summary>Returns the input of the player.</summary>
  public static PlayerInput CreatePlayer(InputState state)
    => new(state, InterfaceActions.Map);
}
