// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Runtime.InteropServices;

namespace Sylphie.Input;

/// <summary>Key or button that triggers an action, with the modifiers that it needs.</summary>
[StructLayout(LayoutKind.Auto)]
public readonly record struct ButtonBinding {
  private const string KEY = "Key.";
  private const string POINTER = "Pointer.";
  private const string GAMEPAD = "Gamepad.";

  /// <summary>Uses a key.</summary>
  public ButtonBinding(Key key, Modifiers modifiers = Modifiers.None)
    => (Key, Modifiers) = (key, modifiers);

  /// <summary>Uses a button of the pointer.</summary>
  public ButtonBinding(PointerButton button, Modifiers modifiers = Modifiers.None)
    => (PointerButton, Modifiers) = (button, modifiers);

  /// <summary>Uses a button of the controller.</summary>
  public ButtonBinding(GamepadButton button)
    => GamepadButton = button;

  /// <summary>Key to press, or null when it is a button.</summary>
  public Key? Key { get; }

  /// <summary>Button of the mouse to press, or null.</summary>
  public PointerButton? PointerButton { get; }

  /// <summary>Button of the controller to press, or null.</summary>
  public GamepadButton? GamepadButton { get; }

  /// <summary>Device that has the button.</summary>
  public InputDevice Device => GamepadButton is null ? InputDevice.KeyboardAndMouse : InputDevice.Gamepad;

  /// <summary>What must be down when the button is pressed.</summary>
  public Modifiers Modifiers { get; init; }

  internal ButtonBinding Button => this with { Modifiers = Modifiers.None };

  /// <summary>Uses a key without modifiers.</summary>
  public static implicit operator ButtonBinding(Key key)
    => new(key);

  /// <summary>Uses a button of the pointer without modifiers.</summary>
  public static implicit operator ButtonBinding(PointerButton button)
    => new(button);

  /// <summary>Uses a button of the controller.</summary>
  public static implicit operator ButtonBinding(GamepadButton button)
    => new(button);

  /// <summary>Reads what <see cref="ToString" /> returned. The names are part of the files of the players.</summary>
  public static bool TryParse(string text, out ButtonBinding binding) {
    ArgumentNullException.ThrowIfNull(text);
    binding = default;
    var parts = text.Split('+');
    var modifiers = Modifiers.None;
    foreach (var part in parts[..^1]) {
      if (!TryParseName(part, out Modifiers modifier)) { return false; }

      modifiers |= modifier;
    }

    var button = parts[^1];
    if (button.StartsWith(KEY, StringComparison.Ordinal) &&
        TryParseName(button[KEY.Length..], out Key key)) { binding = new ButtonBinding(key, modifiers); }
    else if (button.StartsWith(POINTER, StringComparison.Ordinal) &&
             TryParseName(button[POINTER.Length..], out PointerButton pointer)) {
      binding = new ButtonBinding(pointer, modifiers);
    }
    else if (modifiers == Modifiers.None &&
             button.StartsWith(GAMEPAD, StringComparison.Ordinal) &&
             TryParseName(button[GAMEPAD.Length..], out GamepadButton gamepad)) { binding = gamepad; }
    else { return false; }

    return true;
  }

  /// <summary>Returns a text such as "Control+Key.C".</summary>
  public override string ToString() {
    var button = Key is { } key ? $"{KEY}{key}"
      : PointerButton is { } pointer ? $"{POINTER}{pointer}" : $"{GAMEPAD}{GamepadButton}";
    return Modifiers == Modifiers.None
      ? button
      : $"{Modifiers.ToString().Replace(", ", "+", StringComparison.Ordinal)}+{button}";
  }

  // Enum.TryParse also accepts numbers and lists, which are not names.
  private static bool TryParseName<T>(string name, out T value) where T : struct, Enum
    => Enum.TryParse(name, out value) && string.Equals(Enum.GetName(value), name, StringComparison.Ordinal);
}
