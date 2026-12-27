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
  public void EveryKeyThatTypesHasItsOwnScanCode() {
    Key[] typing = [
      .. Enum.GetValues<Key>().Where(key => key is >= Key.A and <= Key.Digit9 or >= Key.Grave and <= Key.IntlRo)
    ];
    Assert.Equal(typing, KeyLabels.ScanCodes.Keys.Order());
    Assert.Equal(typing.Length, KeyLabels.ScanCodes.Values.Distinct().Count());
    Assert.Equal(0x13u, KeyLabels.ScanCodes[Key.R]);
    Assert.Equal(0x35u, KeyLabels.ScanCodes[Key.Slash]);
  }

  [Theory]
  [InlineData('R', "\uFFFD", "R")]
  [InlineData('I', "í", "I")]
  [InlineData('R', "r", "R")]
  [InlineData('.', "\uFFFD", ".")]
  [InlineData('´', "\uFFFD", "´")]
  public void AnAccentPendingInAnotherProgramDoesNotChangeALabel(char character, string name, string expected)
    => Assert.Equal(expected, KeyLabels.Get(character, name));

  [Theory]
  [InlineData('Ç', "Ç", "Ç")]
  [InlineData('é', "é", "é")]
  [InlineData('A', "Ф", "Ф")]
  [InlineData('A', "ф", "Ф")]
  [InlineData('Ж', "Ж", "Ж")]
  [InlineData('i', "i", "i")]
  [InlineData('\0', "Menu", "Menu")]
  public void LabelsFollowTheLayout(char character, string name, string expected)
    => Assert.Equal(expected, KeyLabels.Get(character, name));

  [Fact]
  public void LabelsFollowTheBrand() {
    Assert.Equal("LB",
      GamepadLabels.Get(GamepadButton.LeftShoulder, default, SDL_GamepadType.SDL_GAMEPAD_TYPE_STANDARD));
    Assert.Equal("L1", GamepadLabels.Get(GamepadButton.LeftShoulder, default, SDL_GamepadType.SDL_GAMEPAD_TYPE_PS5));
    Assert.Equal("Cross", GamepadLabels.Get(GamepadButton.South,
      SDL_GamepadButtonLabel.SDL_GAMEPAD_BUTTON_LABEL_CROSS, SDL_GamepadType.SDL_GAMEPAD_TYPE_PS5));
  }
}
