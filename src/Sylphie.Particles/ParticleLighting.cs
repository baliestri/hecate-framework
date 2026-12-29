// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Sylphie.Particles;

/// <summary>What lights the particles, which receive neither the sun, nor point lights, nor shadows.</summary>
public enum ParticleLighting {
  /// <summary>Nothing. The color appears as it is, by day and by night, which suits fire.</summary>
  Unlit,

  /// <summary>The ambient light of the scene, which suits smoke, dust, and rain.</summary>
  Ambient
}
