// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Sylphie.Input;

/// <summary>Keys of the keyboard, by their position and not by the letter that the layout gives them.</summary>
public enum Key {
  /// <summary>The A key.</summary>
  A,

  /// <summary>The B key.</summary>
  B,

  /// <summary>The C key.</summary>
  C,

  /// <summary>The D key.</summary>
  D,

  /// <summary>The E key.</summary>
  E,

  /// <summary>The F key.</summary>
  F,

  /// <summary>The G key.</summary>
  G,

  /// <summary>The H key.</summary>
  H,

  /// <summary>The I key.</summary>
  I,

  /// <summary>The J key.</summary>
  J,

  /// <summary>The K key.</summary>
  K,

  /// <summary>The L key.</summary>
  L,

  /// <summary>The M key.</summary>
  M,

  /// <summary>The N key.</summary>
  N,

  /// <summary>The O key.</summary>
  O,

  /// <summary>The P key.</summary>
  P,

  /// <summary>The Q key.</summary>
  Q,

  /// <summary>The R key.</summary>
  R,

  /// <summary>The S key.</summary>
  S,

  /// <summary>The T key.</summary>
  T,

  /// <summary>The U key.</summary>
  U,

  /// <summary>The V key.</summary>
  V,

  /// <summary>The W key.</summary>
  W,

  /// <summary>The X key.</summary>
  X,

  /// <summary>The Y key.</summary>
  Y,

  /// <summary>The Z key.</summary>
  Z,

  /// <summary>The 0 above the letters.</summary>
  Digit0,

  /// <summary>The 1 above the letters.</summary>
  Digit1,

  /// <summary>The 2 above the letters.</summary>
  Digit2,

  /// <summary>The 3 above the letters.</summary>
  Digit3,

  /// <summary>The 4 above the letters.</summary>
  Digit4,

  /// <summary>The 5 above the letters.</summary>
  Digit5,

  /// <summary>The 6 above the letters.</summary>
  Digit6,

  /// <summary>The 7 above the letters.</summary>
  Digit7,

  /// <summary>The 8 above the letters.</summary>
  Digit8,

  /// <summary>The 9 above the letters.</summary>
  Digit9,

  /// <summary>The F1 key.</summary>
  F1,

  /// <summary>The F2 key.</summary>
  F2,

  /// <summary>The F3 key.</summary>
  F3,

  /// <summary>The F4 key.</summary>
  F4,

  /// <summary>The F5 key.</summary>
  F5,

  /// <summary>The F6 key.</summary>
  F6,

  /// <summary>The F7 key.</summary>
  F7,

  /// <summary>The F8 key.</summary>
  F8,

  /// <summary>The F9 key.</summary>
  F9,

  /// <summary>The F10 key.</summary>
  F10,

  /// <summary>The F11 key.</summary>
  F11,

  /// <summary>The F12 key.</summary>
  F12,

  /// <summary>The up arrow.</summary>
  Up,

  /// <summary>The down arrow.</summary>
  Down,

  /// <summary>The left arrow.</summary>
  Left,

  /// <summary>The right arrow.</summary>
  Right,

  /// <summary>The Enter key next to the letters.</summary>
  Enter,

  /// <summary>The Esc key.</summary>
  Escape,

  /// <summary>The space bar.</summary>
  Space,

  /// <summary>The Tab key.</summary>
  Tab,

  /// <summary>The Backspace key.</summary>
  Backspace,

  /// <summary>The Delete key.</summary>
  Delete,

  /// <summary>The Insert key.</summary>
  Insert,

  /// <summary>The Home key.</summary>
  Home,

  /// <summary>The End key.</summary>
  End,

  /// <summary>The Page Up key.</summary>
  PageUp,

  /// <summary>The Page Down key.</summary>
  PageDown,

  /// <summary>The key to the left of the 1.</summary>
  Grave,

  /// <summary>The first key to the right of the 0.</summary>
  Minus,

  /// <summary>The second key to the right of the 0.</summary>
  Equals,

  /// <summary>The first key to the right of the P.</summary>
  LeftBracket,

  /// <summary>The second key to the right of the P.</summary>
  RightBracket,

  /// <summary>The backslash of the US keyboard, near Enter.</summary>
  Backslash,

  /// <summary>The first key to the right of the L.</summary>
  Semicolon,

  /// <summary>The second key to the right of the L.</summary>
  Apostrophe,

  /// <summary>The first key to the right of the M.</summary>
  Comma,

  /// <summary>The second key to the right of the M.</summary>
  Period,

  /// <summary>The third key to the right of the M.</summary>
  Slash,

  /// <summary>The key between the left Shift and the Z, which US keyboards lack.</summary>
  IntlBackslash,

  /// <summary>The key before the right Shift that Brazilian and Japanese keyboards add.</summary>
  IntlRo,

  /// <summary>The left Shift.</summary>
  LeftShift,

  /// <summary>The right Shift.</summary>
  RightShift,

  /// <summary>The left Ctrl.</summary>
  LeftControl,

  /// <summary>The right Ctrl.</summary>
  RightControl,

  /// <summary>The left Alt.</summary>
  LeftAlt,

  /// <summary>The right Alt, also called AltGr.</summary>
  RightAlt,

  /// <summary>The left Windows key.</summary>
  LeftWindows,

  /// <summary>The right Windows key.</summary>
  RightWindows,

  /// <summary>The key that opens a context menu.</summary>
  Menu,

  /// <summary>The Caps Lock key.</summary>
  CapsLock,

  /// <summary>The Num Lock key.</summary>
  NumLock,

  /// <summary>The Scroll Lock key.</summary>
  ScrollLock,

  /// <summary>The Print Screen key.</summary>
  PrintScreen,

  /// <summary>The Pause key.</summary>
  Pause,

  /// <summary>The 0 of the numeric keypad.</summary>
  Numpad0,

  /// <summary>The 1 of the numeric keypad.</summary>
  Numpad1,

  /// <summary>The 2 of the numeric keypad.</summary>
  Numpad2,

  /// <summary>The 3 of the numeric keypad.</summary>
  Numpad3,

  /// <summary>The 4 of the numeric keypad.</summary>
  Numpad4,

  /// <summary>The 5 of the numeric keypad.</summary>
  Numpad5,

  /// <summary>The 6 of the numeric keypad.</summary>
  Numpad6,

  /// <summary>The 7 of the numeric keypad.</summary>
  Numpad7,

  /// <summary>The 8 of the numeric keypad.</summary>
  Numpad8,

  /// <summary>The 9 of the numeric keypad.</summary>
  Numpad9,

  /// <summary>The decimal separator of the numeric keypad.</summary>
  NumpadPeriod,

  /// <summary>The second separator that Brazilian numeric keypads add.</summary>
  NumpadComma,

  /// <summary>The plus of the numeric keypad.</summary>
  NumpadAdd,

  /// <summary>The minus of the numeric keypad.</summary>
  NumpadSubtract,

  /// <summary>The asterisk of the numeric keypad.</summary>
  NumpadMultiply,

  /// <summary>The slash of the numeric keypad.</summary>
  NumpadDivide,

  /// <summary>The Enter of the numeric keypad.</summary>
  NumpadEnter
}
