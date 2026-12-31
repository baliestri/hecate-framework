// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Runtime.InteropServices;

namespace Sylphie.Graphics;

/// <summary>Cards that share an image and are drawn together.</summary>
/// <param name="Image">Image of the cards, or null when they have only a color.</param>
/// <param name="First">Place of the first one among the cards.</param>
/// <param name="Count">How many there are.</param>
[StructLayout(LayoutKind.Auto)]
internal readonly record struct CardRange(ImageId? Image, uint First, uint Count);
