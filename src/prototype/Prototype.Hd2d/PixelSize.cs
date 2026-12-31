// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Prototype.Hd2d;

/// <summary>How many pixels the village has. The panel always has the ones of the window.</summary>
public enum PixelSize {
  /// <summary>As many as the window.</summary>
  Window,

  /// <summary>Half of the width and of the height, which is smooth.</summary>
  Half,

  /// <summary>Large squares.</summary>
  Large
}
