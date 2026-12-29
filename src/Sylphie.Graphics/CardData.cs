// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using System.Runtime.InteropServices;

namespace Sylphie.Graphics;

/// <summary>
///   A <see cref="Billboard" /> as Card.hlsl reads it: 128 bytes. A card is a billboard that needs more than a particle:
///   a direction of its own, a mask, or the light of the scene.
/// </summary>
[StructLayout(LayoutKind.Sequential)]
internal struct CardData {
  /// <summary>Bottom left, and the limit of the mask in W.</summary>
  internal Vector4 Corner;

  /// <summary>Along the whole width, and the opacity in W.</summary>
  internal Vector4 Right;

  /// <summary>Along the whole height, and the emission in W.</summary>
  internal Vector4 Up;

  /// <summary>Bottom left of the rectangle of the shadow, and the <see cref="CardLight" /> in W.</summary>
  internal Vector4 ShadowCorner;

  /// <summary>Along the whole width of the shadow, and one in W when it casts any.</summary>
  internal Vector4 ShadowRight;

  /// <summary>
  ///   Along the whole height of the shadow. In W, how far toward the sun the light that reaches it is read, in meters.
  /// </summary>
  internal Vector4 ShadowUp;

  /// <summary>Top left and size of the part of the image.</summary>
  internal Vector4 Source;

  /// <summary>Color without the opacity, and how much it covers what is behind in W.</summary>
  internal Vector4 Color;

  internal static CardData Create(in Billboard billboard, in CardView view) {
    var isFixed = billboard.Facing is BillboardFacing.Fixed;
    var plane = CardPlane.Create(billboard, view.GetAxes(billboard));
    var shadow = isFixed ? plane : CardPlane.Create(billboard, view.Sun);
    var (light, emission) = (isFixed ? CardLight.Surface : CardLight.Turning, billboard.Emission);
    var color = new Vector3(billboard.Color.X, billboard.Color.Y, billboard.Color.Z);
    if (billboard.Lighting is not BillboardLighting.Full) {
      // It is the same everywhere, so the shader has nothing to calculate.
      color *= (billboard.Lighting is BillboardLighting.Ambient ? view.Ambient : Vector3.One) + new Vector3(emission);
      (light, emission) = (CardLight.None, 0);
    }

    var source = billboard.Source;
    return new CardData {
      Corner = new Vector4(plane.Corner, billboard.Cutoff),
      Right = new Vector4(plane.Right, Math.Min(billboard.Color.W, 1)),
      Up = new Vector4(plane.Up, emission),
      ShadowCorner = new Vector4(shadow.Corner, (float)light),
      ShadowRight = new Vector4(shadow.Right, billboard.CastsShadow ? 1 : 0),
      ShadowUp = new Vector4(shadow.Up, isFixed ? 0 : view.ShadowOffset),
      Source = new Vector4(source.X, source.Y, source.Width, source.Height),
      Color = new Vector4(color, billboard.IsAdditive ? 0 : 1)
    };
  }
}
