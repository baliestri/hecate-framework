// Copyright (c) Bruno Sales <me@baliestri.dev>. All rights reserved.
// See the LICENSE file in the repository root for full license text.

namespace Sylphie.UI;

/// <summary>Repeats what the player holds, like the keys of a keyboard.</summary>
/// <typeparam name="T">Type of what is held.</typeparam>
internal sealed class Repeater<T> where T : struct {
  private const float DELAY = 0.4f;
  private const float INTERVAL = 0.1f;

  private T? _held;
  private float _wait;

  /// <summary>Returns what happens in this frame: something that has just begun, or a repetition.</summary>
  /// <param name="pressed">What went down in this frame.</param>
  /// <param name="held">What is down now.</param>
  /// <param name="seconds">Time since the previous frame.</param>
  internal T? Update(T? pressed, T? held, float seconds) {
    if ((pressed ?? held) is { } value &&
        (pressed is not null || !EqualityComparer<T?>.Default.Equals(_held, held))) {
      (_held, _wait) = (held, DELAY);
      return value;
    }

    _held = held;
    _wait -= seconds;
    if (held is null ||
        _wait > 0) { return null; }

    // A long frame repeats only once.
    _wait = INTERVAL;
    return held;
  }
}
