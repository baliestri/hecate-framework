// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Sylphie.UI;

/// <summary>Repeats what the player holds, like the keys of a keyboard.</summary>
/// <typeparam name="T">Type of what is held.</typeparam>
internal sealed class Repeater<T> where T : struct {
  private const float DELAY = 0.4f;
  private const float INTERVAL = 0.1f;

  private float _wait;

  /// <summary>What is down, or null.</summary>
  internal T? Held { get; private set; }

  /// <summary>Whether the last thing that happened was a repetition.</summary>
  internal bool IsRepeating { get; private set; }

  /// <summary>Returns what happens in this frame: something that has just begun, or a repetition.</summary>
  /// <param name="pressed">What went down in this frame.</param>
  /// <param name="held">What is down now.</param>
  /// <param name="seconds">Time since the previous frame.</param>
  internal T? Update(T? pressed, T? held, float seconds) {
    if ((pressed ?? held) is { } value &&
        (pressed is not null || !EqualityComparer<T?>.Default.Equals(Held, held))) {
      (Held, _wait, IsRepeating) = (held, DELAY, false);
      return value;
    }

    Held = held;
    _wait -= seconds;
    if (held is null ||
        _wait > 0) { return null; }

    // A long frame repeats only once.
    (_wait, IsRepeating) = (INTERVAL, true);
    return held;
  }
}
