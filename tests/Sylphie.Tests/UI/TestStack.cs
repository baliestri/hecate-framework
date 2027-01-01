// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Sylphie.Input;
using Sylphie.UI;

namespace Sylphie.Tests.UI;

/// <summary>Screens of a player in a window of 1920 × 1080 pixels, which is the size that the styles use.</summary>
internal sealed class TestStack {
  private readonly Atlas _atlas;
  private readonly Canvas _canvas;

  internal TestStack(VirtualKeyboard? keyboard = null, InputPrompts? prompts = null, PlayerInput? player = null,
    params IEnumerable<ImageFile> images) : this([TestScreen.Face], keyboard, prompts, player, images) {
  }

  internal TestStack(FontFace[] fonts, VirtualKeyboard? keyboard = null, InputPrompts? prompts = null,
    PlayerInput? player = null, params IEnumerable<ImageFile> images) {
    _atlas = new Atlas(fonts, images);
    _atlas.Update(Size.Y, 0);
    _canvas = new Canvas(_atlas);
    Screens = new ScreenStack(_atlas) { Keyboard = keyboard, Prompts = prompts };
    Player = player ?? new PlayerInput(new InputState(), InterfaceActions.Map, InterfaceActions.DragMap,
      InterfaceActions.TextMap);
    // The first position is not a movement.
    Input.MovePointer(Vector2.Zero, Size);
  }

  internal InputState Input => Player.State;

  internal PlayerInput Player { get; set; }

  internal ScreenStack Screens { get; }

  private Vector2 Size { get; set; } = new(1920, 1080);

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
    return Draw(seconds);
  }

  /// <summary>Runs only the screens, without the input, which creates garbage.</summary>
  internal IReadOnlyList<UiQuad> Draw(float seconds) {
    Screens.Update(Player, Size, seconds);
    return DrawAgain();
  }

  /// <summary>Draws what the last update left.</summary>
  internal IReadOnlyList<UiQuad> DrawAgain() {
    _canvas.Begin(Size);
    Screens.Draw(_canvas);
    return _canvas.Quads;
  }

  /// <summary>Returns the image of the atlas where a rectangle comes from, or null.</summary>
  internal ImageFile? FindImage(UiQuad quad, IEnumerable<ImageFile> images)
    => images.FirstOrDefault(image
      => new[] { 8, 16, 32, 64, 128 }.Any(height => _atlas.GetImage(image, height).Source == quad.Source));

  /// <summary>Returns the character that a rectangle shows, or null.</summary>
  internal string? FindCharacter(UiQuad quad) {
    var font = _atlas.GetFont(TestScreen.Face);
    return font.Data.Glyphs
      .Where(glyph => glyph.Value.Source.Width > 0 && font.GetSource(glyph.Value.Source) == quad.Source)
      .Select(glyph => char.ConvertFromUtf32(glyph.Key)).FirstOrDefault();
  }

  internal void Resize(float width, float height) {
    Size = new Vector2(width, height);
    _atlas.Update(height, 1);
    _atlas.Update(height, 1);
  }

  /// <summary>Changes the size without the time that the fonts wait to be drawn again.</summary>
  internal void Stretch(float width, float height) {
    Size = new Vector2(width, height);
    _atlas.Update(height, 0);
  }

  internal IReadOnlyList<UiQuad> MovePointer(float x, float y)
    => Frame(() => Input.MovePointer(new Vector2(x, y), Size));

  /// <summary>Presses and releases a key.</summary>
  internal void Press(Key key) {
    Frame(() => Input.SetKey(key, true));
    Frame(() => Input.SetKey(key, false));
  }

  /// <summary>Presses and releases a button of the controller.</summary>
  internal void Press(GamepadButton button) {
    Frame(() => Input.SetButton(button, true));
    Frame(() => Input.SetButton(button, false));
  }

  internal void Click(float x, float y) {
    MovePointer(x, y);
    Frame(() => Input.SetButton(PointerButton.Left, true));
    Frame(() => Input.SetButton(PointerButton.Left, false));
  }
}
