// Copyright (c) Bruno Sales <me@baliestri.dev>. All rights reserved.
// See the LICENSE file in the repository root for full license text.

using Sylphie.Input;

namespace Prototype.Input.Tests;

public sealed class ActionLabelsTests {
  private readonly TestPlayer _player = new();

  [Fact]
  public void FollowsTheDeviceUsedLast() {
    Assert.Equal("Key.Space", _player.Labels.GetCurrent(PieceActions.Jump));
    _player.Run(state => state.SetGamepad(true));
    Assert.Equal("Key.Space", _player.Labels.GetCurrent(PieceActions.Jump));
    _player.Press(GamepadButton.South);
    Assert.Equal(((ButtonBinding)GamepadButton.South).ToString(), _player.Labels.GetCurrent(PieceActions.Jump));
    _player.Run(state => state.SetGamepad(false));
    Assert.Equal("Key.Space", _player.Labels.GetCurrent(PieceActions.Jump));
  }

  [Fact]
  public void NamesTheKeysOfADirectionAndOfAnAxis() {
    Assert.Equal("Key.W, Key.A, Key.S, Key.D", _player.Labels.Get(PieceActions.Move, InputDevice.KeyboardAndMouse));
    Assert.Equal("Left stick", _player.Labels.Get(PieceActions.Move, InputDevice.Gamepad));
    Assert.Equal("Wheel, Key.PageDown, Key.PageUp",
      _player.Labels.Get(PieceActions.Resize, InputDevice.KeyboardAndMouse));
    Assert.Equal("Right stick", _player.Labels.Get(PieceActions.Resize, InputDevice.Gamepad));
  }

  [Fact]
  public void ShowsADashWithoutABinding() {
    _player.Input.Bindings.Unbind(PieceActions.Jump, InputDevice.Gamepad);
    Assert.Equal(ActionLabels.NONE, _player.Labels.Get(PieceActions.Jump, InputDevice.Gamepad));
  }

  [Fact]
  public void ListsWhatIsDownInEveryDevice() {
    Assert.Equal(ActionLabels.NONE, _player.Labels.GetPressed());
    _player.Run(state =>
    {
      state.SetGamepad(true);
      state.SetKey(Key.W, true);
      state.SetButton(PointerButton.Left, true);
      state.SetButton(GamepadButton.South, true);
    });
    var expected = new ButtonBinding[] { Key.W, PointerButton.Left, GamepadButton.South };
    Assert.Equal(string.Join(", ", expected), _player.Labels.GetPressed());
  }
}
