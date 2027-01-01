// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Sylphie.UI;

/// <summary>Where a bar grows to.</summary>
public enum FillDirection {
  /// <summary>From the left to the right.</summary>
  Right,

  /// <summary>From the right to the left.</summary>
  Left,

  /// <summary>From the bottom to the top.</summary>
  Up,

  /// <summary>From the top to the bottom.</summary>
  Down,

  /// <summary>Around the center, from the top. Only for <see cref="Compose.Progress" />.</summary>
  Clockwise
}
