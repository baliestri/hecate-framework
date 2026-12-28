// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Sylphie.Input;

/// <summary>Combines keys and buttons with modifiers.</summary>
public static class ButtonBindingExtensions {
  /// <summary>Requires modifiers, such as Ctrl in Ctrl+C.</summary>
  public static ButtonBinding With(this Key key, Modifiers modifiers)
    => new(key, modifiers);

  /// <summary>Requires modifiers, such as Shift in Shift and a click.</summary>
  public static ButtonBinding With(this PointerButton button, Modifiers modifiers)
    => new(button, modifiers);
}
