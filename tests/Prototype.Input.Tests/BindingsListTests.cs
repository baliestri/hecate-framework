// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Sylphie.Input;

namespace Prototype.Input.Tests;

/// <summary>The focus starts at the first action that can change, which is <see cref="PieceActions.Run" />.</summary>
public sealed class BindingsListTests {
  private readonly TestPlayer _player = new();

  private ActionBindings Bindings => _player.Input.Bindings;

  [Fact]
  public void ThePieceStopsWhileTheListIsOpen() {
    _player.Press(Key.F1);
    Assert.True(_player.Stage.IsListOpen);
    _player.Run(state => state.SetKey(Key.D, true), 4);
    Assert.Equal(Vector2.Zero, _player.Stage.Piece.Position);
  }

  [Fact]
  public void EscapeClosesTheListAndOnlyThenQuits() {
    _player.Press(Key.F1);
    _player.Press(Key.Escape);
    Assert.False(_player.Stage.IsListOpen);
    Assert.False(_player.Stage.IsQuitting);
    _player.Press(Key.Escape);
    Assert.True(_player.Stage.IsQuitting);
  }

  [Fact]
  public void TheNextKeyReplacesTheOneOfTheAction() {
    Choose(Key.K);
    Assert.Equal([Key.K, GamepadButton.RightTrigger], Bindings.Get(PieceActions.Run).ToHashSet());
    Assert.Equal(1, _player.Changes);
    _player.Press(Key.Escape);
    _player.Run(state =>
    {
      state.SetKey(Key.K, true);
      state.SetKey(Key.D, true);
    }, 2);
    Assert.Equal(Piece.SPEED * Piece.RUN * 0.1f, _player.Stage.Piece.Position.X, 2);
  }

  [Fact]
  public void AButtonOfTheControllerKeepsTheKey() {
    _player.Run(state => state.SetGamepad(true));
    Choose(GamepadButton.LeftShoulder);
    Assert.Equal([Key.LeftShift, GamepadButton.LeftShoulder], Bindings.Get(PieceActions.Run).ToHashSet());
  }

  [Fact]
  public void EscapeCancelsTheChoiceButNotTheList() {
    Choose(Key.Escape);
    Assert.Equal(PieceActions.Run.Defaults, Bindings.Get(PieceActions.Run));
    Assert.True(_player.Stage.IsListOpen);
    Assert.Equal(0, _player.Changes);
  }

  [Fact]
  public void AsksBeforeTakingTheKeyOfAnotherAction() {
    Choose(Key.Space);
    Assert.Equal(PieceActions.Run.Defaults, Bindings.Get(PieceActions.Run));
    _player.Press(Key.Enter);
    Assert.Contains(Key.Space, Bindings.Get(PieceActions.Run));
    Assert.Equal([GamepadButton.South], Bindings.Get(PieceActions.Jump));
    Assert.Equal(1, _player.Changes);
  }

  [Fact]
  public void LeavesBothActionsAloneWhenTheAnswerIsNo() {
    Choose(Key.Space);
    _player.Press(Key.Right);
    _player.Press(Key.Enter);
    Assert.Equal(PieceActions.Run.Defaults, Bindings.Get(PieceActions.Run));
    Assert.Equal(PieceActions.Jump.Defaults, Bindings.Get(PieceActions.Jump));
    Assert.True(_player.Stage.IsListOpen);
  }

  [Fact]
  public void RefusesAKeyOfADirection() {
    Choose(Key.W);
    _player.Press(Key.Enter);
    Assert.Equal(PieceActions.Run.Defaults, Bindings.Get(PieceActions.Run));
    Assert.Equal(0, _player.Changes);
    Choose(Key.K, false);
    Assert.Contains(Key.K, Bindings.Get(PieceActions.Run));
  }

  [Fact]
  public void ResetsOneAction() {
    Choose(Key.K);
    _player.Press(Key.Right);
    _player.Press(Key.Enter);
    Assert.Equal(PieceActions.Run.Defaults.ToHashSet(), Bindings.Get(PieceActions.Run).ToHashSet());
    Assert.Equal(2, _player.Changes);
  }

  [Fact]
  public void AsksBeforeAResetThatTakesAKeyBack() {
    Choose(Key.K);
    Bindings.Bind(PieceActions.Jump, Key.LeftShift);
    _player.Press(Key.Right);
    _player.Press(Key.Enter);
    Assert.Contains(Key.K, Bindings.Get(PieceActions.Run));
    _player.Press(Key.Enter);
    Assert.Contains(Key.LeftShift, Bindings.Get(PieceActions.Run));
    Assert.DoesNotContain(Key.LeftShift, Bindings.Get(PieceActions.Jump));
  }

  [Fact]
  public void ResetsEveryAction() {
    Choose(Key.K);
    Bindings.Bind(PieceActions.Paint, Key.P);
    // Below the four rows, the focus goes to the button that is the nearest to their center.
    for (var row = 0; row < 4; row++) _player.Press(Key.Down);

    _player.Press(Key.Enter);
    foreach (var action in new[] { PieceActions.Run, PieceActions.Paint })
      Assert.Equal(action.Defaults, Bindings.Get(action));
  }

  [Fact]
  public void TheSymbolsGoThroughEveryFamilyAndBackWithoutSaving() {
    _player.Press(Key.F1);
    for (var row = 0; row < 4; row++) _player.Press(Key.Down);

    for (var step = 0; step < 3; step++) _player.Press(Key.Right);

    var seen = new List<GamepadFamily?>();
    for (var step = 0; step < 5; step++) {
      _player.Press(Key.Enter);
      seen.Add(_player.Input.PreferredGamepadFamily);
    }

    Assert.Equal([GamepadFamily.Generic, GamepadFamily.Xbox, GamepadFamily.PlayStation, GamepadFamily.Nintendo, null],
      seen);
    Assert.Equal(0, _player.Changes);
  }

  private void Choose(ButtonBinding button, bool opensList = true) {
    if (opensList) { _player.Press(Key.F1); }

    _player.Press(Key.Enter);
    _player.Press(button);
  }
}
