// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Sylphie.Graphics;

namespace Sylphie.Tests.Graphics;

public sealed class LightGridTests {
  private readonly LightGrid _grid = new();

  [Theory]
  [InlineData(1, 8, 7)]
  [InlineData(2, 64, 30)]
  [InlineData(3, 256, 30)]
  [InlineData(4, 256, 400)]
  public void EveryPointFindsTheLightsThatReachIt(int seed, int count, float side) {
    var random = new Random(seed);
    var lights = Scatter(random, count, side);
    _grid.Build(lights);
    for (var sample = 0; sample < 20_000; sample++) {
      var point = Next(random, side + 10);
      AssertFindsWhatReaches(lights, point);
    }
  }

  [Fact]
  public void ThePointsAtTheEndOfALightFindIt() {
    var random = new Random(5);
    var lights = Scatter(random, 64, 1000); // Far from the origin, where the numbers have fewer decimals.
    _grid.Build(lights);
    for (var sample = 0; sample < 20_000; sample++) {
      var light = lights[sample % lights.Length];
      var (sine, cosine) = MathF.SinCos(random.NextSingle() * MathF.Tau);
      AssertFindsWhatReaches(lights, light.Position + new Vector3(cosine, 0, sine) * light.Radius * 0.99999f);
    }
  }

  [Fact]
  public void ALightThatEndsRightBeforeACellIsInIt() {
    _grid.Build([Lamp(Vector3.Zero, 4), Lamp(Vector3.Zero, 1)]);
    var end = _grid.OriginX + 6; // Where a cell starts, almost 2 meters from the center.
    _grid.Build([Lamp(Vector3.Zero, 4), Lamp(Vector3.Zero, end - 0.005f)]);
    Assert.Equal([0u, 1u], Find(new Vector3(end + 0.5f, 0, 0)).ToArray());
    Assert.Equal([0u], Find(new Vector3(end + 1.5f, 0, 0)).ToArray());
  }

  [Fact]
  public void TheLightsOfACellKeepTheOrderOfTheFrame() {
    _grid.Build(Scatter(new Random(6), 256, 10));
    var longest = 0;
    for (var cell = 0; cell < _grid.Columns * _grid.Rows; cell++) {
      var found = GetCell(cell).ToArray();
      Assert.Equal(found.Order().Distinct(), found);
      longest = Math.Max(longest, found.Length);
    }

    Assert.True(longest > 10);
  }

  [Fact]
  public void ACellIgnoresTheLightsThatAreFar() {
    var lights = new PointLight[64];
    for (var index = 0; index < lights.Length; index++) {
      var (row, column) = Math.DivRem(index, 8);
      lights[index] = Lamp(new Vector3(column * 8, 2, row * 8), 3);
    }

    _grid.Build(lights);
    for (var cell = 0; cell < _grid.Columns * _grid.Rows; cell++) Assert.InRange(GetCell(cell).Length, 0, 4);

    Assert.Equal([9u], Find(new Vector3(8, 0, 8)).ToArray());
    Assert.True(Find(new Vector3(4, 0, 4)).IsEmpty);
  }

  [Fact]
  public void TheHeightDoesNotChangeTheCell() {
    _grid.Build([Lamp(new Vector3(1, 50, 1), 2)]);
    Assert.Equal([0u], Find(new Vector3(1, -20, 1)).ToArray());
  }

  [Fact]
  public void AFrameWithoutLightsHasOneEmptyCell() {
    _grid.Build([Lamp(Vector3.Zero, 5)]);
    _grid.Build([]);
    Assert.Equal((1, 1), (_grid.Columns, _grid.Rows));
    Assert.Equal([2u, 2u], _grid.Data.ToArray());
  }

  [Theory]
  [InlineData(0)]
  [InlineData(-3)]
  [InlineData(float.NaN)]
  public void ALightWithoutRadiusIsInNoCell(float radius) {
    _grid.Build([Lamp(new Vector3(500, 0, 0), radius), Lamp(Vector3.Zero, 4)]);
    Assert.InRange(_grid.Columns, 1, 10);
    Assert.Equal([1u], Find(Vector3.Zero).ToArray());
  }

  [Theory]
  [InlineData(1e5f)]
  [InlineData(float.MaxValue)]
  [InlineData(float.PositiveInfinity)]
  public void ALightThatReachesEverythingIsInEveryCell(float radius) {
    _grid.Build([Lamp(Vector3.Zero, 4), Lamp(new Vector3(3, 1, 0), radius)]);
    Assert.InRange(_grid.Columns * _grid.Rows, 1, LightGrid.MAXIMUM_SIDE * LightGrid.MAXIMUM_SIDE);
    foreach (var point in (Vector3[])[Vector3.Zero, new Vector3(1000, 0, -1000), new Vector3(-50_000, 3, 50_000)])
      Assert.Contains(1u, Find(point).ToArray());
  }

  [Fact]
  public void TheCellsGrowWithTheSpaceBetweenTheLights() {
    _grid.Build([Lamp(Vector3.Zero, 4), Lamp(new Vector3(8, 0, 0), 4)]);
    Assert.Equal(1, _grid.CellSize);
    _grid.Build([Lamp(new Vector3(-500, 0, 0), 4), Lamp(new Vector3(500, 0, 0), 4)]);
    Assert.InRange(_grid.CellSize, 1008f / LightGrid.MAXIMUM_SIDE, 1100f / LightGrid.MAXIMUM_SIDE);
    Assert.InRange(_grid.Columns, 1, LightGrid.MAXIMUM_SIDE);
    Assert.InRange(_grid.Rows, 1, 2);
  }

  [Fact]
  public void BuildingAgainAllocatesNothing() {
    var random = new Random(7);
    var frames = Enumerable.Range(0, 20).Select(index => Scatter(random, 256 - index, 30)).ToArray();
    _grid.Build([.. Enumerable.Repeat(Lamp(Vector3.Zero, 100), 256)]); // The most that a grid can hold.
    var before = GC.GetAllocatedBytesForCurrentThread();
    foreach (var lights in frames) _grid.Build(lights);

    Assert.Equal(before, GC.GetAllocatedBytesForCurrentThread());
  }

  private void AssertFindsWhatReaches(PointLight[] lights, Vector3 point) {
    var found = Find(point);
    for (var index = 0; index < lights.Length; index++)
      if (Vector3.Distance(lights[index].Position, point) < lights[index].Radius) {
        Assert.True(found.Contains((uint)index), $"{point} does not find {lights[index]}.");
      }
  }

  /// <summary>Does the same as the shader.</summary>
  private ReadOnlySpan<uint> Find(Vector3 point) {
    var inverse = 1 / _grid.CellSize;
    var column = MathF.Floor((point.X - _grid.OriginX) * inverse);
    var row = MathF.Floor((point.Z - _grid.OriginZ) * inverse);
    return column >= 0 && row >= 0 && column < _grid.Columns && row < _grid.Rows
      ? GetCell((int)row * _grid.Columns + (int)column)
      : [];
  }

  private ReadOnlySpan<uint> GetCell(int cell)
    => _grid.Data[(int)_grid.Data[cell]..(int)_grid.Data[cell + 1]];

  private static PointLight[] Scatter(Random random, int count, float side)
    => [.. Enumerable.Range(0, count).Select(_ => Lamp(Next(random, side), 0.5f + random.NextSingle() * 6))];

  private static Vector3 Next(Random random, float side)
    => new((random.NextSingle() - 0.5f) * side, random.NextSingle() * 4, (random.NextSingle() - 0.5f) * side);

  private static PointLight Lamp(Vector3 position, float radius)
    => new(position, radius, Vector3.One);
}
