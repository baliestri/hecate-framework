// Copyright (c) Bruno Sales <me@baliestri.dev>. All rights reserved.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Sylphie.Input;
using Sylphie.UI;

namespace Prototype.Audio.Tests;

/// <summary>Plays the showcase without a window and without a sound card.</summary>
internal sealed class TestPlayer {
  private const float STEP = 0.05f;
  private readonly static Vector2 _size = new(1920, 1080);
  private readonly static Atlas _atlas = CreateAtlas();
  private readonly Canvas _canvas = new(_atlas);
  private readonly PlayerInput _input = ShowcaseActions.CreatePlayer(new InputState());

  public TestPlayer() {
    Stage = new AudioStage(_atlas, _input, Board) { IsAnimated = false };
    Run();
  }

  public SoundBoard Board { get; } = new();

  public AudioStage Stage { get; }

  /// <summary>Runs a frame of 0.05 s.</summary>
  public void Run(Action<InputState>? change = null) {
    _input.State.BeginFrame();
    change?.Invoke(_input.State);
    _input.Update(STEP);
    Stage.Update(_size, STEP);
  }

  /// <summary>Presses and releases keys, one after the other.</summary>
  public void Press(params ReadOnlySpan<Key> keys) {
    foreach (var key in keys) {
      Run(state => state.SetKey(key, true));
      Run(state => state.SetKey(key, false));
    }
  }

  /// <summary>Lets the sounds go on for 0.6 s.</summary>
  public void Read()
    => Board.Mixer.Read(new float[57600]);

  public IReadOnlyList<UiQuad> Draw() {
    _canvas.Begin(_size);
    Stage.Draw(_canvas);
    return [.. _canvas.Quads];
  }

  private static Atlas CreateAtlas() {
    var atlas = ShowcaseTheme.CreateAtlas();
    atlas.Update(_size.Y, 0);
    return atlas;
  }
}
