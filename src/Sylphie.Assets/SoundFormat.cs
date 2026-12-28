// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Sylphie.Assets;

/// <summary>What Sylphie accepts in any file with sound.</summary>
internal static class SoundFormat {
  /// <exception cref="InvalidDataException">The rate or the number of channels is not supported.</exception>
  internal static void Check(uint rate, int channels) {
    if (rate != SoundData.SAMPLE_RATE) {
      throw new InvalidDataException(
        $"It has {rate} samples per second, and only {SoundData.SAMPLE_RATE} are supported.");
    }

    if (channels is not (1 or 2)) {
      throw new InvalidDataException($"It has {channels} channels, and only 1 or 2 are supported.");
    }
  }
}
