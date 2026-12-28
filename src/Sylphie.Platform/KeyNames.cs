// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Sylphie.Input;

namespace Sylphie.Platform;

/// <summary>Short names of the keys that type no character, which are the same in every layout.</summary>
internal static class KeyNames {
  private readonly static Dictionary<Key, string> _names = new() {
    [Key.Escape] = "Esc",
    [Key.Delete] = "Del",
    [Key.Insert] = "Ins",
    [Key.PageUp] = "PgUp",
    [Key.PageDown] = "PgDn",
    [Key.LeftShift] = "Shift",
    [Key.RightShift] = "R Shift",
    [Key.LeftControl] = "Ctrl",
    [Key.RightControl] = "R Ctrl",
    [Key.LeftAlt] = "Alt",
    [Key.RightAlt] = "R Alt",
    [Key.LeftWindows] = "Win",
    [Key.RightWindows] = "R Win",
    [Key.CapsLock] = "Caps",
    [Key.NumLock] = "NumLk",
    [Key.ScrollLock] = "ScrLk",
    [Key.PrintScreen] = "PrtSc",
    [Key.NumpadPeriod] = "Num .",
    [Key.NumpadComma] = "Num ,",
    [Key.NumpadAdd] = "Num +",
    [Key.NumpadSubtract] = "Num -",
    [Key.NumpadMultiply] = "Num *",
    [Key.NumpadDivide] = "Num /",
    [Key.NumpadEnter] = "Num Enter"
  };

  /// <summary>Returns the name of a key. The ones that are missing here already have a short name.</summary>
  internal static string Get(Key key)
    => _names.GetValueOrDefault(key) ??
       (key is >= Key.Numpad0 and <= Key.Numpad9 ? $"Num {key - Key.Numpad0}" : key.ToString());

  /// <summary>Returns the name of a button of the mouse.</summary>
  internal static string Get(PointerButton button)
    => button switch {
      PointerButton.Back => "Mouse 4",
      PointerButton.Forward => "Mouse 5",
      var _ => $"{button} click"
    };
}
