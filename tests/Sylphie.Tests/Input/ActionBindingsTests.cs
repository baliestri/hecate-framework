// Copyright (c) Bruno Sales <me@baliestri.dev>. All rights reserved.
// See the LICENSE file in the repository root for full license text.

using Sylphie.Input;

namespace Sylphie.Tests.Input;

public sealed class ActionBindingsTests {
  private readonly static ActionMap _room = new("Room");
  private readonly static ButtonAction _wave = _room.Button("Wave", Key.Digit1);
  private readonly static ButtonAction _chat = _room.Button("Chat", Key.Enter, Key.NumpadEnter);
  private readonly static AxisAction _zoom = _room.Axis("Zoom", AxisBinding.Buttons(Key.Down, Key.Up, 1));
  private readonly static ActionMap _menu = new("Menu");
  private readonly static ButtonAction _mark = _menu.Button("Mark", Key.Digit1);

  private readonly ActionBindings _bindings = Create();

  [Fact]
  public void BindingTakesTheButtonOnlyFromTheSameMap() {
    _bindings.Bind(_chat, Key.Digit1);
    Assert.Equal([Key.Digit1], _bindings.Get(_chat));
    Assert.Empty(_bindings.Get(_wave));
    Assert.Equal([Key.Digit1], _bindings.Get(_mark));
  }

  [Fact]
  public void ConflictsConsiderTheModifiersAndTheAxes() {
    Assert.Equal(_chat, _bindings.FindConflict(_wave, Key.NumpadEnter));
    Assert.Equal(_zoom, _bindings.FindConflict(_wave, Key.Up));
    Assert.Null(_bindings.FindConflict(_wave, Key.Enter.With(Modifiers.Alt)));
    Assert.Null(_bindings.FindConflict(_wave, Key.Digit1));
  }

  [Fact]
  public void ResetReturnsToTheDefaults() {
    _bindings.Bind(_wave, Key.G);
    _bindings.Bind(_mark, Key.G);
    _bindings.Reset(_wave);
    Assert.Equal(_wave.Defaults, _bindings.Get(_wave));
    Assert.Equal([Key.G], _bindings.Get(_mark));
    _bindings.ResetAll();
    Assert.Equal(_mark.Defaults, _bindings.Get(_mark));
  }

  [Fact]
  public void OnlyWhatChangedIsSaved() {
    _bindings.Bind(_wave, Key.G.With(Modifiers.Control));
    _bindings.Bind(_mark, Key.Digit1);
    var text = _bindings.Save();
    Assert.Contains("\"Room/Wave\"", text, StringComparison.Ordinal);
    Assert.DoesNotContain("Mark", text, StringComparison.Ordinal);
    Assert.DoesNotContain("Chat", text, StringComparison.Ordinal);
  }

  [Fact]
  public void LoadingRestoresTheChoicesAndDiscardsOthers() {
    _bindings.Bind(_wave, Key.G.With(Modifiers.Control), PointerButton.Back);
    _bindings.Bind(_chat);
    var other = Create();
    other.Bind(_mark, Key.M);
    other.Load(_bindings.Save());
    Assert.Equal([Key.G.With(Modifiers.Control), PointerButton.Back], other.Get(_wave));
    Assert.Empty(other.Get(_chat));
    Assert.Equal(_mark.Defaults, other.Get(_mark));
  }

  [Fact]
  public void WhatNoLongerExistsIsIgnored() {
    _bindings.Load("""
      { "version": 1, "bindings": {
        "Room/Fly": { "keyboard": ["Key.F"] },
        "Room/Wave": { "keyboard": ["Key.Unknown", null] },
        "Room/Chat": { "keyboard": ["Key.Unknown", "Key.T"] },
        "Menu/Mark": null
      } }
      """);
    Assert.Equal(_wave.Defaults, _bindings.Get(_wave));
    Assert.Equal([Key.T], _bindings.Get(_chat));
    Assert.Equal(_mark.Defaults, _bindings.Get(_mark));
  }

  [Theory]
  [InlineData("")]
  [InlineData("null")]
  [InlineData("[]")]
  [InlineData("{ \"version\": 1 }")]
  [InlineData("{ \"version\": 2, \"bindings\": {} }")]
  [InlineData("{ \"version\": 1, \"bindings\": { \"Room/Wave\": { \"keyboard\": \"Key.F\" } } }")]
  public void InvalidTextChangesNothing(string text) {
    _bindings.Bind(_wave, Key.G);
    Assert.Throws<FormatException>(() => _bindings.Load(text));
    Assert.Equal([Key.G], _bindings.Get(_wave));
  }

  [Fact]
  public void AnotherMapIsRefused()
    => Assert.Throws<ArgumentException>(() => _bindings.Bind(new ActionMap("Other").Button("Jump"), Key.Space));

  private static ActionBindings Create()
    => new PlayerInput(new InputState(), _room, _menu).Bindings;
}
