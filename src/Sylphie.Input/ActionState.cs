// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Sylphie.Input;

/// <summary>State of a <see cref="ButtonAction" /> during a frame.</summary>
internal sealed class ActionState {
  internal bool IsDown { get; private set; }
  internal bool WasPressed { get; private set; }
  internal bool WasReleased { get; private set; }
  internal float Seconds { get; private set; }

  internal void BeginFrame(float seconds) {
    WasPressed = WasReleased = false;
    Seconds = IsDown ? Seconds + seconds : 0;
  }

  internal void Press() {
    if (IsDown) { return; }

    IsDown = WasPressed = true;
    Seconds = 0;
  }

  internal void Release()
    => (IsDown, WasReleased) = (false, true);

  /// <summary>Ends without the player releasing it.</summary>
  internal void Cancel()
    => (IsDown, Seconds) = (false, 0);
}
