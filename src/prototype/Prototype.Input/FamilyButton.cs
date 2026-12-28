// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Sylphie.Input;
using Sylphie.UI;

namespace Prototype.Input;

/// <summary>Button that lets the player choose the symbols of the controller.</summary>
public static class FamilyButton {
  private const float WIDTH = 260;

  /// <summary>
  ///   Composes the button. It goes to the next family, and after the last one back to the one of the controller.
  /// </summary>
  public static Element Compose(PlayerInput player)
    => Sylphie.UI.Compose
      .Button(Bind.EachFrame(() => $"Symbols: {player.PreferredGamepadFamily?.ToString() ?? "Automatic"}"),
        () => Change(player)).Style(ShowcaseTheme.Button).Width(WIDTH);

  private static void Change(PlayerInput player) {
    GamepadFamily?[] choices = [null, .. Enum.GetValues<GamepadFamily>()];
    player.PreferredGamepadFamily =
      choices[(Array.IndexOf(choices, player.PreferredGamepadFamily) + 1) % choices.Length];
  }
}
