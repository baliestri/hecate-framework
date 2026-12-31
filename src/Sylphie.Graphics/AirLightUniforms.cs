// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using System.Runtime.InteropServices;

namespace Sylphie.Graphics;

/// <summary>Matches the <c>AirLight</c> buffer of AirGrid.hlsl, which fills the grid.</summary>
[StructLayout(LayoutKind.Sequential)]
internal struct AirLightUniforms {
  internal AirUniforms Place;

  /// <summary>The lines of <see cref="AirRays" />, with the columns and the rows of the grid in the first two W.</summary>
  internal Vector4 Start;

  internal Vector4 StartAcross;
  internal Vector4 StartUp;
  internal Vector4 Step;
  internal Vector4 StepAcross;
  internal Vector4 StepUp;

  /// <summary>Color of the air, and its density in W.</summary>
  internal Vector4 Color;

  internal Vector4 Ambient;
  internal Vector4 SunColor;
  internal Vector4 LightGrid;
  internal Vector4 LightRows;
  internal FogUniforms Fog;
  internal Matrix4x4 LightViewProjection;

  internal static AirLightUniforms Create(RenderFrame frame, in SceneArea area, in AirGrid grid, in ShadowArea shadow,
    LightGrid lights) {
    var rays = AirRays.Create(frame.View, frame.Projection, grid);
    return new AirLightUniforms {
      Place = AirUniforms.Create(frame, area, grid, rays),
      Start = new Vector4(rays.Start, grid.Columns),
      StartAcross = new Vector4(rays.StartAcross, grid.Rows),
      StartUp = new Vector4(rays.StartUp, 0),
      Step = new Vector4(rays.Step, 0),
      StepAcross = new Vector4(rays.StepAcross, 0),
      StepUp = new Vector4(rays.StepUp, 0),
      Color = new Vector4(frame.Air.Color, frame.Air.Density),
      Ambient = new Vector4(BillboardData.GetAmbient(frame), 0),
      SunColor = new Vector4(frame.SunColor, 0),
      LightGrid = new Vector4(lights.OriginX, lights.OriginZ, 1 / lights.CellSize, lights.Columns),
      LightRows = new Vector4(lights.Rows, 0, 0, 0),
      Fog = FogUniforms.Create(frame),
      LightViewProjection = shadow.ViewProjection
    };
  }
}
