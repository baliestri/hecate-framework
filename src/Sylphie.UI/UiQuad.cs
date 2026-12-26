// Copyright (c) Bruno Sales <me@baliestri.dev>. All rights reserved.
// See the LICENSE file in the repository root for full license text.

using System.Drawing;
using System.Numerics;
using System.Runtime.InteropServices;

namespace Sylphie.UI;

/// <summary>Rectangle to draw. Area is in screen pixels, Source goes from 0 to 1 in the font image.</summary>
/// <param name="Area">Place on the screen.</param>
/// <param name="Source">Part of the font image to show.</param>
/// <param name="Color">Color and opacity.</param>
/// <param name="Radius">Radius of the corners, in pixels.</param>
[StructLayout(LayoutKind.Auto)]
public readonly record struct UiQuad(RectangleF Area, RectangleF Source, Vector4 Color, float Radius);
