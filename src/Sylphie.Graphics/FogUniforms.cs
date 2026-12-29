// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using System.Runtime.InteropServices;

namespace Sylphie.Graphics;

/// <summary>A <see cref="Fog" /> as Fog.hlsl reads it.</summary>
[StructLayout(LayoutKind.Sequential)]
internal struct FogUniforms {
  /// <summary>Linear color, and the density in W.</summary>
  internal Vector4 Color;

  /// <summary>Gives the meters from the start of the fog to a point of the world, by a product with it.</summary>
  internal Vector4 Plane;

  internal static FogUniforms Create(RenderFrame frame)
    => new() {
      Color = new Vector4(frame.Fog.Color, frame.Fog.Density),
      Plane = new Vector4(-frame.View.M13, -frame.View.M23, -frame.View.M33, -frame.View.M43 - frame.Fog.Start)
    };
}
