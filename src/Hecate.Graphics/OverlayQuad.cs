// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Diagnostics.CodeAnalysis;
using System.Drawing;
using System.Numerics;
using System.Runtime.InteropServices;

namespace Hecate.Graphics;

/// <summary>Rectangle drawn over the scene. Area is in pixels and Source goes from 0 to 1 in the overlay image.</summary>
/// <param name="Area">Place on the screen.</param>
/// <param name="Source">Part of the overlay image to show.</param>
/// <param name="Color">Color and opacity, which multiply the ones of the image.</param>
/// <param name="Clip">Part of the screen outside which nothing is drawn.</param>
/// <param name="Radii">Radius of the corners, in pixels: top left, top right, bottom right, and bottom left.</param>
[StructLayout(LayoutKind.Sequential, Size = 144)] // Groups of four values.
[SuppressMessage("ReSharper", "NotAccessedPositionalProperty.Global",
  Justification = "The shader reads them, from the bytes of the struct.")]
[SuppressMessage("ReSharper", "UnusedAutoPropertyAccessor.Global",
  Justification = "The shader reads them, from the bytes of the struct.")]
public readonly record struct OverlayQuad(
  RectangleF Area,
  RectangleF Source,
  Vector4 Color,
  RectangleF Clip,
  Vector4 Radii = default
) {
  /// <summary>Color and opacity at the end of a gradient, which starts with <see cref="Color" />.</summary>
  public Vector4 EndColor { get; init; } = Color;

  /// <summary>Distance from <see cref="Area" /> to where the rectangle is drawn, in pixels.</summary>
  public Vector2 Offset { get; init; }

  /// <summary>Distance from the edges at which a blurred rectangle disappears, in pixels, or 0 for a sharp one.</summary>
  public float Blur { get; init; }

  /// <summary>How much larger than <see cref="Area" /> the rectangle is at each side, in pixels.</summary>
  public float Spread { get; init; }

  /// <summary>Where a gradient goes to, with a length of 1 and Y pointing down.</summary>
  public Vector2 Direction { get; init; }

  /// <summary>Thickness of the outline, in pixels, or 0 to fill the rectangle.</summary>
  public float Thickness { get; init; }

  /// <summary>1 to draw nothing inside <see cref="Area" />, or 0.</summary>
  public float Hollow { get; init; }

  /// <summary>
  ///   Distance between the lightest and the darkest values of an image that has the distances to a character, in
  ///   pixels, or 0 for other images.
  /// </summary>
  public float Range { get; init; }

  /// <summary>How many pixels the sides go to the right or to the left for each one up, without a sign.</summary>
  internal float Lean { get; init; }

  /// <summary>Number of the <see cref="OverlayCut" /> in the frame, from one, or 0 for none.</summary>
  internal float Cut { get; init; }
}
