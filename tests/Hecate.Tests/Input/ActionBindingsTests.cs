// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Hecate.Input;

namespace Hecate.Tests.Input;

public sealed class ActionBindingsTests {
  private readonly static ActionMap _room = new("Room");
  private readonly static ButtonAction _wave = _room.Button("Wave", Key.Digit1);
  private readonly static ButtonAction _chat = _room.Button("Chat", Key.Enter, Key.NumpadEnter);
  private readonly static AxisAction _zoom = _room.Axis("Zoom", AxisBinding.Buttons(Key.Down, Key.Up, 1));
  private readonly static StickAction _move = _room.Stick("Move", StickBinding.Stick(GamepadStick.Left));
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

  /// <summary>The files of the players have this text, so it only changes with the version of the format.</summary>
  [Fact]
  public void TheSavedTextKeepsItsFormat() {
    _bindings.Bind(_wave, Key.G.With(Modifiers.Control), GamepadButton.DpadUp);
    _bindings.Unbind(_chat, InputDevice.KeyboardAndMouse);
    Assert.Equal("""
      {
        "version": 1,
        "bindings": {
          "Room/Chat": {
            "keyboard": []
          },
          "Room/Wave": {
            "keyboard": [
              "Control\u002BKey.G"
            ],
            "gamepad": [
              "Gamepad.DpadUp"
            ]
          }
        }
      }
      """, _bindings.Save(), ignoreLineEndingDifferences: true);
  }

  [Fact]
  public void LoadingRestoresTheChoicesAndDiscardsOthers() {
    _bindings.Bind(_wave, Key.G.With(Modifiers.Control), PointerButton.Back);
    _bindings.Unbind(_chat, InputDevice.KeyboardAndMouse);
    var other = Create();
    other.Bind(_mark, Key.M);
    other.Load(_bindings.Save());
    Assert.Equal([Key.G.With(Modifiers.Control), PointerButton.Back], other.Get(_wave));
    Assert.Empty(other.Get(_chat));
    Assert.Equal(_mark.Defaults, other.Get(_mark));
  }

  [Fact]
  public void EachDeviceKeepsItsOwnBindings() {
    var keyboard = _bindings.Get(_wave);
    _bindings.Bind(_wave, GamepadButton.DpadUp);
    Assert.Equal([.. keyboard, GamepadButton.DpadUp], _bindings.Get(_wave));
    var text = _bindings.Save();
    Assert.Contains("\"gamepad\"", text, StringComparison.Ordinal);
    Assert.DoesNotContain("\"keyboard\"", text, StringComparison.Ordinal);
    _bindings.Bind(_wave, Key.G);
    Assert.Equal([GamepadButton.DpadUp, Key.G], _bindings.Get(_wave));
    var other = Create();
    other.Load(text);
    Assert.Equal([.. keyboard, GamepadButton.DpadUp], other.Get(_wave));
    other.Unbind(_wave, InputDevice.Gamepad);
    Assert.Equal(keyboard, other.Get(_wave));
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

  [Fact]
  public void EveryChangeHasAnotherRevision() {
    var saved = _bindings.Save();
    Action[] changes = [
      () => _bindings.Bind(_wave, Key.G),
      () => _bindings.Bind(_zoom, AxisBinding.Wheel),
      () => _bindings.Bind(_move, StickBinding.Stick(GamepadStick.Right)),
      () => _bindings.Unbind(_wave, InputDevice.KeyboardAndMouse),
      () => _bindings.Reset(_wave),
      () => _bindings.ResetAll(),
      () => _bindings.Load(saved)
    ];
    foreach (var change in changes) {
      var before = _bindings.Revision;
      change();
      Assert.NotEqual(before, _bindings.Revision);
    }
  }

  [Fact]
  public void WhatFailsOrOnlyReadsKeepsTheRevision() {
    var before = _bindings.Revision;
    Assert.Throws<FormatException>(() => _bindings.Load("{"));
    Assert.Throws<ArgumentException>(() => _bindings.Bind(_wave));
    _ = _bindings.Save();
    _ = _bindings.Get(_wave);
    Assert.Equal(before, _bindings.Revision);
  }

  private static ActionBindings Create()
    => new PlayerInput(new InputState(), _room, _menu).Bindings;
}
