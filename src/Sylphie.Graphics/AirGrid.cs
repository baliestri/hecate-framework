// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using System.Runtime.InteropServices;

namespace Sylphie.Graphics;

/// <summary>Columns of air that cover the screen, each one along what is seen through a square of it.</summary>
/// <param name="Columns">Columns from left to right, with the ones outside of the screen.</param>
/// <param name="Rows">Columns from bottom to top, with the ones outside of the screen.</param>
/// <param name="First">
///   Bottom left of the first one, where the screen goes from (-1, -1) at the bottom left to (1, 1).
/// </param>
/// <param name="Cell">Size of each one, in the same units.</param>
[StructLayout(LayoutKind.Auto)]
internal readonly record struct AirGrid(uint Columns, uint Rows, Vector2 First, Vector2 Cell) {
  /// <summary>Parts of each column, only where it has air. AirSpan.hlsl has the same number.</summary>
  internal const uint SLICES = 48;

  /// <summary>Columns in the height of the screen, at any resolution.</summary>
  private const float ROWS = 96;

  /// <summary>In a screen that is wider than this, the columns are larger.</summary>
  private const uint MOST_COLUMNS = 512;

  /// <summary>One column to each side, and one more for the grid to move under the screen.</summary>
  private const uint MARGIN = 3;

  /// <summary>How much of a column can be left out, so that a rounding error does not add one more.</summary>
  private const float TOLERANCE = 0.001f;

  internal static AirGrid Create(in Matrix4x4 view, in Matrix4x4 projection) {
    var aspect = GetAspect(projection);
    var rows = GetRows(aspect);
    var cell = new Vector2(2 / (rows * aspect), 2 / rows);
    var first = -Vector2.One - cell * 1.5f;
    if (projection.M34 == 0) {
      // Without a perspective, the columns can stay where they are in the world while the screen moves over them.
      var clip = Vector4.Transform(Vector4.Transform(Vector4.UnitW, view), projection);
      var origin = new Vector2(clip.X, clip.Y) / clip.W;
      var steps = (-Vector2.One - cell - origin) / cell;
      first = origin + new Vector2(MathF.Floor(steps.X), MathF.Floor(steps.Y)) * cell;
    }

    var size = GetSize(aspect);
    return new AirGrid(size.Columns, size.Rows, first, cell);
  }

  /// <summary>Returns the width of what a projection shows, for each unit of the height.</summary>
  internal static float GetAspect(in Matrix4x4 projection)
    => MathF.Abs(projection.M22 / projection.M11);

  /// <summary>Returns the columns of a grid, with the ones outside of the screen. Only the aspect changes them.</summary>
  internal static (uint Columns, uint Rows) GetSize(float aspect) {
    var rows = GetRows(aspect);
    return (Count(rows * aspect), Count(rows));

    static uint Count(float cells) {
      return (uint)MathF.Max(MathF.Ceiling(cells - TOLERANCE), 1) + MARGIN;
    }
  }

  /// <summary>Returns the columns in the height of the screen.</summary>
  private static float GetRows(float aspect)
    => MathF.Min(ROWS, (MOST_COLUMNS - MARGIN) / aspect);
}
