// Copyright (c) Bruno Sales <me@baliestri.dev>. All rights reserved.
// See the LICENSE file in the repository root for full license text.

using SDL;
using Sylphie.Input;

namespace Sylphie.Platform;

/// <summary>Names that are printed on controllers.</summary>
internal static class GamepadLabels {
  /// <summary>Returns the name of a button in a type of controller. Label is what SDL knows about it.</summary>
  internal static string Get(GamepadButton button, SDL_GamepadButtonLabel label, SDL_GamepadType type)
    => label switch {
      SDL_GamepadButtonLabel.SDL_GAMEPAD_BUTTON_LABEL_A => "A",
      SDL_GamepadButtonLabel.SDL_GAMEPAD_BUTTON_LABEL_B => "B",
      SDL_GamepadButtonLabel.SDL_GAMEPAD_BUTTON_LABEL_X => "X",
      SDL_GamepadButtonLabel.SDL_GAMEPAD_BUTTON_LABEL_Y => "Y",
      SDL_GamepadButtonLabel.SDL_GAMEPAD_BUTTON_LABEL_CROSS => "Cross",
      SDL_GamepadButtonLabel.SDL_GAMEPAD_BUTTON_LABEL_CIRCLE => "Circle",
      SDL_GamepadButtonLabel.SDL_GAMEPAD_BUTTON_LABEL_SQUARE => "Square",
      SDL_GamepadButtonLabel.SDL_GAMEPAD_BUTTON_LABEL_TRIANGLE => "Triangle",
      var _ => GetFront(button, type) ?? button.ToString()
    };

  private static string? GetFront(GamepadButton button, SDL_GamepadType type) {
    var names = type switch {
      SDL_GamepadType.SDL_GAMEPAD_TYPE_PS3 or SDL_GamepadType.SDL_GAMEPAD_TYPE_PS4
        or SDL_GamepadType.SDL_GAMEPAD_TYPE_PS5 => ("L1", "R1", "L2", "R2"),
      SDL_GamepadType.SDL_GAMEPAD_TYPE_NINTENDO_SWITCH_PRO
        or SDL_GamepadType.SDL_GAMEPAD_TYPE_NINTENDO_SWITCH_JOYCON_PAIR => ("L", "R", "ZL", "ZR"),
      var _ => ("LB", "RB", "LT", "RT")
    };
    return button switch {
      GamepadButton.LeftShoulder => names.Item1,
      GamepadButton.RightShoulder => names.Item2,
      GamepadButton.LeftTrigger => names.Item3,
      GamepadButton.RightTrigger => names.Item4,
      var _ => null
    };
  }
}
