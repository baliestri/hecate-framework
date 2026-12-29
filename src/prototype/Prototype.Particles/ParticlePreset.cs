// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Prototype.Particles;

/// <summary>What the showcase shows.</summary>
public enum ParticlePreset {
  /// <summary>A fire with its smoke and its embers.</summary>
  Fire,

  /// <summary>Bursts of sparks that fall.</summary>
  Sparks,

  /// <summary>Rain over a house, which hides what falls behind it.</summary>
  Rain,

  /// <summary>An altar with light that goes up and signs that turn.</summary>
  Altar,

  /// <summary>Two emitters that move: one takes its particles along, and the other leaves them behind.</summary>
  Space,

  /// <summary>Particles that cover and that add, between opaque and transparent shapes.</summary>
  Order,

  /// <summary>Many particles that stay alive, to measure.</summary>
  Many,

  /// <summary>As many places as in <see cref="Many" />, with particles that die and are born all the time.</summary>
  Churn
}
