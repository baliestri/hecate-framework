// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Drawing;
using System.Numerics;
using System.Runtime.InteropServices;

namespace Hecate.UI;

/// <summary>Rectangle to draw. Area is in screen pixels, Source goes from 0 to 1 in the canvas image.</summary>
/// <param name="Area">Place on the screen.</param>
/// <param name="Source">Part of the canvas image to show.</param>
/// <param name="Color">Color and opacity, which multiply the ones of the image.</param>
/// <param name="Clip">Part of the screen outside which nothing is drawn.</param>
/// <param name="Radius">Radius of each corner, in pixels.</param>
/// <param name="Thickness">Thickness of the outline, in pixels, or 0 to fill the rectangle.</param>
[StructLayout(LayoutKind.Auto)]
public readonly record struct UiQuad(
  RectangleF Area,
  RectangleF Source,
  Vector4 Color,
  RectangleF Clip,
  Corners Radius,
  float Thickness = 0
) {
  /// <summary>Color and opacity at the end of a gradient, which starts with <see cref="Color" />.</summary>
  public Vector4 EndColor { get; init; } = Color;

  /// <summary>Where a gradient goes to.</summary>
  public FillDirection Direction { get; init; }

  /// <summary>Distance from <see cref="Area" /> to where the rectangle is drawn, in pixels.</summary>
  public Vector2 Offset { get; init; }

  /// <summary>Distance from the edges at which a blurred rectangle disappears, in pixels, or 0 for a sharp one.</summary>
  public float Blur { get; init; }

  /// <summary>How much larger than <see cref="Area" /> the rectangle is at each side, in pixels.</summary>
  public float Spread { get; init; }

  /// <summary>
  ///   Distance between the lightest and the darkest values of an image that has the distances to a character, in
  ///   pixels, or 0 for other images. <see cref="Spread" /> and <see cref="Blur" /> then start at the character.
  /// </summary>
  public float Range { get; init; }

  /// <summary>
  ///   Angle of the sides, in radians. A positive one takes the top to the right and the bottom to the left, around the
  ///   center.
  /// </summary>
  public float Slant { get; init; }

  /// <summary>How much of the colors of the image is left, from 0, gray, to 1. The other colors already changed.</summary>
  public float Saturation { get; init; } = 1;

  /// <summary>Shape that cuts the rectangle, besides <see cref="Clip" />, or null for none.</summary>
  public ClipShape? ClipShape { get; init; }

  /// <summary>Part of a turn that cuts the rectangle, or null for none.</summary>
  public Sector? Sector { get; init; }

  /// <summary>Whether nothing is drawn inside <see cref="Area" />.</summary>
  public bool IsOutside { get; init; }
}
