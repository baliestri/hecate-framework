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

  /// <summary>Returns a text such as "Control+Key.C".</summary>
  public override string ToString() {
    var button = Key is { } key ? $"{KEY}{key}" : $"{POINTER}{PointerButton}";
    return Modifiers == Modifiers.None
      ? button
      : $"{Modifiers.ToString().Replace(", ", "+", StringComparison.Ordinal)}+{button}";
  }
}
