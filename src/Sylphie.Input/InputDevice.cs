// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Sylphie.Input;

/// <summary>Devices that a player alternates between. Each one has its own bindings.</summary>
public enum InputDevice {
  /// <summary>The keyboard and the mouse, which are used together.</summary>
  KeyboardAndMouse,

  /// <summary>A controller.</summary>
  Gamepad
}
