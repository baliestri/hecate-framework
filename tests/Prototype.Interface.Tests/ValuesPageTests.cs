// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Sylphie.Input;

namespace Prototype.Interface.Tests;

public sealed class ValuesPageTests {
  /// <summary>From the menu to the first control.</summary>
  private readonly static Key[] _toTheSlider = [Key.Right, Key.Up, Key.Up, Key.Up];

  private readonly TestPlayer _player = new(Page.Values);

  private ValuesPage Values => _player.Stage.Values;

  [Fact]
  public void TheDirectionsChangeTheSliderAndTheStepper() {
    _player.Press([.. _toTheSlider, Key.Left]);
    Assert.Equal(0.6f, Values.Amount);
    _player.Press(Key.Down, Key.Right);
    Assert.Equal(14, Values.Number);
    Assert.Equal(2, Values.Changes);
  }

  [Fact]
  public void HoldingADirectionIsASingleChange() {
    _player.Press(_toTheSlider);
    _player.Run(state => state.SetKey(Key.Left, true), 40);
    _player.Run(state => state.SetKey(Key.Left, false));
    Assert.Equal(0, Values.Amount);
    Assert.Equal(1, Values.Changes);
  }

  [Fact]
  public void TheButtonBesideTheSliderCanBeReached() {
    _player.Press(Key.Right, Key.Up, Key.Right, Key.Enter);
    Assert.True(Values.IsMuted);
    Assert.Equal(0.4f, Values.Volume);
  }

  [Fact]
  public void ConfirmingLetsTheDirectionsChangeTheSliderBesideTheButton() {
    _player.Press(Key.Right, Key.Up, Key.Enter, Key.Right, Key.Right, Key.Enter);
    Assert.Equal(0.5f, Values.Volume);
    Assert.Equal(1, Values.Changes);
    _player.Press(Key.Right, Key.Enter);
    Assert.True(Values.IsMuted);
  }

  [Fact]
  public void TheToggleTurnsOffTheOthers() {
    _player.Press(Key.Right, Key.Enter);
    Assert.False(Values.IsEnabled);
    var before = (Values.Amount, Values.Number, Values.Volume);
    _player.Press(Key.Up, Key.Up, Key.Up, Key.Left, Key.Right);
    Assert.Equal(before, (Values.Amount, Values.Number, Values.Volume));
  }

  [Fact]
  public void TheBarsFollowTheSlider() {
    var before = _player.Draw();
    _player.Press([.. _toTheSlider, Key.Right]);
    Assert.NotEqual(before, _player.Draw());
  }
}
