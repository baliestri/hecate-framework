// Copyright (c) Bruno Sales <me@baliestri.dev>. All rights reserved.
// See the LICENSE file in the repository root for full license text.

using Sylphie.Input;

namespace Sylphie.Tests.Input;

public sealed class ActionBindingsTests {
  private readonly static ActionMap _room = new("Room");
  private readonly static ButtonAction _wave = _room.Button("Wave", Key.Digit1);
  private readonly static ButtonAction _chat = _room.Button("Chat", Key.Enter, Key.NumpadEnter);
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
  public void AnotherMapIsRefused()
    => Assert.Throws<ArgumentException>(() => _bindings.Bind(new ActionMap("Other").Button("Jump"), Key.Space));

  private static ActionBindings Create()
    => new PlayerInput(new InputState(), _room, _menu).Bindings;
}
