// Copyright (c) Bruno Sales <me@baliestri.dev>. All rights reserved.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Sylphie.Input;
using Sylphie.UI;

namespace Prototype.Input.Tests;

/// <summary>Plays the showcase without a window. A binding is shown by its own name.</summary>
internal sealed class TestPlayer {
  private const float STEP = 0.05f;
  private readonly static Vector2 _size = new(1920, 1080);
  private readonly static Atlas _atlas = CreateAtlas();
  private readonly Canvas _canvas = new(_atlas);

  public TestPlayer() {
    Labels = new ActionLabels(Input, binding => binding.ToString());
    Stage = new InputStage(_atlas, Input, Labels, () =>
    {
      Changes++;
      return null;
    }) { IsAnimated = false };
    Run();
  }

  public PlayerInput Input { get; } = ShowcaseActions.CreatePlayer(new InputState());

  public ActionLabels Labels { get; }

  /// <summary>How many times the player changed the bindings.</summary>
  public int Changes { get; private set; }

  public InputStage Stage { get; }

  /// <summary>Runs frames of 0.05 s. The devices change only in the first one.</summary>
  public void Run(Action<InputState>? change = null, int frames = 1) {
    for (var frame = 0; frame < frames; frame++) {
      Input.State.BeginFrame();
      if (frame == 0) { change?.Invoke(Input.State); }

      Input.Update(STEP);
      Stage.Update(_size, STEP);
    }
  }

  /// <summary>Presses and releases a button, in two frames.</summary>
  public void Press(ButtonBinding button) {
    Run(state => Set(state, button, true));
    Run(state => Set(state, button, false));
  }

  public IReadOnlyList<UiQuad> Draw() {
    _canvas.Begin(_size);
    Stage.Draw(_canvas);
    return _canvas.Quads;
  }

  private static void Set(InputState state, ButtonBinding button, bool isDown) {
    if (button.Key is { } key) { state.SetKey(key, isDown); }
    else if (button.GamepadButton is { } gamepad) { state.SetButton(gamepad, isDown); }
    else if (button.PointerButton is { } pointer) { state.SetButton(pointer, isDown); }
  }

  private static Atlas CreateAtlas() {
    var atlas = ShowcaseTheme.CreateAtlas();
    atlas.Update(_size.Y, 0);
    return atlas;
  }
}
