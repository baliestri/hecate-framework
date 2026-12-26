// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using SDL;
using Sylphie.Input;

namespace Sylphie.Platform;

internal static class KeyMap {
  internal static bool TryGet(SDL_Scancode scancode, out Key key) {
    Key? found = scancode switch {
      SDL_Scancode.SDL_SCANCODE_Q => Key.Q,
      SDL_Scancode.SDL_SCANCODE_E => Key.E,
      SDL_Scancode.SDL_SCANCODE_B => Key.B,
      SDL_Scancode.SDL_SCANCODE_R => Key.R,
      SDL_Scancode.SDL_SCANCODE_RETURN or SDL_Scancode.SDL_SCANCODE_KP_ENTER => Key.Enter,
      SDL_Scancode.SDL_SCANCODE_ESCAPE => Key.Escape,
      SDL_Scancode.SDL_SCANCODE_DELETE => Key.Delete,
      SDL_Scancode.SDL_SCANCODE_BACKSPACE => Key.Backspace,
      SDL_Scancode.SDL_SCANCODE_LEFT => Key.Left,
      SDL_Scancode.SDL_SCANCODE_RIGHT => Key.Right,
      SDL_Scancode.SDL_SCANCODE_HOME => Key.Home,
      SDL_Scancode.SDL_SCANCODE_END => Key.End,
      SDL_Scancode.SDL_SCANCODE_1 => Key.Digit1,
      SDL_Scancode.SDL_SCANCODE_2 => Key.Digit2,
      SDL_Scancode.SDL_SCANCODE_3 => Key.Digit3,
      SDL_Scancode.SDL_SCANCODE_4 => Key.Digit4,
      var _ => null
    };
    key = found.GetValueOrDefault();
    return found is not null;
  }
}
