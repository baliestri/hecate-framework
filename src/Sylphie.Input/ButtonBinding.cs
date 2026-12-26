// Copyright (c) Bruno Sales <me@baliestri.dev>. All rights reserved.
// See the LICENSE file in the repository root for full license text.

using System.Runtime.InteropServices;

namespace Sylphie.Input;

/// <summary>Key or button of the mouse that triggers an action, with the modifiers that it needs.</summary>
[StructLayout(LayoutKind.Auto)]
public readonly record struct ButtonBinding {
  private const string KEY = "Key.";
  private const string POINTER = "Pointer.";

  /// <summary>Uses a key.</summary>
  public ButtonBinding(Key key, Modifiers modifiers = Modifiers.None)
    => (Key, Modifiers) = (key, modifiers);

  /// <summary>Uses a button of the pointer.</summary>
  public ButtonBinding(PointerButton button, Modifiers modifiers = Modifiers.None)
    => (PointerButton, Modifiers) = (button, modifiers);

  /// <summary>Key to press, or null when it is a button of the pointer.</summary>
  public Key? Key { get; }

  /// <summary>Button to press, or null when it is a key.</summary>
  public PointerButton? PointerButton { get; }

  /// <summary>What must be down when the button is pressed.</summary>
  public Modifiers Modifiers { get; init; }

  internal ButtonBinding Button => this with { Modifiers = Modifiers.None };

  /// <summary>Uses a key without modifiers.</summary>
  public static implicit operator ButtonBinding(Key key)
    => new(key);

  /// <summary>Uses a button of the pointer without modifiers.</summary>
  public static implicit operator ButtonBinding(PointerButton button)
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
    else { return false; }

    return true;
  }

  /// <summary>Returns a text such as "Control+Key.C".</summary>
  public override string ToString() {
    var button = Key is { } key ? $"{KEY}{key}" : $"{POINTER}{PointerButton}";
    return Modifiers == Modifiers.None
      ? button
      : $"{Modifiers.ToString().Replace(", ", "+", StringComparison.Ordinal)}+{button}";
  }

  // Enum.TryParse also accepts numbers and lists, which are not names.
  private static bool TryParseName<T>(string name, out T value) where T : struct, Enum
    => Enum.TryParse(name, out value) && string.Equals(Enum.GetName(value), name, StringComparison.Ordinal);
}
