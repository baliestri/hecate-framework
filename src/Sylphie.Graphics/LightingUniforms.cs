// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using System.Runtime.InteropServices;

namespace Sylphie.Graphics;

/// <summary>Matches the <c>Lighting</c> buffer of Scene.hlsl.</summary>
[StructLayout(LayoutKind.Sequential)]
internal struct LightingUniforms {
  internal Vector4 SunDirection;
  internal Vector4 SunColor;
  internal Vector4 AmbientSky;
  internal Vector4 AmbientGround;
  internal Vector4 Screen;
  internal Vector4 Grid;
  internal FogUniforms Fog;
  internal FocusUniforms Focus;

  internal static LightingUniforms Create(RenderFrame frame, uint width, uint height, uint shadowSize,
    in ShadowArea shadow, LightGrid grid)
    => new() {
      SunDirection = new Vector4(frame.SunDirection, shadow.Texel / shadow.Depth),
      SunColor = new Vector4(frame.SunColor, 0),
      AmbientSky = new Vector4(frame.AmbientSky, 0),
      AmbientGround = new Vector4(frame.AmbientGround, 0),
      Screen = new Vector4(1f / width, 1f / height, grid.Rows, 1f / shadowSize),
      Grid = new Vector4(grid.OriginX, grid.OriginZ, 1 / grid.CellSize, grid.Columns),
      Fog = FogUniforms.Create(frame),
      Focus = FocusUniforms.Create(frame)
    };
}
