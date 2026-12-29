// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Prototype.Particles;

/// <summary>Light of the scene, which changes the particles that take the ambient light.</summary>
public enum SceneLight {
  /// <summary>The sun.</summary>
  Day,

  /// <summary>A sky covered by clouds: cold light from every side, and almost no sun.</summary>
  Overcast,

  /// <summary>Little ambient light, without the sun.</summary>
  Night
}
