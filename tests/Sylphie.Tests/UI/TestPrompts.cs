// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Text;
using Sylphie.Input;
using Sylphie.UI;

namespace Sylphie.Tests.UI;

/// <summary>Screens that show the commands of a player with a few actions.</summary>
internal sealed class TestPrompts {
  internal const uint KEY = 0x111111;
  private const uint BUTTON = 0x222222;
  private readonly static ActionMap _map = new("Game");
  internal readonly static ButtonAction Talk = _map.Button("Talk", Key.E, GamepadButton.South);
  internal readonly static ButtonAction Copy = _map.Button("Copy", Key.C.With(Modifiers.Control), PointerButton.Back);

  internal readonly static ButtonAction Open = _map.Button("Open", Key.Enter, Key.NumpadEnter, Key.O,
    GamepadButton.LeftTrigger);

  internal readonly static StickAction Move = _map.Stick("Move", StickBinding.Buttons(Key.W, Key.S, Key.A, Key.D),
    StickBinding.Buttons(Key.Up, Key.Down, Key.Left, Key.Right), StickBinding.Stick(GamepadStick.Left));

  internal readonly static AxisAction Turn = _map.Axis("Turn", AxisBinding.Buttons(Key.Q, Key.R, 1), AxisBinding.Wheel,
    AxisBinding.Gamepad(GamepadAxis.RightX, 1), AxisBinding.Gamepad(GamepadAxis.LeftTrigger, 1));

  private readonly ImageFile[] _images;

  internal TestPrompts(PromptSymbols? symbols = null, VirtualKeyboard? keyboard = null,
    params IEnumerable<ImageFile> images) {
    Prompts = new InputPrompts(GetLabel) {
      Key = new Style { Background = Fill.Color(KEY), Padding = 4 },
      Button = new Style { Background = Fill.Color(BUTTON), Padding = 4 }, Symbols = symbols ?? PromptSymbols.Default
    };
    _images = [.. PromptSymbols.Default.Images, .. images];
    Stack = new TestStack(keyboard, Prompts, CreatePlayer(), _images);
  }

  internal InputPrompts Prompts { get; }

  internal TestStack Stack { get; }

  /// <summary>Layout of the keyboard, which goes before the name of each key.</summary>
  internal string Layout { get; set; } = "";

  internal static PlayerInput CreatePlayer()
    => new(new InputState(), InterfaceActions.Map, InterfaceActions.TextMap, _map);

  /// <summary>Makes a controller the device in use.</summary>
  internal void UseGamepad(GamepadFamily family = GamepadFamily.Xbox) {
    Stack.Frame(() => Stack.Input.SetGamepad(true, family));
    Stack.Press(GamepadButton.LeftStick);
  }

  /// <summary>Opens a screen with one element and returns what it shows.</summary>
  internal string Show(Func<Element> compose) {
    Stack.Open(compose);
    return Read();
  }

  /// <summary>
  ///   Returns what is on the screen after another frame. A key begins with [, a button with (, and a symbol is the name
  ///   of its file.
  /// </summary>
  internal string Read() {
    Stack.Draw(0);
    return ReadLast();
  }

  /// <summary>Returns what the last frame left on the screen.</summary>
  internal string ReadLast() {
    var text = new StringBuilder();
    foreach (var quad in Stack.DrawAgain())
      text.Append(Stack.FindImage(quad, _images) is { } image
        ? $"{Path.GetFileNameWithoutExtension(image.Path)}"
        : Stack.FindCharacter(quad) ?? (quad.Color == UiColor.FromRgb(KEY) ? "[" :
          quad.Color == UiColor.FromRgb(BUTTON) ? "(" : "#"));

    return text.ToString();
  }

  private string GetLabel(ButtonBinding button, GamepadFamily family)
    => button.Key is Key.Enter or Key.NumpadEnter ? "Enter"
      : button.Key is { } key ? $"{Layout}{key}"
      : button.PointerButton is { } pointer ? $"{pointer}" : $"{family.ToString()[0]}{button.GamepadButton}";
}
