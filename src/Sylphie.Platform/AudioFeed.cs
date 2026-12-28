// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Sylphie.Platform;

/// <summary>
///   Asks a function for samples, in the thread of the sound. An error cannot go through SDL, so the first one is kept,
///   and nothing else is asked for.
/// </summary>
internal sealed class AudioFeed(Action<Span<float>> read) {
  private volatile Exception? _failure;

  internal Exception? Failure => _failure;

  /// <summary>Fills a block, or returns false when there is only silence from now on.</summary>
  internal bool Fill(Span<float> block) {
    if (_failure is not null) { return false; }

    try {
      read(block);
      return true;
    }
    catch (Exception error) {
      _failure = error;
      return false;
    }
  }
}
