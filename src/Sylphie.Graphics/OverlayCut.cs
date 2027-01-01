// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Diagnostics.CodeAnalysis;
using System.Drawing;
using System.Numerics;
using System.Runtime.InteropServices;

namespace Sylphie.Graphics;

/// <summary>What only a few rectangles of the overlay have. The layout is the one that the shader reads.</summary>
[StructLayout(LayoutKind.Sequential, Size = 64)] // Groups of four values.
[SuppressMessage("ReSharper", "UnusedAutoPropertyAccessor.Global",
  Justification = "The shader reads them, from the bytes of the struct.")]
public readonly record struct OverlayCut() {
  /// <summary>Place of a shape outside which nothing is drawn, in pixels. Without a size, there is no shape.</summary>
  public RectangleF Area { get; init; }

  /// <summary>Radii of the shape: top left, top right, bottom right, and bottom left, in pixels.</summary>
  public Vector4 Radii { get; init; }

  /// <summary>Point around which a part of a turn goes, in pixels.</summary>
  public Vector2 Center { get; init; }

  /// <summary>Part of a turn outside which nothing is drawn, from 0 to 1, clockwise from the top.</summary>
  public float Amount { get; init; } = 1;

  /// <summary>How many pixels the sides of the shape go to the right for each one up.</summary>
  public float AreaSlant { get; init; }

  /// <summary>How many pixels the sides of the rectangle go to the right for each one up.</summary>
  public float Slant { get; init; }

  /// <summary>How much of the colors is left, from 0, gray, to 1.</summary>
  public float Saturation { get; init; } = 1;
}
