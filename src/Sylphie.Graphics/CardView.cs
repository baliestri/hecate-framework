// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using System.Runtime.InteropServices;

namespace Sylphie.Graphics;

/// <summary>What the cards of a frame have in common.</summary>
/// <param name="Screen">Axes of the screen.</param>
/// <param name="Standing">Axes of what stands and turns to the camera.</param>
/// <param name="Ambient">Light of <see cref="BillboardLighting.Ambient" />.</param>
[StructLayout(LayoutKind.Auto)]
internal readonly record struct CardView(CardAxes Screen, CardAxes Standing, Vector3 Ambient) {
  /// <param name="frame">Frame that has the cards.</param>
  internal static CardView Create(RenderFrame frame) {
    var screen = CardAxes.OfScreen(frame.View);
    return new CardView(screen, CardAxes.Stand(screen), BillboardData.GetAmbient(frame));
  }

  /// <summary>Returns the axes with which a billboard is seen.</summary>
  internal CardAxes GetAxes(in Billboard billboard)
    => billboard.Facing switch {
      BillboardFacing.Upright => Standing,
      BillboardFacing.Fixed => CardAxes.Turn(billboard.Orientation),
      var _ => Screen
    };
}
