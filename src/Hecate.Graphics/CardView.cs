// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using System.Runtime.InteropServices;

namespace Hecate.Graphics;

/// <summary>What the cards of a frame have in common.</summary>
/// <param name="Screen">Axes of the screen.</param>
/// <param name="Standing">Axes of what stands and turns to the camera.</param>
/// <param name="Sun">Axes of what stands and turns to the sun.</param>
/// <param name="Ambient">Light of <see cref="BillboardLighting.Ambient" />.</param>
/// <param name="ShadowOffset">
///   How far toward the sun a card that turns reads its shadow, in meters, so that it does not find its own.
/// </param>
[StructLayout(LayoutKind.Auto)]
internal readonly record struct CardView(
  CardAxes Screen,
  CardAxes Standing,
  CardAxes Sun,
  Vector3 Ambient,
  float ShadowOffset
) {
  /// <summary>Texels of the shadow map that the filter of the shadows and its rounding reach, and some more.</summary>
  private const float OFFSET_TEXELS = 6;

  /// <param name="frame">Frame that has the cards.</param>
  /// <param name="texel">Side of a texel of the shadow map, in meters.</param>
  internal static CardView Create(RenderFrame frame, float texel) {
    var screen = CardAxes.OfScreen(frame.View);
    return new CardView(screen, CardAxes.Stand(screen), CardAxes.TurnToSun(frame.SunDirection),
      BillboardData.GetAmbient(frame), OFFSET_TEXELS * texel);
  }

  /// <summary>Returns the axes with which a billboard is seen.</summary>
  internal CardAxes GetAxes(in Billboard billboard)
    => billboard.Facing switch {
      BillboardFacing.Upright => Standing,
      BillboardFacing.Fixed => CardAxes.Turn(billboard.Orientation),
      var _ => Screen
    };
}
