// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Prototype.Images;

/// <summary>What the plants of <see cref="ImagePreset.Many" /> have, where each one adds to the one before.</summary>
public enum ImageCost {
  /// <summary>Only the image, blended, as a particle is.</summary>
  Plain,

  /// <summary>They stand and have a mask.</summary>
  Mask,

  /// <summary>The scene lights them.</summary>
  Light,

  /// <summary>They cast shadows.</summary>
  Shadow
}
