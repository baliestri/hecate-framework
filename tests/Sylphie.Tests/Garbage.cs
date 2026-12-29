// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Sylphie.Tests;

/// <summary>
///   Measures what code allocates in the thread of a test. One measurement can include an allocation that the code
///   did not make, so the least of several rounds counts: garbage of the code appears in every round.
/// </summary>
internal static class Garbage {
  private const int ROUNDS = 10;
  private const int FRAMES = 50;

  /// <summary>Returns the least number of bytes that a round allocates.</summary>
  internal static long Measure(Action round) {
    var least = long.MaxValue;
    for (var turn = 0; turn < ROUNDS; turn++) {
      var before = GC.GetAllocatedBytesForCurrentThread();
      round();
      least = Math.Min(least, GC.GetAllocatedBytesForCurrentThread() - before);
    }

    return least;
  }

  /// <summary>Returns the least number of bytes that a round of 50 frames allocates.</summary>
  internal static long Measure(Action<int> frame) {
    var least = long.MaxValue;
    for (var turn = 0; turn < ROUNDS; turn++) {
      var before = GC.GetAllocatedBytesForCurrentThread();
      for (var index = 0; index < FRAMES; index++) frame(index);

      least = Math.Min(least, GC.GetAllocatedBytesForCurrentThread() - before);
    }

    return least;
  }
}
