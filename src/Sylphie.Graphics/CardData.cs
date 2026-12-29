// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using System.Runtime.InteropServices;

namespace Sylphie.Graphics;

/// <summary>
///   A <see cref="Billboard" /> as Card.hlsl reads it: 80 bytes. A card is a billboard that needs more than a particle:
///   a direction of its own, or a mask.
/// </summary>
[StructLayout(LayoutKind.Sequential)]
internal struct CardData {
  /// <summary>Bottom left, and the limit of the mask in W.</summary>
  internal Vector4 Corner;

  /// <summary>Along the whole width, and the opacity in W.</summary>
  internal Vector4 Right;

  /// <summary>Along the whole height. W is not used.</summary>
  internal Vector4 Up;

  /// <summary>Top left and size of the part of the image.</summary>
  internal Vector4 Source;

  /// <summary>Color without the opacity, and how much it covers what is behind in W.</summary>
  internal Vector4 Color;

  internal static CardData Create(in Billboard billboard, in CardView view) {
    var plane = CardPlane.Create(billboard, view.GetAxes(billboard));
    var light = billboard.Lighting is BillboardLighting.Ambient ? view.Ambient : Vector3.One;
    var color = new Vector3(billboard.Color.X, billboard.Color.Y, billboard.Color.Z) *
                (light + new Vector3(billboard.Emission));
    var source = billboard.Source;
    return new CardData {
      Corner = new Vector4(plane.Corner, billboard.Cutoff),
      Right = new Vector4(plane.Right, Math.Min(billboard.Color.W, 1)),
      Up = new Vector4(plane.Up, 0),
      Source = new Vector4(source.X, source.Y, source.Width, source.Height),
      Color = new Vector4(color, billboard.IsAdditive ? 0 : 1)
    };
  }
}
