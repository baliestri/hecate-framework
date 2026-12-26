// Copyright (c) Bruno Sales <me@baliestri.dev>. All rights reserved.
// See the LICENSE file in the repository root for full license text.

using SDL;
using Sylphie.Input;
using Sylphie.Platform;

namespace Sylphie.Tests.Platform;

public sealed class InputMapTests {
  [Fact]
  public void EveryKeyHasExactlyOneSource()
    => Assert.Equal(Enum.GetValues<Key>(), KeyMap.Keys.Values.Order());

  [Fact]
  public void EveryPointerButtonHasExactlyOneSource()
    => Assert.Equal(Enum.GetValues<PointerButton>(), PointerButtonMap.Buttons.Values.Order());

  [Fact]
  public void EveryGamepadButtonHasExactlyOneSource()
    => Assert.Equal(Enum.GetValues<GamepadButton>(),
      GamepadMap.Buttons.Values.Concat([GamepadButton.LeftTrigger, GamepadButton.RightTrigger]).Order());

  [Fact]
  public void EveryGamepadAxisHasExactlyOneSource()
    => Assert.Equal(Enum.GetValues<GamepadAxis>(), GamepadMap.Axes.Values.Order());

  [Theory]
  [InlineData(GamepadAxis.LeftX, short.MinValue, -1)]
  [InlineData(GamepadAxis.LeftX, short.MaxValue, 1)]
  [InlineData(GamepadAxis.LeftY, short.MinValue, 1)]
  [InlineData(GamepadAxis.RightY, short.MaxValue, -1)]
  [InlineData(GamepadAxis.LeftTrigger, short.MaxValue, 1)]
  public void AxesGrowToTheRightAndToTheTop(GamepadAxis axis, short value, float expected)
    => Assert.Equal(expected, GamepadMap.GetValue(axis, value));

  [Fact]
  public void LabelsFollowTheBrand() {
    Assert.Equal("LB",
      GamepadLabels.Get(GamepadButton.LeftShoulder, default, SDL_GamepadType.SDL_GAMEPAD_TYPE_STANDARD));
    Assert.Equal("L1", GamepadLabels.Get(GamepadButton.LeftShoulder, default, SDL_GamepadType.SDL_GAMEPAD_TYPE_PS5));
    Assert.Equal("Cross", GamepadLabels.Get(GamepadButton.South,
      SDL_GamepadButtonLabel.SDL_GAMEPAD_BUTTON_LABEL_CROSS, SDL_GamepadType.SDL_GAMEPAD_TYPE_PS5));
  }
}
