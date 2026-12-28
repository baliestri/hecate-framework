// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Drawing;
using System.Numerics;
using System.Runtime.InteropServices;

namespace Sylphie.UI;

/// <summary>Rectangle to draw. Area is in screen pixels, Source goes from 0 to 1 in the canvas image.</summary>
/// <param name="Area">Place on the screen.</param>
/// <param name="Source">Part of the canvas image to show.</param>
/// <param name="Color">Color and opacity, which multiply the ones of the image.</param>
/// <param name="Clip">Part of the screen outside which nothing is drawn.</param>
/// <param name="Radius">Radius of the corners, in pixels.</param>
/// <param name="Thickness">Thickness of the outline, in pixels, or 0 to fill the rectangle.</param>
[StructLayout(LayoutKind.Auto)]
public readonly record struct UiQuad(
  RectangleF Area,
  RectangleF Source,
  Vector4 Color,
  RectangleF Clip,
  float Radius,
  float Thickness = 0);
