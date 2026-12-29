// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using SDL;
using Sylphie.Input;

namespace Sylphie.Platform;

internal static class PointerButtonMap {
  internal static IReadOnlyDictionary<SDLButton, PointerButton> Buttons { get; } =
    new Dictionary<SDLButton, PointerButton> {
      [SDLButton.SDL_BUTTON_LEFT] = PointerButton.Left,
      [SDLButton.SDL_BUTTON_RIGHT] = PointerButton.Right,
      [SDLButton.SDL_BUTTON_MIDDLE] = PointerButton.Middle,
      [SDLButton.SDL_BUTTON_X1] = PointerButton.Back,
      [SDLButton.SDL_BUTTON_X2] = PointerButton.Forward
    };
}
