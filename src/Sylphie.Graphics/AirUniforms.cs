// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using System.Runtime.InteropServices;

namespace Sylphie.Graphics;

/// <summary>Where the air is, as Air.hlsl reads it.</summary>
[StructLayout(LayoutKind.Sequential)]
internal struct AirUniforms {
  /// <summary>Takes a pixel of the scene to a place of the grid, by a product with X and Y and a sum with Z and W.</summary>
  internal Vector4 Place;

  /// <summary>
  ///   Height at which what is seen at a place of the grid starts, at no distance from the camera: at the first corner in
  ///   X, and how much it changes across and up the grid in Y and Z. W has the closest distance that is seen.
  /// </summary>
  internal Vector4 Height;

  /// <summary>How much the height changes for each meter, in the same way. W has the farthest distance that is seen.</summary>
  internal Vector4 Slope;

  /// <summary>Gives the meters from the camera to a point of the world, by a product with it.</summary>
  internal Vector4 Plane;

  /// <summary>Top and bottom of all the air, with the patches.</summary>
  internal Vector4 Layer;

  internal static AirUniforms Create(RenderFrame frame, in SceneArea area, in AirGrid grid, in AirRays rays) {
    var size = new Vector2(grid.Columns, grid.Rows) * grid.Cell;
    // The Y of the pixels goes down, and only a part of them is in the window.
    var pixel = new Vector2(2 / (area.Width * area.Shown.X), -2 / (area.Height * area.Shown.Y)) / size;
    var corner = (new Vector2(-1, 1) - grid.First) / size;
    return new AirUniforms {
      Place = new Vector4(pixel, corner.X, corner.Y),
      Height = new Vector4(rays.Start.Y, rays.StartAcross.Y, rays.StartUp.Y,
        frame.Projection.M43 / frame.Projection.M33),
      Slope = new Vector4(rays.Step.Y, rays.StepAcross.Y, rays.StepUp.Y, Fog.GetFarthestDepth(frame.Projection)),
      Plane = new Vector4(-frame.View.M13, -frame.View.M23, -frame.View.M33, -frame.View.M43),
      Layer = FindLayer(frame)
    };
  }

  private static Vector4 FindLayer(RenderFrame frame) {
    var air = frame.Air;
    var (top, bottom) = air.IsEnabled ? (air.Top, air.Bottom) : (float.NegativeInfinity, float.PositiveInfinity);
    foreach (ref readonly var patch in frame.AirPatches)
      if (patch.IsEnabled) {
        top = MathF.Max(top, patch.Position.Y + patch.Radius.Y);
        bottom = MathF.Min(bottom, patch.Position.Y - patch.Radius.Y);
      }

    return new Vector4(top, bottom, 0, 0);
  }
}
