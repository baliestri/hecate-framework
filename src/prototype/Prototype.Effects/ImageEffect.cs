// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Prototype.Effects;

/// <summary>An effect of the image. Each one has a scene that shows it.</summary>
public enum ImageEffect {
  /// <summary>Blocks with corners, contacts, and gaps, in three sizes.</summary>
  Occlusion,

  /// <summary>Balls from dark to very bright.</summary>
  Bloom,

  /// <summary>Everything that a scene can have, closer and farther in the four directions.</summary>
  Fog
}
