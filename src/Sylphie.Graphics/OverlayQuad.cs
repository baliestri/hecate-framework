// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Drawing;
using System.Numerics;
using System.Runtime.InteropServices;

namespace Sylphie.Graphics;

/// <summary>Rectangle drawn over the scene. Area is in pixels and Source goes from 0 to 1 in the overlay image.</summary>
[StructLayout(LayoutKind.Sequential)]
public readonly record struct OverlayQuad(RectangleF Area, RectangleF Source, Vector4 Color, float Radius);
