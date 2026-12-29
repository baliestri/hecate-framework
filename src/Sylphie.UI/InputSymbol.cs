// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Sylphie.UI;

/// <summary>Drawing of a key, a button, or a stick, in the place of its name.</summary>
/// <param name="Image">Image, which must be in the <see cref="Atlas" />.</param>
/// <param name="IsMask">Whether it is white, to be drawn in the color of the text. Otherwise, it keeps its colors.</param>
public sealed record InputSymbol(ImageFile Image, bool IsMask = false) {
  /// <summary>
  ///   Whether it is already a whole key or button. Otherwise, it stays inside the one of the
  ///   <see cref="InputPrompts" />, like a name. An image with its own colors is whole, and a mask is not, unless the
  ///   game says something else.
  /// </summary>
  public bool IsWhole { get; init; } = !IsMask;
}
