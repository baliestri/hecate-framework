// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using System.Runtime.InteropServices;

namespace Sylphie.Graphics;

/// <summary>A <see cref="Billboard" /> as Billboard.hlsl reads it: 64 bytes.</summary>
[StructLayout(LayoutKind.Sequential)]
internal struct BillboardData {
  /// <summary>Place of the pivot, and the rotation in W.</summary>
  internal Vector4 Place;

  /// <summary>Size in meters, and the pivot in Z and W.</summary>
  internal Vector4 Shape;

  /// <summary>Top left and size of the part of the image.</summary>
  internal Vector4 Source;

  /// <summary>Final color, already lit and multiplied by the opacity, and how much it covers what is behind in W.</summary>
  internal Vector4 Color;

  /// <summary>Returns the light that <see cref="BillboardLighting.Ambient" /> receives in a frame.</summary>
  internal static Vector3 GetAmbient(RenderFrame frame)
    => (frame.AmbientSky + frame.AmbientGround) / 2;

  /// <param name="billboard">Rectangle to convert.</param>
  /// <param name="ambient">Result of <see cref="GetAmbient" />.</param>
  internal static BillboardData Create(in Billboard billboard, Vector3 ambient) {
    var opacity = Math.Min(billboard.Color.W, 1);
    var light = billboard.Lighting is BillboardLighting.Ambient ? ambient : Vector3.One;
    var color = new Vector3(billboard.Color.X, billboard.Color.Y, billboard.Color.Z);
    var source = billboard.Source;
    return new BillboardData {
      Place = new Vector4(billboard.Position, billboard.Rotation),
      Shape = new Vector4(billboard.Size, billboard.Pivot.X, billboard.Pivot.Y),
      Source = new Vector4(source.X, source.Y, source.Width, source.Height),
      Color = new Vector4(color * (light + new Vector3(billboard.Emission)) * opacity,
        billboard.IsAdditive ? 0 : opacity)
    };
  }
}
