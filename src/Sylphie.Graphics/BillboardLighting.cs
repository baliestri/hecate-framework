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
  Ambient,

  /// <summary>
  ///   The whole light of the scene, with its shadows. A <see cref="BillboardFacing.Fixed" /> one is lit as a mesh. The
  ///   others turn with the camera, so they are lit as the flat ground under them, and by the point lights from any side.
  /// </summary>
  Full
}
