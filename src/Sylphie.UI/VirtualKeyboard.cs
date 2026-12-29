// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Sylphie.UI;

/// <summary>Keyboard that appears on the screen for who writes with a controller.</summary>
public sealed record VirtualKeyboard {
  /// <summary>Pages in the order of their buttons. The keyboard opens on the first one.</summary>
  public required IReadOnlyList<KeyboardPage> Pages { get; init; }

  /// <summary>Width and height of a key, in pixels of a screen that is 1080 pixels tall.</summary>
  public float KeySize { get; init; } = 64;

  /// <summary>
  ///   Composes the explanation of the buttons of the controller, below the keys, each time that the keyboard appears.
  /// </summary>
  /// <remarks>
  ///   <see cref="Compose.InputHint" /> shows the actions of <see cref="InterfaceActions.TextMap" /> with the symbols of
  ///   the controller.
  /// </remarks>
  public Func<Element>? Help { get; init; }

  /// <summary>Look of the whole keyboard.</summary>
  public Style Panel { get; init; } = Style.Empty;

  /// <summary>How the keyboard enters and leaves, or null to do it at once.</summary>
  public Transition? Transition { get; init; }

  /// <summary>Look of the text being written, which appears over the keys because they may cover the field.</summary>
  public Style Line { get; init; } = Style.Empty;

  /// <summary>Look of the keys and of the buttons of the pages. The current page is selected.</summary>
  public Style Key { get; init; } = Style.Empty;
}
