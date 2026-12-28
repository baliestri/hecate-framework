// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using SDL;
using Sylphie.Input;

namespace Sylphie.Platform;

internal static class GamepadMap {
  internal static IReadOnlyDictionary<SDL_GamepadButton, GamepadButton> Buttons { get; } =
    new Dictionary<SDL_GamepadButton, GamepadButton> {
      [SDL_GamepadButton.SDL_GAMEPAD_BUTTON_SOUTH] = GamepadButton.South,
      [SDL_GamepadButton.SDL_GAMEPAD_BUTTON_EAST] = GamepadButton.East,
      [SDL_GamepadButton.SDL_GAMEPAD_BUTTON_WEST] = GamepadButton.West,
      [SDL_GamepadButton.SDL_GAMEPAD_BUTTON_NORTH] = GamepadButton.North,
      [SDL_GamepadButton.SDL_GAMEPAD_BUTTON_DPAD_UP] = GamepadButton.DpadUp,
      [SDL_GamepadButton.SDL_GAMEPAD_BUTTON_DPAD_DOWN] = GamepadButton.DpadDown,
      [SDL_GamepadButton.SDL_GAMEPAD_BUTTON_DPAD_LEFT] = GamepadButton.DpadLeft,
      [SDL_GamepadButton.SDL_GAMEPAD_BUTTON_DPAD_RIGHT] = GamepadButton.DpadRight,
      [SDL_GamepadButton.SDL_GAMEPAD_BUTTON_LEFT_SHOULDER] = GamepadButton.LeftShoulder,
      [SDL_GamepadButton.SDL_GAMEPAD_BUTTON_RIGHT_SHOULDER] = GamepadButton.RightShoulder,
      [SDL_GamepadButton.SDL_GAMEPAD_BUTTON_LEFT_STICK] = GamepadButton.LeftStick,
      [SDL_GamepadButton.SDL_GAMEPAD_BUTTON_RIGHT_STICK] = GamepadButton.RightStick,
      [SDL_GamepadButton.SDL_GAMEPAD_BUTTON_START] = GamepadButton.Start,
      [SDL_GamepadButton.SDL_GAMEPAD_BUTTON_BACK] = GamepadButton.Back,
      [SDL_GamepadButton.SDL_GAMEPAD_BUTTON_LEFT_PADDLE1] = GamepadButton.LeftPaddle1,
      [SDL_GamepadButton.SDL_GAMEPAD_BUTTON_LEFT_PADDLE2] = GamepadButton.LeftPaddle2,
      [SDL_GamepadButton.SDL_GAMEPAD_BUTTON_RIGHT_PADDLE1] = GamepadButton.RightPaddle1,
      [SDL_GamepadButton.SDL_GAMEPAD_BUTTON_RIGHT_PADDLE2] = GamepadButton.RightPaddle2
    };

  internal static IReadOnlyDictionary<SDL_GamepadAxis, GamepadAxis> Axes { get; } =
    new Dictionary<SDL_GamepadAxis, GamepadAxis> {
      [SDL_GamepadAxis.SDL_GAMEPAD_AXIS_LEFTX] = GamepadAxis.LeftX,
      [SDL_GamepadAxis.SDL_GAMEPAD_AXIS_LEFTY] = GamepadAxis.LeftY,
      [SDL_GamepadAxis.SDL_GAMEPAD_AXIS_RIGHTX] = GamepadAxis.RightX,
      [SDL_GamepadAxis.SDL_GAMEPAD_AXIS_RIGHTY] = GamepadAxis.RightY,
      [SDL_GamepadAxis.SDL_GAMEPAD_AXIS_LEFT_TRIGGER] = GamepadAxis.LeftTrigger,
      [SDL_GamepadAxis.SDL_GAMEPAD_AXIS_RIGHT_TRIGGER] = GamepadAxis.RightTrigger
    };

  /// <summary>Converts a position from SDL, where Y grows to the bottom and the ends are not symmetric.</summary>
  internal static float GetValue(GamepadAxis axis, short value) {
    var position = MathF.Max(value / (float)short.MaxValue, -1);
    return axis is GamepadAxis.LeftY or GamepadAxis.RightY ? -position : position;
  }
}
