// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Sylphie.Graphics;

/// <summary>What lights a <see cref="Billboard" />, which has no normal of its own.</summary>
public enum BillboardLighting {
  /// <summary>Nothing. The color appears as it is, by day and by night.</summary>
  Unlit,

  /// <summary>
  ///   The average of the two ambient colors of the frame, without the sun, the point lights, the shadows, or the
  ///   occlusion.
  /// </summary>
  Ambient
}
