// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Sylphie.Input;

namespace Prototype.Input.Tests;

public sealed class InputStageTests {
  private readonly TestPlayer _player = new();

  [Fact]
  public void EscapeQuits() {
    Assert.False(_player.Stage.IsQuitting);
    _player.Press(Key.Escape);
    Assert.True(_player.Stage.IsQuitting);
  }

  [Fact]
  public void ThePieceMovesOnTheScreen() {
    var before = _player.Draw().ToArray();
    Assert.NotEmpty(before);
    _player.Run(state => state.AddWheel(1));
    Assert.NotEqual(before, _player.Draw());
  }

  [Fact]
  public void TheCommandsFollowTheFamilyThatThePlayerPrefers() {
    _player.Run(state => state.SetGamepad(true, GamepadFamily.Xbox));
    _player.Press(GamepadButton.LeftStick);
    var before = _player.Draw().ToArray();
    _player.Input.PreferredGamepadFamily = GamepadFamily.PlayStation;
    _player.Run();
    Assert.NotEqual(before, _player.Draw());
    _player.Input.PreferredGamepadFamily = null;
    _player.Run();
    Assert.Equal(before, _player.Draw());
  }

  [Theory]
  [InlineData(SimulatedDevice.Keyboard, InputDevice.KeyboardAndMouse)]
  [InlineData(SimulatedDevice.Gamepad, InputDevice.Gamepad)]
  public void TheSimulationUsesItsDevice(SimulatedDevice device, InputDevice expected) {
    _player.Run(state => Simulation.Press(state, device), 10);
    Assert.Equal(expected, _player.Input.Device);
    Assert.True(_player.Stage.Piece.Position.X > 0);
  }
}
