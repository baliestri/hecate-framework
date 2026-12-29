// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Runtime.InteropServices;

namespace Sylphie.Particles;

/// <summary>
///   Random numbers of one particle, by the SplitMix64 algorithm. They depend only on the seed of the emitter and on the
///   number of the particle, and not on <see cref="Random" />, which can change between versions of .NET.
/// </summary>
[StructLayout(LayoutKind.Auto)]
internal struct ParticleRandom {
  private const ulong STEP = 0x9E3779B97F4A7C15;
  private ulong _state;

  /// <param name="state">Where the sequence starts.</param>
  internal ParticleRandom(ulong state)
    => _state = state;

  /// <param name="seed">Seed of the emitter.</param>
  /// <param name="number">How many particles came before this one, counting the ones that did not fit.</param>
  internal ParticleRandom(ulong seed, ulong number) : this(Mix(Mix(seed) + number)) { }

  internal ulong Next()
    => Mix(_state += STEP);

  /// <summary>Returns a number from 0, which can come, to 1, which cannot.</summary>
  internal float NextSingle()
    => (Next() >> 40) * (1f / (1 << 24));

  private static ulong Mix(ulong value) {
    value = (value ^ value >> 30) * 0xBF58476D1CE4E5B9;
    value = (value ^ value >> 27) * 0x94D049BB133111EB;
    return value ^ value >> 31;
  }
}
