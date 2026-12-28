// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Sylphie.Input;

namespace Prototype.Interface.Tests;

public sealed class SettingsPageTests {
  private readonly TestPlayer _player = new(Page.Settings);

  private SettingsPage Settings => _player.Stage.Settings;

  [Fact]
  public void EveryOptionWorksWithAController() {
    _player.Input.State.SetGamepad(true);
    _player.Press(GamepadButton.DpadRight, GamepadButton.DpadUp, GamepadButton.DpadUp, GamepadButton.DpadUp,
      GamepadButton.DpadUp, GamepadButton.DpadLeft);
    Assert.Equal(0.7f, Settings.Master);
    _player.Press(GamepadButton.DpadDown, GamepadButton.DpadRight);
    Assert.Equal(0.5f, Settings.Music);
    _player.Press(GamepadButton.DpadDown, GamepadButton.South);
    Assert.True(Settings.IsFullscreen);
    _player.Press(GamepadButton.DpadDown, GamepadButton.DpadLeft);
    Assert.Equal(10, Settings.Distance);
    Assert.Equal(4, Settings.Saves);
  }

  [Fact]
  public void WhatDoesNotChangeIsNotSaved() {
    _player.Press(Key.Right, Key.Up, Key.Up, Key.Up, Key.Up, Key.Down, Key.Down, Key.Down, Key.Down);
    Assert.Equal(0, Settings.Saves);
  }
}
