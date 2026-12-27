// Copyright (c) Bruno Sales <me@baliestri.dev>. All rights reserved.
// See the LICENSE file in the repository root for full license text.

using SDL;
using Sylphie.Input;

namespace Sylphie.Platform;

internal static class KeyMap {
  internal static IReadOnlyDictionary<SDL_Scancode, Key> Keys { get; } = new Dictionary<SDL_Scancode, Key> {
    [SDL_Scancode.SDL_SCANCODE_A] = Key.A,
    [SDL_Scancode.SDL_SCANCODE_B] = Key.B,
    [SDL_Scancode.SDL_SCANCODE_C] = Key.C,
    [SDL_Scancode.SDL_SCANCODE_D] = Key.D,
    [SDL_Scancode.SDL_SCANCODE_E] = Key.E,
    [SDL_Scancode.SDL_SCANCODE_F] = Key.F,
    [SDL_Scancode.SDL_SCANCODE_G] = Key.G,
    [SDL_Scancode.SDL_SCANCODE_H] = Key.H,
    [SDL_Scancode.SDL_SCANCODE_I] = Key.I,
    [SDL_Scancode.SDL_SCANCODE_J] = Key.J,
    [SDL_Scancode.SDL_SCANCODE_K] = Key.K,
    [SDL_Scancode.SDL_SCANCODE_L] = Key.L,
    [SDL_Scancode.SDL_SCANCODE_M] = Key.M,
    [SDL_Scancode.SDL_SCANCODE_N] = Key.N,
    [SDL_Scancode.SDL_SCANCODE_O] = Key.O,
    [SDL_Scancode.SDL_SCANCODE_P] = Key.P,
    [SDL_Scancode.SDL_SCANCODE_Q] = Key.Q,
    [SDL_Scancode.SDL_SCANCODE_R] = Key.R,
    [SDL_Scancode.SDL_SCANCODE_S] = Key.S,
    [SDL_Scancode.SDL_SCANCODE_T] = Key.T,
    [SDL_Scancode.SDL_SCANCODE_U] = Key.U,
    [SDL_Scancode.SDL_SCANCODE_V] = Key.V,
    [SDL_Scancode.SDL_SCANCODE_W] = Key.W,
    [SDL_Scancode.SDL_SCANCODE_X] = Key.X,
    [SDL_Scancode.SDL_SCANCODE_Y] = Key.Y,
    [SDL_Scancode.SDL_SCANCODE_Z] = Key.Z,
    [SDL_Scancode.SDL_SCANCODE_0] = Key.Digit0,
    [SDL_Scancode.SDL_SCANCODE_1] = Key.Digit1,
    [SDL_Scancode.SDL_SCANCODE_2] = Key.Digit2,
    [SDL_Scancode.SDL_SCANCODE_3] = Key.Digit3,
    [SDL_Scancode.SDL_SCANCODE_4] = Key.Digit4,
    [SDL_Scancode.SDL_SCANCODE_5] = Key.Digit5,
    [SDL_Scancode.SDL_SCANCODE_6] = Key.Digit6,
    [SDL_Scancode.SDL_SCANCODE_7] = Key.Digit7,
    [SDL_Scancode.SDL_SCANCODE_8] = Key.Digit8,
    [SDL_Scancode.SDL_SCANCODE_9] = Key.Digit9,
    [SDL_Scancode.SDL_SCANCODE_F1] = Key.F1,
    [SDL_Scancode.SDL_SCANCODE_F2] = Key.F2,
    [SDL_Scancode.SDL_SCANCODE_F3] = Key.F3,
    [SDL_Scancode.SDL_SCANCODE_F4] = Key.F4,
    [SDL_Scancode.SDL_SCANCODE_F5] = Key.F5,
    [SDL_Scancode.SDL_SCANCODE_F6] = Key.F6,
    [SDL_Scancode.SDL_SCANCODE_F7] = Key.F7,
    [SDL_Scancode.SDL_SCANCODE_F8] = Key.F8,
    [SDL_Scancode.SDL_SCANCODE_F9] = Key.F9,
    [SDL_Scancode.SDL_SCANCODE_F10] = Key.F10,
    [SDL_Scancode.SDL_SCANCODE_F11] = Key.F11,
    [SDL_Scancode.SDL_SCANCODE_F12] = Key.F12,
    [SDL_Scancode.SDL_SCANCODE_UP] = Key.Up,
    [SDL_Scancode.SDL_SCANCODE_DOWN] = Key.Down,
    [SDL_Scancode.SDL_SCANCODE_LEFT] = Key.Left,
    [SDL_Scancode.SDL_SCANCODE_RIGHT] = Key.Right,
    [SDL_Scancode.SDL_SCANCODE_RETURN] = Key.Enter,
    [SDL_Scancode.SDL_SCANCODE_ESCAPE] = Key.Escape,
    [SDL_Scancode.SDL_SCANCODE_SPACE] = Key.Space,
    [SDL_Scancode.SDL_SCANCODE_TAB] = Key.Tab,
    [SDL_Scancode.SDL_SCANCODE_BACKSPACE] = Key.Backspace,
    [SDL_Scancode.SDL_SCANCODE_DELETE] = Key.Delete,
    [SDL_Scancode.SDL_SCANCODE_INSERT] = Key.Insert,
    [SDL_Scancode.SDL_SCANCODE_HOME] = Key.Home,
    [SDL_Scancode.SDL_SCANCODE_END] = Key.End,
    [SDL_Scancode.SDL_SCANCODE_PAGEUP] = Key.PageUp,
    [SDL_Scancode.SDL_SCANCODE_PAGEDOWN] = Key.PageDown,
    [SDL_Scancode.SDL_SCANCODE_GRAVE] = Key.Grave,
    [SDL_Scancode.SDL_SCANCODE_MINUS] = Key.Minus,
    [SDL_Scancode.SDL_SCANCODE_EQUALS] = Key.Equals,
    [SDL_Scancode.SDL_SCANCODE_LEFTBRACKET] = Key.LeftBracket,
    [SDL_Scancode.SDL_SCANCODE_RIGHTBRACKET] = Key.RightBracket,
    [SDL_Scancode.SDL_SCANCODE_BACKSLASH] = Key.Backslash,
    [SDL_Scancode.SDL_SCANCODE_SEMICOLON] = Key.Semicolon,
    [SDL_Scancode.SDL_SCANCODE_APOSTROPHE] = Key.Apostrophe,
    [SDL_Scancode.SDL_SCANCODE_COMMA] = Key.Comma,
    [SDL_Scancode.SDL_SCANCODE_PERIOD] = Key.Period,
    [SDL_Scancode.SDL_SCANCODE_SLASH] = Key.Slash,
    [SDL_Scancode.SDL_SCANCODE_NONUSBACKSLASH] = Key.IntlBackslash,
    [SDL_Scancode.SDL_SCANCODE_INTERNATIONAL1] = Key.IntlRo,
    [SDL_Scancode.SDL_SCANCODE_LSHIFT] = Key.LeftShift,
    [SDL_Scancode.SDL_SCANCODE_RSHIFT] = Key.RightShift,
    [SDL_Scancode.SDL_SCANCODE_LCTRL] = Key.LeftControl,
    [SDL_Scancode.SDL_SCANCODE_RCTRL] = Key.RightControl,
    [SDL_Scancode.SDL_SCANCODE_LALT] = Key.LeftAlt,
    [SDL_Scancode.SDL_SCANCODE_RALT] = Key.RightAlt,
    [SDL_Scancode.SDL_SCANCODE_LGUI] = Key.LeftWindows,
    [SDL_Scancode.SDL_SCANCODE_RGUI] = Key.RightWindows,
    [SDL_Scancode.SDL_SCANCODE_APPLICATION] = Key.Menu,
    [SDL_Scancode.SDL_SCANCODE_CAPSLOCK] = Key.CapsLock,
    [SDL_Scancode.SDL_SCANCODE_NUMLOCKCLEAR] = Key.NumLock,
    [SDL_Scancode.SDL_SCANCODE_SCROLLLOCK] = Key.ScrollLock,
    [SDL_Scancode.SDL_SCANCODE_PRINTSCREEN] = Key.PrintScreen,
    [SDL_Scancode.SDL_SCANCODE_PAUSE] = Key.Pause,
    [SDL_Scancode.SDL_SCANCODE_KP_0] = Key.Numpad0,
    [SDL_Scancode.SDL_SCANCODE_KP_1] = Key.Numpad1,
    [SDL_Scancode.SDL_SCANCODE_KP_2] = Key.Numpad2,
    [SDL_Scancode.SDL_SCANCODE_KP_3] = Key.Numpad3,
    [SDL_Scancode.SDL_SCANCODE_KP_4] = Key.Numpad4,
    [SDL_Scancode.SDL_SCANCODE_KP_5] = Key.Numpad5,
    [SDL_Scancode.SDL_SCANCODE_KP_6] = Key.Numpad6,
    [SDL_Scancode.SDL_SCANCODE_KP_7] = Key.Numpad7,
    [SDL_Scancode.SDL_SCANCODE_KP_8] = Key.Numpad8,
    [SDL_Scancode.SDL_SCANCODE_KP_9] = Key.Numpad9,
    [SDL_Scancode.SDL_SCANCODE_KP_PERIOD] = Key.NumpadPeriod,
    [SDL_Scancode.SDL_SCANCODE_KP_COMMA] = Key.NumpadComma,
    [SDL_Scancode.SDL_SCANCODE_KP_PLUS] = Key.NumpadAdd,
    [SDL_Scancode.SDL_SCANCODE_KP_MINUS] = Key.NumpadSubtract,
    [SDL_Scancode.SDL_SCANCODE_KP_MULTIPLY] = Key.NumpadMultiply,
    [SDL_Scancode.SDL_SCANCODE_KP_DIVIDE] = Key.NumpadDivide,
    [SDL_Scancode.SDL_SCANCODE_KP_ENTER] = Key.NumpadEnter
  };

  /// <summary>Returns what a key types or does in the layout of the keyboard.</summary>
  internal static string GetLabel(Key key) {
    var source = Keys.First(pair => pair.Value == key).Key;
    var name = KeyLabels.ScanCodes.TryGetValue(key, out var scanCode)
      ? KeyLabels.Get(KeyLabels.GetCharacter(scanCode), GetName())
      : key is Key.Enter or Key.Escape or Key.Space or Key.Tab or Key.Backspace
        ? SDL3.SDL_GetScancodeName(source) // The same in every layout, and their key codes may be wrong too.
        : GetName();
    return string.IsNullOrEmpty(name) ? key.ToString() : name;

    string? GetName() {
      return SDL3.SDL_GetKeyName(SDL3.SDL_GetKeyFromScancode(source, SDL_Keymod.SDL_KMOD_NONE, false));
    }
  }
}
