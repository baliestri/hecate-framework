// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Sylphie.Input;

namespace Sylphie.Tests.Input;

public sealed class GamepadFamilyTests {
  private readonly static ActionMap _room = new("Room");
  private readonly static ButtonAction _wave = _room.Button("Wave", Key.Digit1, GamepadButton.South);
  private readonly InputState _input = new();
  private readonly PlayerInput _player;

  public GamepadFamilyTests()
    => _player = new PlayerInput(_input, _room);

  [Fact]
  public void FollowsTheControllerInUse() {
    Assert.Equal(GamepadFamily.Generic, _player.EffectiveGamepadFamily);
    _input.SetGamepad(true, GamepadFamily.PlayStation);
    Assert.Equal(GamepadFamily.PlayStation, _player.EffectiveGamepadFamily);
    _input.SetGamepad(true, GamepadFamily.Nintendo);
    Assert.Equal(GamepadFamily.Nintendo, _player.EffectiveGamepadFamily);
    _input.SetGamepad(true);
    Assert.Equal(GamepadFamily.Generic, _player.EffectiveGamepadFamily);
  }

  [Fact]
  public void WithoutAControllerThereIsNoBrand() {
    _input.SetGamepad(true, GamepadFamily.Xbox);
    _input.ReleaseAll();
    Assert.Equal(GamepadFamily.Xbox, _input.GamepadFamily);
    _input.SetGamepad(false, GamepadFamily.Xbox);
    Assert.Equal(GamepadFamily.Generic, _input.GamepadFamily);
  }

  [Fact]
  public void WhatThePlayerPrefersWinsUntilTheyGiveItUp() {
    _player.PreferredGamepadFamily = GamepadFamily.PlayStation;
    Assert.Equal(GamepadFamily.PlayStation, _player.EffectiveGamepadFamily);
    _input.SetGamepad(true, GamepadFamily.Xbox);
    Assert.Equal((GamepadFamily.Xbox, GamepadFamily.PlayStation),
      (_input.GamepadFamily, _player.EffectiveGamepadFamily));
    _player.PreferredGamepadFamily = null;
    Assert.Equal(GamepadFamily.Xbox, _player.EffectiveGamepadFamily);
  }

  [Fact]
  public void TheBrandChangesNeitherTheBindingsNorTheActions() {
    _player.Activate(_room);
    _input.SetGamepad(true, GamepadFamily.Xbox);
    var (saved, revision) = (_player.Bindings.Save(), _player.Bindings.Revision);
    foreach (var family in Enum.GetValues<GamepadFamily>()) {
      _player.PreferredGamepadFamily = family;
      _input.BeginFrame();
      _input.SetButton(GamepadButton.South, true);
      _player.Update(0);
      Assert.True(_player.WasPressed(_wave));
      Assert.Equal(GamepadButton.South, _player.GetBinding(_wave));
      _input.BeginFrame();
      _input.SetButton(GamepadButton.South, false);
      _player.Update(0);
    }

    Assert.Equal((saved, revision), (_player.Bindings.Save(), _player.Bindings.Revision));
  }

  [Fact]
  public void AnotherLayoutHasAnotherRevision() {
    var before = _input.LayoutRevision;
    _input.BeginFrame();
    Assert.Equal(before, _input.LayoutRevision);
    _input.ChangeLayout();
    Assert.NotEqual(before, _input.LayoutRevision);
  }
}
