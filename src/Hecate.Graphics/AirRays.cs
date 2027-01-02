// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using System.Runtime.InteropServices;

namespace Hecate.Graphics;

/// <summary>
///   What is seen through each place of an <see cref="AirGrid" />, as lines in the world. The place goes from zero to one
///   on both axes, and the line starts at the plane of the camera and has a step for each meter in the direction that it
///   looks.
/// </summary>
/// <param name="Start">Start of the line at the first corner.</param>
/// <param name="StartAcross">How much the start changes from left to right.</param>
/// <param name="StartUp">How much the start changes from bottom to top.</param>
/// <param name="Step">Step at the first corner.</param>
/// <param name="StepAcross">How much the step changes from left to right.</param>
/// <param name="StepUp">How much the step changes from bottom to top.</param>
[StructLayout(LayoutKind.Auto)]
internal readonly record struct AirRays(
  Vector3 Start,
  Vector3 StartAcross,
  Vector3 StartUp,
  Vector3 Step,
  Vector3 StepAcross,
  Vector3 StepUp
) {
  /// <exception cref="ArgumentException">The view cannot be inverted.</exception>
  internal static AirRays Create(in Matrix4x4 view, in Matrix4x4 projection, in AirGrid grid) {
    if (!Matrix4x4.Invert(view, out var toWorld)) {
      throw new ArgumentException("The view cannot be inverted.", nameof(view));
    }

    // What the projection does, solved for X and Y at a distance.
    var size = new Vector2(grid.Columns, grid.Rows) * grid.Cell;
    var scale = new Vector2(1 / projection.M11, 1 / projection.M22);
    var start = (grid.First * projection.M44 - new Vector2(projection.M41, projection.M42)) * scale;
    var step = (new Vector2(projection.M31, projection.M32) - grid.First * projection.M34) * scale;
    var startChange = size * projection.M44 * scale;
    var stepChange = -size * projection.M34 * scale;
    return new AirRays(Vector3.Transform(new Vector3(start, 0), toWorld), Turn(startChange.X, 0, 0),
      Turn(0, startChange.Y, 0), Turn(step.X, step.Y, -1), Turn(stepChange.X, 0, 0), Turn(0, stepChange.Y, 0));

    Vector3 Turn(float x, float y, float z) {
      return Vector3.TransformNormal(new Vector3(x, y, z), toWorld);
    }
  }
}
