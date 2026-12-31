// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Sylphie.Graphics;

/// <summary>Which way a <see cref="Billboard" /> is turned.</summary>
public enum BillboardFacing {
  /// <summary>Parallel to the screen, such as a particle. Seen from above, its top is farther than its bottom.</summary>
  Camera,

  /// <summary>
  ///   Turned to the camera around the vertical, such as a person or a plant. It always stands, so a camera that looks
  ///   straight down does not see it.
  /// </summary>
  Upright,

  /// <summary>Where <see cref="Billboard.Orientation" /> says, such as a sign. It is seen from both sides.</summary>
  Fixed
}
