// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Sylphie.Input;

namespace Sylphie.Tests.Input;

public sealed class PlayerGamepadTests {
  private readonly static ActionMap _room = new("Room");
  private readonly static ButtonAction _wave = _room.Button("Wave", Key.Digit1, GamepadButton.DpadUp);
  private readonly static ButtonAction _chat = _room.Button("Chat", Key.Enter);

  private readonly static StickAction _move = _room.Stick("Move", StickBinding.Stick(GamepadStick.Left),
    StickBinding.Buttons(Key.W, Key.S, Key.A, Key.D));

  private readonly static AxisAction _zoom =
    _room.Axis("Zoom", AxisBinding.Wheel, AxisBinding.Gamepad(GamepadAxis.RightY, 8));

  private readonly static ActionMap _menu = new("Menu");
  private readonly static StickAction _focus = _menu.Stick("Focus", StickBinding.Stick(GamepadStick.Left));

  private readonly PlayerInput _player = new(new InputState(), _room, _menu);

  public PlayerGamepadTests() {
    _player.State.SetGamepad(true);
    _player.Activate(_room);
  }

  [Fact]
  public void AButtonOfTheControllerTriggersAnAction() {
    Frame(input => input.SetButton(GamepadButton.DpadUp, true));
    Assert.True(_player.WasPressed(_wave));
    Frame(input => input.SetButton(GamepadButton.DpadUp, false));
    Assert.True(_player.WasReleased(_wave));
  }

  [Fact]
  public void AStickOrFourButtonsGiveADirection() {
    Frame(input => input.SetAxis(GamepadAxis.LeftX, 0.6f));
    Assert.Equal(0.5f, _player.Read(_move).X, 0.001f);
    Frame(input =>
    {
      input.SetKey(Key.W, true);
      input.SetKey(Key.A, true);
    });
    var direction = _player.Read(_move);
    Assert.Equal(1, direction.Length(), 0.001f);
    Assert.True(direction is { X: < 0, Y: > 0 });
  }

  [Theory]
  [InlineData(1)]
  [InlineData(60)]
  public void AnAxisDoesNotDependOnTheFrameRate(int frames) {
    var total = 0f;
    for (var frame = 0; frame < frames; frame++) {
      Frame(input => input.SetAxis(GamepadAxis.RightY, 1), 1f / frames);
      total += _player.Read(_zoom);
    }

    Assert.Equal(8, total, 0.01f);
  }

  [Fact]
  public void TheMapOnTopTakesTheStick() {
    _player.Activate(_menu);
    Frame(input => input.SetAxis(GamepadAxis.LeftX, 1));
    Assert.Equal(Vector2.UnitX, _player.Read(_focus));
    Assert.Equal(Vector2.Zero, _player.Read(_move));
    _player.Deactivate(_menu);
    Frame();
    Assert.Equal(Vector2.UnitX, _player.Read(_move));
  }

  [Fact]
  public void TheDeviceIsTheLastOneUsed() {
    var size = new Vector2(100, 100);
    Assert.Equal(InputDevice.KeyboardAndMouse, _player.Device);
    Frame(input => input.SetAxis(GamepadAxis.LeftX, 0.1f));
    Assert.Equal(InputDevice.KeyboardAndMouse, _player.Device);
    Frame(input => input.SetAxis(GamepadAxis.LeftX, 1));
    Assert.Equal(InputDevice.Gamepad, _player.Device);
    Frame(input =>
    {
      input.SetAxis(GamepadAxis.LeftX, 0);
      input.MovePointer(new Vector2(10, 10), size);
      input.MovePointer(new Vector2(12, 10), size);
    });
    Assert.Equal(InputDevice.Gamepad, _player.Device);
    Frame(input => input.MovePointer(new Vector2(20, 10), size));
    Assert.Equal(InputDevice.KeyboardAndMouse, _player.Device);
    Frame(input => input.SetButton(GamepadButton.South, true));
    Assert.Equal(InputDevice.Gamepad, _player.Device);
    Frame(input => input.SetGamepad(false));
    Assert.Equal(InputDevice.KeyboardAndMouse, _player.Device);
  }

  [Fact]
  public void TheBindingToShowFollowsTheDevice() {
    Assert.Equal(Key.Digit1, _player.GetBinding(_wave));
    Frame(input => input.SetButton(GamepadButton.South, true));
    Assert.Equal(GamepadButton.DpadUp, _player.GetBinding(_wave));
    Assert.Null(_player.GetBinding(_chat));
  }

  [Fact]
  public void AButtonOfTheControllerCanBeCaptured() {
    _player.StartCapture(_chat);
    Frame(input => input.SetButton(GamepadButton.DpadUp, true));
    Assert.False(_player.WasPressed(_wave));
    Assert.Equal(new CapturedBinding(_chat, GamepadButton.DpadUp, _wave), _player.Captured);
  }

  [Fact]
  public void StartCancelsTheCapture() {
    _player.StartCapture(_chat);
    Frame(input => input.SetButton(GamepadButton.Start, true));
    Assert.False(_player.IsCapturing);
    Assert.Null(_player.Captured);
  }

  private void Frame(Action<InputState>? act = null, float seconds = 0.1f) {
    _player.State.BeginFrame();
    act?.Invoke(_player.State);
    _player.Update(seconds);
  }
}
