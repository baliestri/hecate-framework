// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Sylphie.Animation;

/// <summary>What a <see cref="FrameClip" /> shows after its last frame.</summary>
public enum PlaybackMode {
  /// <summary>The first frame again, such as in a walk.</summary>
  Loop,

  /// <summary>The last frame, which stays, such as in a chest that opens.</summary>
  Once
}
