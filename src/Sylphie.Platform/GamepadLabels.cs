// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using SDL;
using Sylphie.Input;

namespace Sylphie.Platform;

/// <summary>Names that are printed on controllers. They are the usual ones of a brand, and not of each model.</summary>
internal static class GamepadLabels {
  /// <summary>Returns the brand of a type of controller.</summary>
  internal static GamepadFamily GetFamily(SDL_GamepadType type)
    => type switch {
      SDL_GamepadType.SDL_GAMEPAD_TYPE_XBOX360 or SDL_GamepadType.SDL_GAMEPAD_TYPE_XBOXONE => GamepadFamily.Xbox,
      SDL_GamepadType.SDL_GAMEPAD_TYPE_PS3 or SDL_GamepadType.SDL_GAMEPAD_TYPE_PS4
        or SDL_GamepadType.SDL_GAMEPAD_TYPE_PS5 => GamepadFamily.PlayStation,
      SDL_GamepadType.SDL_GAMEPAD_TYPE_NINTENDO_SWITCH_PRO
        or SDL_GamepadType.SDL_GAMEPAD_TYPE_NINTENDO_SWITCH_JOYCON_LEFT
        or SDL_GamepadType.SDL_GAMEPAD_TYPE_NINTENDO_SWITCH_JOYCON_RIGHT
        or SDL_GamepadType.SDL_GAMEPAD_TYPE_NINTENDO_SWITCH_JOYCON_PAIR => GamepadFamily.Nintendo,
      var _ => GamepadFamily.Generic
    };

  /// <summary>Returns the name of a button in a brand.</summary>
  internal static string Get(GamepadButton button, GamepadFamily family)
    => family switch {
      GamepadFamily.Xbox => GetXbox(button),
      GamepadFamily.PlayStation => GetPlayStation(button),
      GamepadFamily.Nintendo => GetNintendo(button),
      var _ => GetGeneric(button)
    } ?? button.ToString();

  /// <summary>
  ///   Most of the other brands copy the names of Xbox, but not in the middle and behind, where each model has its own.
  /// </summary>
  private static string? GetGeneric(GamepadButton button)
    => button switch {
      GamepadButton.Start or GamepadButton.Back => null,
      GamepadButton.LeftPaddle1 => "L Paddle 1",
      GamepadButton.LeftPaddle2 => "L Paddle 2",
      GamepadButton.RightPaddle1 => "R Paddle 1",
      GamepadButton.RightPaddle2 => "R Paddle 2",
      var _ => GetXbox(button)
    };

  private static string? GetXbox(GamepadButton button)
    => button switch {
      GamepadButton.South => "A",
      GamepadButton.East => "B",
      GamepadButton.West => "X",
      GamepadButton.North => "Y",
      GamepadButton.LeftShoulder => "LB",
      GamepadButton.RightShoulder => "RB",
      GamepadButton.LeftTrigger => "LT",
      GamepadButton.RightTrigger => "RT",
      GamepadButton.LeftStick => "LS",
      GamepadButton.RightStick => "RS",
      GamepadButton.Start => "Menu",
      GamepadButton.Back => "View",
      GamepadButton.LeftPaddle1 => "P3",
      GamepadButton.LeftPaddle2 => "P4",
      GamepadButton.RightPaddle1 => "P1",
      GamepadButton.RightPaddle2 => "P2",
      var _ => null
    };

  private static string? GetPlayStation(GamepadButton button)
    => button switch {
      GamepadButton.South => "Cross",
      GamepadButton.East => "Circle",
      GamepadButton.West => "Square",
      GamepadButton.North => "Triangle",
      GamepadButton.LeftShoulder => "L1",
      GamepadButton.RightShoulder => "R1",
      GamepadButton.LeftTrigger => "L2",
      GamepadButton.RightTrigger => "R2",
      GamepadButton.LeftStick => "L3",
      GamepadButton.RightStick => "R3",
      GamepadButton.Start => "Options",
      GamepadButton.Back => "Create",
      GamepadButton.LeftPaddle1 => "LB",
      GamepadButton.LeftPaddle2 => "L Fn",
      GamepadButton.RightPaddle1 => "RB",
      GamepadButton.RightPaddle2 => "R Fn",
      var _ => null
    };

  private static string? GetNintendo(GamepadButton button)
    => button switch {
      GamepadButton.South => "B",
      GamepadButton.East => "A",
      GamepadButton.West => "Y",
      GamepadButton.North => "X",
      GamepadButton.LeftShoulder => "L",
      GamepadButton.RightShoulder => "R",
      GamepadButton.LeftTrigger => "ZL",
      GamepadButton.RightTrigger => "ZR",
      GamepadButton.LeftStick => "LS",
      GamepadButton.RightStick => "RS",
      GamepadButton.Start => "+",
      GamepadButton.Back => "-",
      GamepadButton.LeftPaddle1 => "L SL",
      GamepadButton.LeftPaddle2 => "L SR",
      GamepadButton.RightPaddle1 => "R SR",
      GamepadButton.RightPaddle2 => "R SL",
      var _ => null
    };
}
