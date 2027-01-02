// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Hecate.Graphics;

/// <summary>Does a list of steps in order, as many as there is time for.</summary>
/// <param name="steps">What to do. One that fails is tried again by the next call, so nothing after it is done.</param>
/// <param name="getTime">Returns the time since any moment, which is always the same one.</param>
internal sealed class SetupPlan(IReadOnlyList<Action> steps, Func<TimeSpan> getTime) {
  private int _done;

  internal bool IsComplete => _done == steps.Count;

  /// <summary>Part of the steps that were done, from 0 to 1.</summary>
  internal float Progress => IsComplete ? 1 : (float)_done / steps.Count;

  /// <summary>Does steps until the time passes, and at least one. Returns true while there is something left to do.</summary>
  internal bool Advance(TimeSpan time) {
    var start = getTime();
    while (!IsComplete) {
      steps[_done]();
      _done++;
      if (getTime() - start >= time) { break; }
    }

    return !IsComplete;
  }
}
