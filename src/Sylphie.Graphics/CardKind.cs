// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Sylphie.Graphics;

/// <summary>What a pipeline of cards tests and writes.</summary>
internal enum CardKind {
  /// <summary>The color and the depth of what hides everything behind it.</summary>
  Solid,

  /// <summary>The color, over what is behind. Nothing in a rectangle hides another part of it, so there is no depth.</summary>
  Blended
}
