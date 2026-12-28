// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Drawing;
using System.Numerics;
using System.Runtime.InteropServices;

namespace Sylphie.Assets;

/// <summary>Image of a character. Source is in atlas pixels and Offset goes from the baseline to its top left.</summary>
/// <param name="Source">Place in the image of the font, in pixels.</param>
/// <param name="Offset">Distance from the baseline to the top left of the image.</param>
/// <param name="Advance">Distance to the next character.</param>
[StructLayout(LayoutKind.Auto)]
public readonly record struct Glyph(RectangleF Source, Vector2 Offset, float Advance);
