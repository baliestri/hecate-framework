// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Drawing;
using System.Numerics;
using System.Runtime.InteropServices;

namespace Sylphie.Assets;

/// <summary>Image of a character. Source is in atlas pixels and Offset goes from the baseline to its top left.</summary>
[StructLayout(LayoutKind.Auto)]
public readonly record struct Glyph(RectangleF Source, Vector2 Offset, float Advance);
