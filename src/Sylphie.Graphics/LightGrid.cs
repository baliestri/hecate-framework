// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;

namespace Sylphie.Graphics;

/// <summary>Divides the ground into cells and finds which lights can reach each one, whatever the height.</summary>
/// <remarks>It is reused between frames, and allocates only when the lists of a frame are the longest so far.</remarks>
internal sealed class LightGrid {
  /// <summary>Cells on each side, at most. They grow when the lights are more spread than that.</summary>
  internal const int MAXIMUM_SIDE = 32;

  /// <summary>Side of the smallest cell, in world units.</summary>
  private const float MINIMUM_CELL = 1;

  /// <summary>Part of a cell added to the reach of each light, because the GPU rounds in another way.</summary>
  private const float MARGIN = 0.01f;

  /// <summary>Reach of a light with no end, which keeps the numbers of the grid finite.</summary>
  private const float MAXIMUM_REACH = 1e6f;

  private readonly int[] _next = new int[MAXIMUM_SIDE * MAXIMUM_SIDE];
  private uint[] _data = [2, 2];
  private int _length = 2;

  /// <summary>Smallest X of the first cell.</summary>
  internal float OriginX { get; private set; }

  /// <summary>Smallest Z of the first cell.</summary>
  internal float OriginZ { get; private set; }

  /// <summary>Side of every cell, in world units.</summary>
  internal float CellSize { get; private set; } = MINIMUM_CELL;

  /// <summary>Number of cells along X.</summary>
  internal int Columns { get; private set; } = 1;

  /// <summary>Number of cells along Z.</summary>
  internal int Rows { get; private set; } = 1;

  /// <summary>
  ///   Where the list of each cell starts, row by row, then where the last one ends, and then the lists, with the
  ///   indices of the lights in the order of the frame.
  /// </summary>
  internal ReadOnlySpan<uint> Data => _data.AsSpan(0, _length);

  /// <summary>Replaces the cells with the ones of other lights.</summary>
  internal void Build(ReadOnlySpan<PointLight> lights) {
    Place(lights);
    var cells = Columns * Rows;
    var counts = _next.AsSpan(0, cells);
    counts.Clear();
    foreach (ref readonly var light in lights) Count(light, counts);

    var length = cells + 1;
    foreach (var count in counts) length += count;

    if (_data.Length < length) { _data = new uint[(int)BitOperations.RoundUpToPowerOf2((uint)length)]; }

    _length = length;
    var start = cells + 1;
    for (var cell = 0; cell < cells; cell++) {
      _data[cell] = (uint)start;
      (start, _next[cell]) = (start + _next[cell], start);
    }

    _data[cells] = (uint)start;
    for (var index = 0; index < lights.Length; index++) Write(lights[index], (uint)index);
  }

  /// <summary>Surrounds the reach of all the lights.</summary>
  private void Place(ReadOnlySpan<PointLight> lights) {
    var minimum = new Vector2(float.PositiveInfinity);
    var maximum = new Vector2(float.NegativeInfinity);
    foreach (ref readonly var light in lights) {
      if (!(light.Radius > 0)) { continue; }

      var center = new Vector2(light.Position.X, light.Position.Z);
      var reach = new Vector2(MathF.Min(light.Radius, MAXIMUM_REACH));
      minimum = Vector2.Min(minimum, center - reach);
      maximum = Vector2.Max(maximum, center + reach);
    }

    if (minimum.X > maximum.X) { minimum = maximum = Vector2.Zero; }

    // One cell less than the most, because the margin around the lights takes a part of the first and of the last.
    var size = maximum - minimum;
    CellSize = MathF.Max(MathF.Max(size.X, size.Y) / (MAXIMUM_SIDE - 1), MINIMUM_CELL);
    var margin = CellSize * MARGIN;
    (OriginX, OriginZ) = (minimum.X - margin, minimum.Y - margin);
    Columns = Math.Clamp((int)MathF.Ceiling((size.X + 2 * margin) / CellSize), 1, MAXIMUM_SIDE);
    Rows = Math.Clamp((int)MathF.Ceiling((size.Y + 2 * margin) / CellSize), 1, MAXIMUM_SIDE);
  }

  private void Count(in PointLight light, Span<int> counts) {
    var (first, last) = GetRows(light);
    for (var row = first; row <= last; row++) {
      var (left, right) = GetColumns(light, row);
      for (var column = left; column <= right; column++) counts[row * Columns + column]++;
    }
  }

  private void Write(in PointLight light, uint index) {
    var (first, last) = GetRows(light);
    for (var row = first; row <= last; row++) {
      var (left, right) = GetColumns(light, row);
      for (var column = left; column <= right; column++) _data[_next[row * Columns + column]++] = index;
    }
  }

  /// <summary>Returns the first and the last row that a light reaches. It reaches none when the last is less.</summary>
  private (int First, int Last) GetRows(in PointLight light) {
    if (!(light.Radius > 0)) { return (0, -1); }

    var center = (light.Position.Z - OriginZ) / CellSize;
    var reach = GetReach(light);
    return (ToCell(center - reach, Rows), ToCell(center + reach, Rows));
  }

  /// <summary>Returns the first and the last column that a light reaches in a row.</summary>
  private (int First, int Last) GetColumns(in PointLight light, int row) {
    var center = (light.Position.X - OriginX) / CellSize;
    var reach = GetReach(light);
    var z = (light.Position.Z - OriginZ) / CellSize;
    var distance = z - Math.Clamp(z, row, row + 1);
    var half = MathF.Sqrt(MathF.Max(reach * reach - distance * distance, 0));
    return (ToCell(center - half, Columns), ToCell(center + half, Columns));
  }

  /// <summary>Returns how many cells a light reaches to each side of its center, with the margin.</summary>
  private float GetReach(in PointLight light)
    => MathF.Min(light.Radius, MAXIMUM_REACH) / CellSize + MARGIN;

  private static int ToCell(float value, int count)
    => Math.Clamp((int)MathF.Floor(value), 0, count - 1);
}
