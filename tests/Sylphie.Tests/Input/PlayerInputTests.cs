// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Sylphie.Input;

namespace Sylphie.Tests.Input;

public sealed class PlayerInputTests {
  private readonly static ActionMap _room = new("Room");
  private readonly static ButtonAction _run = _room.Button("Run", Key.LeftShift);
  private readonly static ButtonAction _use = _room.Button("Use", Key.E, PointerButton.Left);
  private readonly static ButtonAction _take = _room.Button("Take", Key.C);
  private readonly static ButtonAction _copy = _room.Button("Copy", Key.C.With(Modifiers.Control));
  private readonly static ButtonAction _quit = _room.Button("Quit", Key.Escape);

  private readonly static AxisAction _zoom = _room.Axis("Zoom", AxisBinding.Wheel,
    AxisBinding.Buttons(Key.Down, Key.Up, 4));

  private readonly static ActionMap _menu = new("Menu");
  private readonly static ButtonAction _back = _menu.Button("Back", Key.Escape);
  private readonly static ButtonAction _mark = _menu.Button("Mark", Key.C);
  private readonly static AxisAction _scroll = _menu.Axis("Scroll", AxisBinding.Wheel);

  private readonly PlayerInput _player = new(new InputState(), _room, _menu);

  public PlayerInputTests()
    => _player.Activate(_room);

  [Fact]
  public void AnActionStartsHoldsAndEnds() {
    Frame(input => input.SetKey(Key.E, true));
    Assert.True(_player.WasPressed(_use));
    Assert.True(_player.IsDown(_use));
    Frame();
    Assert.False(_player.WasPressed(_use));
    Assert.True(_player.IsDown(_use));
    Frame(input => input.SetKey(Key.E, false));
    Assert.True(_player.WasReleased(_use));
    Assert.False(_player.IsDown(_use));
    Frame();
    Assert.False(_player.WasReleased(_use));
  }

  [Fact]
  public void AQuickTapStartsAndEndsInTheSameFrame() {
    Tap(Key.E);
    Assert.True(_player.WasPressed(_use));
    Assert.True(_player.WasReleased(_use));
    Assert.False(_player.IsDown(_use));
  }

  [Fact]
  public void ReleasingAndPressingInAFrameStartsAgain() {
    Frame(input => input.SetKey(Key.E, true));
    Frame(input =>
    {
      input.SetKey(Key.E, false);
      input.SetKey(Key.E, true);
    });
    Assert.True(_player.WasReleased(_use));
    Assert.True(_player.WasPressed(_use));
    Assert.True(_player.IsDown(_use));
    Assert.Equal(0, _player.GetHeldSeconds(_use));
  }

  [Fact]
  public void AnActionLastsWhileAnyOfItsButtonsIsDown() {
    Frame(input => input.SetKey(Key.E, true));
    Frame(input => input.SetButton(PointerButton.Left, true));
    Assert.False(_player.WasPressed(_use));
    Frame(input => input.SetKey(Key.E, false));
    Assert.False(_player.WasReleased(_use));
    Assert.True(_player.IsDown(_use));
    Frame(input => input.SetButton(PointerButton.Left, false));
    Assert.True(_player.WasReleased(_use));
  }

  [Fact]
  public void TheMostSpecificCombinationWins() {
    Frame(input => input.SetKey(Key.RightControl, true));
    Frame(input => input.SetKey(Key.C, true));
    Assert.True(_player.WasPressed(_copy));
    Assert.False(_player.WasPressed(_take));
    // Letting go of the modifier first does not turn it into the other action.
    Frame(input => input.SetKey(Key.RightControl, false));
    Assert.True(_player.IsDown(_copy));
    Frame(input => input.SetKey(Key.C, false));
    Assert.True(_player.WasReleased(_copy));
    Tap(Key.C);
    Assert.True(_player.WasPressed(_take));
  }

  [Fact]
  public void ASpecificCombinationWinsOverTheMapOnTop() {
    _player.Activate(_menu);
    Frame(input => input.SetKey(Key.LeftControl, true));
    Tap(Key.C);
    Assert.True(_player.WasPressed(_copy));
    Assert.False(_player.WasPressed(_mark));
  }

  [Fact]
  public void AnUnrelatedModifierDoesNotGetInTheWay() {
    Frame(input => input.SetKey(Key.LeftShift, true));
    Tap(Key.E);
    Assert.True(_player.IsDown(_run));
    Assert.True(_player.WasPressed(_use));
  }

  [Fact]
  public void AltGrIsNotControl() {
    Frame(input =>
    {
      input.SetKey(Key.LeftControl, true);
      input.SetKey(Key.RightAlt, true);
    });
    Assert.Equal(Modifiers.None, _player.State.Modifiers);
    Tap(Key.C);
    Assert.False(_player.WasPressed(_copy));
    Assert.True(_player.WasPressed(_take));
  }

  [Fact]
  public void HeldTimeCountsUntilTheRelease() {
    Frame(input => input.SetKey(Key.E, true));
    Assert.Equal(0, _player.GetHeldSeconds(_use));
    Frame();
    Frame();
    Assert.Equal(1, _player.GetHeldSeconds(_use));
    Frame(input => input.SetKey(Key.E, false));
    Assert.Equal(1.5f, _player.GetHeldSeconds(_use));
    Frame();
    Assert.Equal(0, _player.GetHeldSeconds(_use));
  }

  [Fact]
  public void TheMapOnTopTakesTheButtonsThatItUses() {
    _player.Activate(_menu);
    Tap(Key.Escape);
    Assert.True(_player.WasPressed(_back));
    Assert.False(_player.WasPressed(_quit));
    Tap(Key.E);
    Assert.True(_player.WasPressed(_use));
  }

  [Fact]
  public void AButtonHeldDuringAChangeOfMapsWaitsForAnotherPress() {
    _player.Activate(_menu);
    Frame(input => input.SetKey(Key.Escape, true));
    _player.Deactivate(_menu);
    Assert.True(_player.IsDown(_back)); // The frame does not change halfway.
    Frame();
    Assert.False(_player.IsDown(_back));
    Assert.False(_player.WasReleased(_back));
    Assert.False(_player.IsDown(_quit));
    Frame(input => input.SetKey(Key.Escape, false));
    Assert.False(_player.WasReleased(_quit));
    Tap(Key.Escape);
    Assert.True(_player.WasPressed(_quit));
  }

  [Fact]
  public void AnActionGoesOnWhenAnotherMapCoversIt() {
    Frame(input => input.SetKey(Key.Escape, true));
    _player.Activate(_menu);
    Frame();
    Assert.True(_player.IsDown(_quit));
    Assert.False(_player.IsDown(_back));
  }

  [Fact]
  public void LosingFocusEndsWithoutARelease() {
    Frame(input => input.SetKey(Key.E, true));
    Frame(input => input.ReleaseAll());
    Assert.False(_player.IsDown(_use));
    Assert.False(_player.WasReleased(_use));
    Assert.Equal(0, _player.GetHeldSeconds(_use));
  }

  [Theory]
  [InlineData(10)]
  [InlineData(100)]
  public void ButtonsChangeAnAxisAtTheSameSpeedInAnyFrameRate(int frames) {
    var total = 0f;
    _player.State.SetKey(Key.Up, true);
    for (var frame = 0; frame < frames; frame++) {
      _player.Update(1f / frames);
      total += _player.Read(_zoom);
      _player.State.BeginFrame();
    }

    Assert.Equal(4, total, 0.001f);
  }

  [Fact]
  public void TheStrongestSourceMovesTheAxis() {
    Frame(input => input.SetKey(Key.Up, true)); // Worth 2 in half a second.
    Frame(input => input.AddWheel(-3));
    Assert.Equal(-3, _player.Read(_zoom));
    Frame(input => input.AddWheel(1));
    Assert.Equal(2, _player.Read(_zoom));
    Frame(input => input.SetKey(Key.Down, true));
    Assert.Equal(0, _player.Read(_zoom));
  }

  [Fact]
  public void TheMapOnTopTakesTheWheel() {
    _player.Activate(_menu);
    Frame(input => input.AddWheel(1));
    Assert.Equal(1, _player.Read(_scroll));
    Assert.Equal(0, _player.Read(_zoom));
  }

  [Fact]
  public void ChangingABindingEndsWhatItWasHolding() {
    Frame(input => input.SetKey(Key.E, true));
    _player.Bindings.Bind(_use, Key.F);
    Frame();
    Assert.False(_player.IsDown(_use));
    Tap(Key.F);
    Assert.True(_player.WasPressed(_use));
  }

  [Fact]
  public void TheGameCanChangeAnAxis() {
    _player.Bindings.Bind(_zoom, AxisBinding.Buttons(Key.Minus, Key.Equals, 2));
    Frame(input =>
    {
      input.SetKey(Key.Equals, true);
      input.AddWheel(5);
    });
    Assert.Equal(1, _player.Read(_zoom));
  }

  private void Tap(Key key)
    => Frame(input =>
    {
      input.SetKey(key, true);
      input.SetKey(key, false);
    });

  private void Frame(Action<InputState>? act = null) {
    _player.State.BeginFrame();
    act?.Invoke(_player.State);
    _player.Update(0.5f);
  }
}
