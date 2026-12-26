// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Drawing;
using System.Numerics;
using System.Runtime.InteropServices;

namespace Sylphie.UI;

/// <summary>Rectangle to draw. Area is in screen pixels, Source goes from 0 to 1 in the font image.</summary>
[StructLayout(LayoutKind.Auto)]
public readonly record struct UiQuad(RectangleF Area, RectangleF Source, Vector4 Color, float Radius);
