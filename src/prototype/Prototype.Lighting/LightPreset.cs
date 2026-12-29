// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Prototype.Lighting;

/// <summary>A way of lighting shapes, which are the same in all but the last two.</summary>
public enum LightPreset {
  /// <summary>The sun alone, going around the shapes.</summary>
  Day,

  /// <summary>A low sun and three lamps.</summary>
  Dusk,

  /// <summary>No sun, and eight lamps of different colors.</summary>
  Night,

  /// <summary>The sun over a ground much larger than the screen.</summary>
  Wide,

  /// <summary>The same ground without the sun, with lamps all over it.</summary>
  Lamps,

  /// <summary>Shapes that vanish and come back, under the same sun.</summary>
  Fade
}
