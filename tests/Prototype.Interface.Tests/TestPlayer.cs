// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Hecate.Input;
using Hecate.UI;

namespace Prototype.Interface.Tests;

/// <summary>Plays the showcase without a window.</summary>
internal sealed class TestPlayer {
  private const float HEIGHT = 1080;
  private const float STEP = 0.05f;
  private readonly static Atlas _atlas = CreateAtlas();
  private readonly Canvas _canvas = new(_atlas);

  public TestPlayer(Page page) {
    Stage = new InterfaceStage(_atlas, Input, (button, _) => button.ToString(), page) { IsAnimated = false };
    Run();
  }

  /// <summary>Size of the window that does not exist.</summary>
  public static Vector2 Size { get; } = new(1920, HEIGHT);

  public PlayerInput Input { get; } = ShowcaseActions.CreatePlayer(new InputState());

  public InterfaceStage Stage { get; }

  /// <summary>Runs frames of 0.05 s. The devices change only in the first one.</summary>
  public void Run(Action<InputState>? change = null, int frames = 1) {
    for (var frame = 0; frame < frames; frame++) {
      Input.State.BeginFrame();
      if (frame == 0) { change?.Invoke(Input.State); }

      Input.Update(STEP);
      Stage.Update(Size, STEP);
    }
  }

  /// <summary>Presses and releases keys, one after the other.</summary>
  public void Press(params ReadOnlySpan<Key> keys) {
    foreach (var key in keys) {
      Run(state => state.SetKey(key, true));
      Run(state => state.SetKey(key, false));
    }
  }

  /// <summary>Presses and releases buttons of the controller, one after the other.</summary>
  public void Press(params ReadOnlySpan<GamepadButton> buttons) {
    foreach (var button in buttons) {
      Run(state => state.SetButton(button, true));
      Run(state => state.SetButton(button, false));
    }
  }

  public IReadOnlyList<UiQuad> Draw() {
    _canvas.Begin(Size);
    Stage.Draw(_canvas);
    return [.. _canvas.Quads];
  }

  private static Atlas CreateAtlas() {
    var files = new InterfaceFiles();
    files.LoadAsync().GetAwaiter().GetResult();
    var atlas = files.CreateAtlas();
    atlas.Update(HEIGHT, 0);
    return atlas;
  }
}
