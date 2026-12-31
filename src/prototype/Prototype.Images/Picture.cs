// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Prototype.Images;

/// <summary>The images of the showcase, in the order of <see cref="Pictures.Files" />.</summary>
public enum Picture {
  /// <summary>Someone who walks, and who stands.</summary>
  Traveler,

  /// <summary>The same, with the linear filter.</summary>
  SmoothTraveler,

  /// <summary>A chest that opens.</summary>
  Chest,

  /// <summary>A tree, a bush, and flowers.</summary>
  Plants,

  /// <summary>A board with an arrow.</summary>
  Sign,

  /// <summary>A leaf with smooth borders.</summary>
  Fern,

  /// <summary>Lines to lie on the ground.</summary>
  Circle,

  /// <summary>A light that is weaker away from its center.</summary>
  Glow,

  /// <summary>Parts of a few pixels, with another color around them.</summary>
  Parts,

  /// <summary>The same, with the linear filter.</summary>
  SmoothParts,

  /// <summary>Stones that continue on the other side of the image.</summary>
  Tiles
}
