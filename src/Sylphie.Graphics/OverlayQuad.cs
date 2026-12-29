// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Diagnostics.CodeAnalysis;
using System.Drawing;
using System.Numerics;
using System.Runtime.InteropServices;

namespace Sylphie.Graphics;

/// <summary>Rectangle drawn over the scene. Area is in pixels and Source goes from 0 to 1 in the overlay image.</summary>
/// <param name="Area">Place on the screen.</param>
/// <param name="Source">Part of the overlay image to show.</param>
/// <param name="Color">Color and opacity, which multiply the ones of the image.</param>
/// <param name="Clip">Part of the screen outside which nothing is drawn.</param>
/// <param name="Radius">Radius of the corners, in pixels.</param>
/// <param name="Thickness">Thickness of the outline, in pixels, or 0 to fill the rectangle.</param>
[StructLayout(LayoutKind.Sequential)]
[SuppressMessage("ReSharper", "NotAccessedPositionalProperty.Global",
  Justification = "The shader reads them, from the bytes of the struct.")]
public readonly record struct OverlayQuad(
  RectangleF Area,
  RectangleF Source,
  Vector4 Color,
  RectangleF Clip,
  float Radius,
  float Thickness = 0);
