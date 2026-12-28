// Copyright (c) Bruno Sales <me@baliestri.dev>. All rights reserved.
// See the LICENSE file in the repository root for full license text.

namespace Sylphie.UI;

/// <summary>Drawing of a key, a button, or a stick, in the place of its name.</summary>
/// <param name="Image">Image, which must be in the <see cref="Atlas" />.</param>
/// <param name="IsMask">
///   Whether it is white, to be drawn in the color of the text and inside the key or the button of the
///   <see cref="InputPrompts" />. Otherwise, it is already a whole key or button, and keeps its colors.
/// </param>
public sealed record InputSymbol(ImageFile Image, bool IsMask = false);
