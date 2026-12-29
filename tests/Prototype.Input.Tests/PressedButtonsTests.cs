// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Sylphie.Input;

namespace Prototype.Input.Tests;

public sealed class PressedButtonsTests {
  private readonly PlayerInput _player = ShowcaseActions.CreatePlayer(new InputState());
  private readonly PressedButtons _pressed;

  public PressedButtonsTests()
    => _pressed = new PressedButtons(_player, (button, family) => $"{family} {button}");

  [Fact]
  public void ListsWhatIsDownInEveryDevice() {
    Assert.Equal(PressedButtons.NONE, _pressed.Describe());
    _player.State.SetGamepad(true, GamepadFamily.Xbox);
    _player.State.SetKey(Key.W, true);
    _player.State.SetButton(PointerButton.Left, true);
    _player.State.SetButton(GamepadButton.South, true);
    Assert.Equal("Xbox Key.W, Xbox Pointer.Left, Xbox Gamepad.South", _pressed.Describe());
  }

  [Fact]
  public void NamesTheButtonsInTheFamilyThatThePlayerPrefers() {
    _player.State.SetGamepad(true, GamepadFamily.Xbox);
    _player.State.SetButton(GamepadButton.East, true);
    _player.PreferredGamepadFamily = GamepadFamily.PlayStation;
    Assert.Equal("PlayStation Gamepad.East", _pressed.Describe());
  }
}
