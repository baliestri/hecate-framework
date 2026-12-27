// Copyright (c) Bruno Sales <me@baliestri.dev>. All rights reserved.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Sylphie.Input;
using Sylphie.UI;

namespace Sylphie.Tests.UI;

/// <summary>Screens of a player in a window of 1920 × 1080 pixels, which is the size that the styles use.</summary>
internal sealed class TestStack {
  private readonly Atlas _atlas = new([TestScreen.Face], []);
  private readonly Canvas _canvas;

  internal TestStack() {
    _atlas.Update(Size.Y, 0);
    _canvas = new Canvas(_atlas);
    Screens = new ScreenStack(_atlas);
    Player = new PlayerInput(Input);
    // The first position is not a movement.
    Input.MovePointer(Vector2.Zero, Size);
  }

  internal InputState Input { get; } = new();

  internal PlayerInput Player { get; }

  internal ScreenStack Screens { get; }

  private static Vector2 Size => new(1920, 1080);

  /// <summary>Opens a screen and shows it.</summary>
  internal Screen Open(Func<Element> compose, bool isModal = false) {
    var screen = Screens.Open(new Screen(compose) { IsModal = isModal });
    Frame();
    return screen;
  }

  /// <summary>Runs a frame with some input and returns what it draws.</summary>
  internal IReadOnlyList<UiQuad> Frame(Action? input = null, float seconds = 0) {
    Input.BeginFrame();
    input?.Invoke();
    Player.Update(seconds);
    Screens.Update(Player, Size);
    _canvas.Begin(Size);
    Screens.Draw(_canvas);
    return _canvas.Quads;
  }

  internal IReadOnlyList<UiQuad> MovePointer(float x, float y)
    => Frame(() => Input.MovePointer(new Vector2(x, y), Size));

  internal void Click(float x, float y) {
    MovePointer(x, y);
    Frame(() => Input.SetButton(PointerButton.Left, true));
    Frame(() => Input.SetButton(PointerButton.Left, false));
  }
}
