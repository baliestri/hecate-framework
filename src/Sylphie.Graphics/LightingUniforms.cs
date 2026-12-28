// Copyright (c) Bruno Sales <me@baliestri.dev>. All rights reserved.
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
  internal LightVectors LightPositions;
  internal LightVectors LightColors;

  internal static LightingUniforms Create(RenderFrame frame, uint width, uint height, uint shadowSize,
    in ShadowArea shadow) {
    var result = new LightingUniforms {
      SunDirection = new Vector4(frame.SunDirection, shadow.Texel / shadow.Depth),
      SunColor = new Vector4(frame.SunColor, 0),
      AmbientSky = new Vector4(frame.AmbientSky, 0),
      AmbientGround = new Vector4(frame.AmbientGround, 0),
      Screen = new Vector4(1f / width, 1f / height, frame.Lights.Count, 1f / shadowSize)
    };
    for (var index = 0; index < frame.Lights.Count; index++) {
      var light = frame.Lights[index];
      result.LightPositions[index] = new Vector4(light.Position, light.Radius);
      result.LightColors[index] = new Vector4(light.Color, 0);
    }

    return result;
  }
}
