// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Sylphie.Input;

namespace Prototype.Input;

/// <summary>What the player can always do. This map stays active, below the others.</summary>
public static class GeneralActions {
  /// <summary>Actions of this class.</summary>
  public readonly static ActionMap Map = new("General");

  /// <summary>Opens the list where the player changes the bindings.</summary>
  public readonly static ButtonAction ShowBindings = Map.Button("Bindings", Key.F1, GamepadButton.Start);

  /// <summary>Opens the screen with every symbol.</summary>
  public readonly static ButtonAction ShowSymbols = Map.Button("Symbols", Key.F2, GamepadButton.RightStick);

  /// <summary>Closes the program. A map above this one may use the same key to go back.</summary>
  public readonly static ButtonAction Quit = Map.Button("Quit", Key.Escape, GamepadButton.Back);
}
