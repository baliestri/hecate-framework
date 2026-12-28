// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using SDL;
using Sylphie.Input;
using Sylphie.Platform;

namespace Sylphie.Tests.Platform;

public sealed class GamepadLabelsTests {
  [Theory]
  [InlineData(SDL_GamepadType.SDL_GAMEPAD_TYPE_XBOX360, GamepadFamily.Xbox)]
  [InlineData(SDL_GamepadType.SDL_GAMEPAD_TYPE_XBOXONE, GamepadFamily.Xbox)]
  [InlineData(SDL_GamepadType.SDL_GAMEPAD_TYPE_PS3, GamepadFamily.PlayStation)]
  [InlineData(SDL_GamepadType.SDL_GAMEPAD_TYPE_PS4, GamepadFamily.PlayStation)]
  [InlineData(SDL_GamepadType.SDL_GAMEPAD_TYPE_PS5, GamepadFamily.PlayStation)]
  [InlineData(SDL_GamepadType.SDL_GAMEPAD_TYPE_NINTENDO_SWITCH_PRO, GamepadFamily.Nintendo)]
  [InlineData(SDL_GamepadType.SDL_GAMEPAD_TYPE_NINTENDO_SWITCH_JOYCON_LEFT, GamepadFamily.Nintendo)]
  [InlineData(SDL_GamepadType.SDL_GAMEPAD_TYPE_NINTENDO_SWITCH_JOYCON_RIGHT, GamepadFamily.Nintendo)]
  [InlineData(SDL_GamepadType.SDL_GAMEPAD_TYPE_NINTENDO_SWITCH_JOYCON_PAIR, GamepadFamily.Nintendo)]
  [InlineData(SDL_GamepadType.SDL_GAMEPAD_TYPE_UNKNOWN, GamepadFamily.Generic)]
  [InlineData(SDL_GamepadType.SDL_GAMEPAD_TYPE_STANDARD, GamepadFamily.Generic)]
  [InlineData(SDL_GamepadType.SDL_GAMEPAD_TYPE_GAMECUBE, GamepadFamily.Generic)]
  public void EachTypeHasItsBrand(SDL_GamepadType type, GamepadFamily expected)
    => Assert.Equal(expected, GamepadLabels.GetFamily(type));

  [Theory]
  [InlineData(GamepadFamily.Generic, "A, B, X, Y, LB, RB, LT, RT, LS, RS, Start, Back")]
  [InlineData(GamepadFamily.Xbox, "A, B, X, Y, LB, RB, LT, RT, LS, RS, Menu, View")]
  [InlineData(GamepadFamily.PlayStation, "Cross, Circle, Square, Triangle, L1, R1, L2, R2, L3, R3, Options, Create")]
  [InlineData(GamepadFamily.Nintendo, "B, A, Y, X, L, R, ZL, ZR, LS, RS, +, -")]
  public void NamesFollowTheBrand(GamepadFamily family, string expected) {
    GamepadButton[] buttons = [
      GamepadButton.South, GamepadButton.East, GamepadButton.West, GamepadButton.North, GamepadButton.LeftShoulder,
      GamepadButton.RightShoulder, GamepadButton.LeftTrigger, GamepadButton.RightTrigger, GamepadButton.LeftStick,
      GamepadButton.RightStick, GamepadButton.Start, GamepadButton.Back
    ];
    Assert.Equal(expected, string.Join(", ", buttons.Select(button => GamepadLabels.Get(button, family))));
  }

  [Theory]
  [InlineData(GamepadFamily.Generic, "L Paddle 1, L Paddle 2, R Paddle 1, R Paddle 2")]
  [InlineData(GamepadFamily.Xbox, "P3, P4, P1, P2")]
  [InlineData(GamepadFamily.PlayStation, "LB, L Fn, RB, R Fn")]
  [InlineData(GamepadFamily.Nintendo, "L SL, L SR, R SR, R SL")]
  public void PaddlesHaveTheNamesOfTheirModels(GamepadFamily family, string expected) {
    GamepadButton[] paddles = [
      GamepadButton.LeftPaddle1, GamepadButton.LeftPaddle2, GamepadButton.RightPaddle1, GamepadButton.RightPaddle2
    ];
    Assert.Equal(expected, string.Join(", ", paddles.Select(paddle => GamepadLabels.Get(paddle, family))));
  }

  [Fact]
  public void EveryButtonOfABrandHasItsOwnName() {
    foreach (var family in Enum.GetValues<GamepadFamily>()) {
      var names = Enum.GetValues<GamepadButton>().Select(button => GamepadLabels.Get(button, family)).ToArray();
      Assert.Equal(names.Length, names.Distinct(StringComparer.Ordinal).Count());
      Assert.All(names, name => Assert.False(string.IsNullOrWhiteSpace(name)));
    }
  }
}
