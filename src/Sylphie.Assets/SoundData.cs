// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Sylphie.Assets;

/// <summary>Sound in memory, with <see cref="SAMPLE_RATE" /> samples per second in each channel.</summary>
/// <param name="Channels">1 for mono, or 2 for stereo.</param>
/// <param name="Samples">
///   Samples from -1 to 1. In stereo, the ones of the left and of the right take turns, starting with the left.
/// </param>
public sealed record SoundData(int Channels, float[] Samples) {
  /// <summary>Samples per second in each channel, the only rate that Sylphie uses.</summary>
  public const int SAMPLE_RATE = 48000;
}
