// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Sylphie.Input;

namespace Sylphie.Tests.Input;

/// <summary>What a game can read from the bindings of axes and sticks.</summary>
public sealed class BindingPartsTests {
  private readonly static ActionMap _room = new("Room");
  private readonly static AxisBinding _keys = AxisBinding.Buttons(Key.Q, Key.E, 1);
  private readonly static AxisBinding _mixedAxis = AxisBinding.Buttons(Key.Q, GamepadButton.DpadRight, 1);
  private readonly static StickBinding _letters = StickBinding.Buttons(Key.W, Key.S, Key.A, Key.D);

  private readonly static StickBinding _mixedStick =
    StickBinding.Buttons(Key.W, Key.S, GamepadButton.DpadLeft, GamepadButton.DpadRight);

  private readonly static AxisAction _turn = _room.Axis("Turn");
  private readonly static StickAction _move = _room.Stick("Move");
  private readonly PlayerInput _player = new(new InputState(), _room);

  [Fact]
  public void ThePartsAreTheOnesGiven() {
    Assert.Equal((Key.Q, Key.E, null), (_keys.Negative, _keys.Positive, _keys.Axis));
    Assert.Equal(GamepadAxis.RightX, AxisBinding.Gamepad(GamepadAxis.RightX, 1).Axis);
    Assert.Equal((Key.W, Key.S, Key.A, Key.D, null),
      (_letters.Up, _letters.Down, _letters.Left, _letters.Right, _letters.Source));
    Assert.Equal(GamepadStick.Right, StickBinding.Stick(GamepadStick.Right).Source);
  }

  [Fact]
  public void KnowsTheDevicesOfItsParts() {
    Assert.Equal((true, false), GetUses(AxisBinding.Wheel));
    Assert.Equal((true, false), GetUses(_keys));
    Assert.Equal((false, true), GetUses(AxisBinding.Gamepad(GamepadAxis.LeftTrigger, 1)));
    Assert.Equal((true, true), GetUses(_mixedAxis));
    Assert.Equal((true, false), GetUses(_letters));
    Assert.Equal((false, true), GetUses(StickBinding.Stick(GamepadStick.Left)));
    Assert.Equal((true, true), GetUses(_mixedStick));
  }

  [Fact]
  public void TheBindingToShowIsTheFirstOfTheDevice() {
    _player.Bindings.Bind(_turn, AxisBinding.Gamepad(GamepadAxis.RightX, 1), AxisBinding.Wheel, _keys);
    _player.Bindings.Bind(_move, StickBinding.Stick(GamepadStick.Left), _letters);
    Assert.Equal((AxisBinding.Wheel, _letters), (_player.GetBinding(_turn), _player.GetBinding(_move)));
    UseGamepad();
    Assert.Equal((GamepadAxis.RightX, GamepadStick.Left),
      (_player.GetBinding(_turn)?.Axis, _player.GetBinding(_move)?.Source));
  }

  [Fact]
  public void OneOfBothDevicesIsTheLastToBeShown() {
    _player.Bindings.Bind(_turn, _mixedAxis, _keys);
    _player.Bindings.Bind(_move, _mixedStick, _letters);
    Assert.Equal((_keys, _letters), (_player.GetBinding(_turn), _player.GetBinding(_move)));
    UseGamepad();
    Assert.Equal((_mixedAxis, _mixedStick), (_player.GetBinding(_turn), _player.GetBinding(_move)));
  }

  [Fact]
  public void WithoutABindingThereIsNothingToShow() {
    _player.Bindings.Bind(_turn, _keys);
    _player.Bindings.Bind(_move, _letters);
    UseGamepad();
    Assert.Null(_player.GetBinding(_turn));
    Assert.Null(_player.GetBinding(_move));
  }

  private void UseGamepad() {
    _player.State.SetGamepad(true);
    _player.State.SetButton(GamepadButton.South, true);
    _player.Update(0);
  }

  private static (bool Keyboard, bool Gamepad) GetUses(AxisBinding binding)
    => (binding.Uses(InputDevice.KeyboardAndMouse), binding.Uses(InputDevice.Gamepad));

  private static (bool Keyboard, bool Gamepad) GetUses(StickBinding binding)
    => (binding.Uses(InputDevice.KeyboardAndMouse), binding.Uses(InputDevice.Gamepad));
}
