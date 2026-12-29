// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Sylphie.Input;

namespace Sylphie.Tests.Input;

public sealed class BindingCaptureTests {
  private readonly static ActionMap _room = new("Room");
  private readonly static ButtonAction _wave = _room.Button("Wave", Key.Digit1);
  private readonly static ButtonAction _use = _room.Button("Use", Key.E);

  private readonly PlayerInput _player = new(new InputState(), _room);

  public BindingCaptureTests() {
    _player.Activate(_room);
    _player.StartCapture(_wave);
    Frame();
  }

  [Fact]
  public void TheNextButtonIsCapturedWithoutTriggeringAnything() {
    Frame(input => input.SetKey(Key.E, true));
    Assert.Equal(new CapturedBinding(_wave, Key.E, _use), _player.Captured);
    Assert.False(_player.IsCapturing);
    Assert.False(_player.WasPressed(_use));
    Assert.Equal([Key.Digit1], _player.Bindings.Get(_wave)); // Nothing changes before the game binds it.
    Frame();
    Assert.Null(_player.Captured);
    Assert.False(_player.IsDown(_use));
  }

  [Fact]
  public void AModifierBeforeAButtonMakesACombination() {
    Frame(input => input.SetKey(Key.LeftControl, true));
    Assert.True(_player.IsCapturing);
    Frame(input => input.SetButton(PointerButton.Left, true));
    Assert.Equal(new CapturedBinding(_wave, PointerButton.Left.With(Modifiers.Control), null), _player.Captured);
  }

  [Fact]
  public void AModifierReleasedAloneIsTheButton() {
    Frame(input => input.SetKey(Key.LeftShift, true));
    Frame(input => input.SetKey(Key.LeftShift, false));
    Assert.Equal(new CapturedBinding(_wave, Key.LeftShift, null), _player.Captured);
  }

  [Fact]
  public void EscapeCancels() {
    Frame(input => input.SetKey(Key.Escape, true));
    Assert.False(_player.IsCapturing);
    Assert.Null(_player.Captured);
  }

  [Fact]
  public void AButtonAlreadyDownIsNotCaptured() {
    _player.CancelCapture();
    Frame(input => input.SetKey(Key.E, true));
    _player.StartCapture(_wave);
    Frame();
    Assert.True(_player.IsCapturing);
    Assert.False(_player.IsDown(_use));
    Frame(input => input.SetKey(Key.E, false));
    Assert.True(_player.IsCapturing);
  }

  private void Frame(Action<InputState>? act = null) {
    _player.State.BeginFrame();
    act?.Invoke(_player.State);
    _player.Update(0.1f);
  }
}
