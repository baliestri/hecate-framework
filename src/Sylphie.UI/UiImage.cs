// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Drawing;
using System.Numerics;
using System.Runtime.InteropServices;

namespace Sylphie.UI;

/// <summary>Picture inside the image that the canvas draws with.</summary>
/// <param name="Source">Where it is, as fractions of the whole image.</param>
/// <param name="Size">Size of the picture, in pixels.</param>
[StructLayout(LayoutKind.Auto)]
public readonly record struct UiImage(RectangleF Source, Vector2 Size);
