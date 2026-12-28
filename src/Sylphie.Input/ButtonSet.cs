// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Sylphie.Input;

/// <summary>State of all the buttons of one kind during a frame.</summary>
internal sealed class ButtonSet<T> where T : struct, Enum {
  private readonly HashSet<T> _down = [];
  private readonly HashSet<T> _pressed = [];
  private readonly HashSet<T> _released = [];

  internal IReadOnlyCollection<T> Pressed => _pressed;

  internal bool IsDown(T button)
    => _down.Contains(button);

  internal bool WasPressed(T button)
    => _pressed.Contains(button);

  internal bool WasReleased(T button)
    => _released.Contains(button);

  internal void BeginFrame() {
    _pressed.Clear();
    _released.Clear();
  }

  internal void Set(T button, bool isDown) {
    if (isDown) {
      if (_down.Add(button)) { _pressed.Add(button); }
    }
    else if (_down.Remove(button)) { _released.Add(button); }
  }

  /// <summary>Forgets what is down, also when the system has just reported it as released.</summary>
  internal void ReleaseAll() {
    _down.Clear();
    _released.Clear();
  }
}
