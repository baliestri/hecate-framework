// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Sylphie.Graphics;
using Sylphie.Input;
using Sylphie.UI;

namespace Prototype.Particles.Tests;

/// <summary>Plays the showcase without a window and without a GPU, in the order of the real loop.</summary>
internal sealed class TestPlayer {
  private const float STEP = 0.05f;
  private readonly static Sylphie.UI.Atlas _fonts = CreateFonts();
  private readonly PlayerInput _input = ShowcaseActions.CreatePlayer(new InputState());

  public TestPlayer(params string[] arguments) {
    var options = ParticleOptions.Parse(arguments);
    Playground = new Playground([new MeshId(0), new MeshId(1), new MeshId(2)], options);
    Panel = new PlaygroundPanel(_fonts, _input, Playground, Readings, (_, _) => "F1",
      options.ShowsPanel) { IsAnimated = false };
    Run();
  }

  /// <summary>Size of the window that does not exist.</summary>
  private static Vector2 Size => new(1920, 1080);

  public Playground Playground { get; }

  public PlaygroundPanel Panel { get; }

  private Readings Readings { get; } = new();

  /// <summary>Runs a frame of 0.05 s.</summary>
  public void Run(Action<InputState>? change = null) {
    _input.State.BeginFrame();
    change?.Invoke(_input.State);
    _input.Update(STEP);
    Panel.Update(Size, STEP);
    Playground.Respond(_input, Panel.IsPointerOver);
    Playground.Camera.Update(STEP);
    Playground.Update(STEP);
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

  /// <summary>Moves the pointer, with its button held or not.</summary>
  public void Point(Vector2 position, bool isDown)
    => Run(state =>
    {
      state.MovePointer(position, Size);
      if (state.IsDown(PointerButton.Left) != isDown) { state.SetButton(PointerButton.Left, isDown); }
    });

  public void Click(Vector2 position) {
    Point(position, false);
    Point(position, true);
    Point(position, false);
  }

  /// <summary>Returns how many rectangles the interface draws.</summary>
  public int CountQuads() {
    var canvas = new Canvas(_fonts);
    canvas.Begin(Size);
    Panel.Draw(canvas);
    return canvas.Quads.Count;
  }

  private static Sylphie.UI.Atlas CreateFonts() {
    var fonts = ShowcaseTheme.CreateAtlas();
    fonts.Update(Size.Y, 0);
    return fonts;
  }
}
