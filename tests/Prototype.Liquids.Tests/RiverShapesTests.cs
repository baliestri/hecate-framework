// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Sylphie.Assets;

namespace Prototype.Liquids.Tests;

public sealed class RiverShapesTests {
  private readonly RiverParts _water = RiverShapes.CreateWater();

  /// <summary>A vertex that is not the same would be a seam, or a jump of the foam.</summary>
  [Fact]
  public void ThePartsHaveTheSameVerticesWhereTheyMeet() {
    AssertMeet(_water.Slope.Vertices[^2..], _water.Fall.Vertices[..2]);
    // The water that falls goes into another that is flat, so only the sides to where they look are not the same.
    Assert.All(_water.Fall.Vertices[^2..].ToArray(),
      last => Assert.Contains(last with { Normal = Vector3.UnitY }, _water.Pool.Vertices.ToArray()));

    static void AssertMeet(ReadOnlySpan<MeshVertex> first, ReadOnlySpan<MeshVertex> second) {
      Assert.Equal(first.ToArray(), second.ToArray());
    }
  }

  /// <summary>The coordinates are what makes the water run down, and run faster where it falls.</summary>
  [Fact]
  public void TheWaterRunsDownAndFallsFaster() {
    Assert.Equal(1, GetRate(_water.Slope, 0), 0.01f);
    Assert.All(Enumerable.Range(0, _water.Slope.Vertices.Length / 2 - 1),
      row => Assert.InRange(GetRate(_water.Slope, row), 0.3f, 1.01f));
    Assert.Equal(0.3f, GetRate(_water.Fall, _water.Fall.Vertices.Length / 2 - 2), 0.02f);

    // How much V grows in each meter along the middle.
    static float GetRate(MeshData part, int row) {
      var (near, far) = (GetMiddle(part, row), GetMiddle(part, row + 1));
      return (far.Way - near.Way) / Vector3.Distance(near.Place, far.Place);
    }

    static (Vector3 Place, float Way) GetMiddle(MeshData part, int row) {
      var (left, right) = (part.Vertices[row * 2], part.Vertices[row * 2 + 1]);
      Assert.Equal(left.TextureCoordinate.Y, right.TextureCoordinate.Y);
      // Across it, they are the meters from the middle.
      Assert.Equal(Vector3.Distance(left.Position, right.Position),
        right.TextureCoordinate.X - left.TextureCoordinate.X, 0.001f);
      return ((left.Position + right.Position) / 2, left.TextureCoordinate.Y);
    }
  }

  /// <summary>The foam starts before the edge, covers the fall, and ends in the pool.</summary>
  [Fact]
  public void TheFoamIsWhereTheWaterFalls() {
    Assert.Equal(0, _water.Slope.Vertices[0].Color.W);
    Assert.Equal(1, _water.Fall.Vertices[^1].Color.W);
    Assert.Equal(0, _water.Pool.Vertices[^1].Color.W);
    Assert.All([_water.Slope, _water.Fall, _water.Pool],
      part => Assert.All(part.Vertices.ToArray(), vertex => Assert.InRange(vertex.Color.W, 0, 1)));
  }

  /// <summary>Otherwise the side of the surface would be seen over the ground.</summary>
  [Fact]
  public void TheGroundHidesTheSidesOfTheWater() {
    var sides = _water.Slope.Vertices[..^2].ToArray()
      .Concat(_water.Pool.Vertices.ToArray().Where((_, index) => index % 4 is 0 or 3));
    Assert.All(sides, side =>
      Assert.True(RiverShapes.GetHeight(side.Position.X, side.Position.Z) > side.Position.Y));
  }

  [Fact]
  public void TheWaterHasABottom()
    => Assert.All([_water.Slope.Vertices[0], _water.Pool.Vertices[^2]], vertex =>
    {
      var middle = vertex.Position with { X = RiverShapes.GetMiddle(vertex.Position.Z) };
      Assert.InRange(vertex.Position.Y - RiverShapes.GetHeight(middle.X, middle.Z), 0.3f, 1.2f);
    });

  [Fact]
  public void TheWaterGoesFromOneEndOfTheGroundToTheOther() {
    Assert.Equal(-Shapes.GROUND_SIDE / 2, GetMiddle(_water.Slope.Vertices[0], _water.Slope.Vertices[1]), 0.0001f);
    Assert.Equal(Shapes.GROUND_SIDE / 2, GetMiddle(_water.Pool.Vertices[^4], _water.Pool.Vertices[^1]), 0.0001f);

    static float GetMiddle(MeshVertex left, MeshVertex right) {
      return (left.Position.Z + right.Position.Z) / 2;
    }
  }

  /// <summary>Otherwise there would be a dark line on the ground below the rock.</summary>
  [Fact]
  public void OnlyTheRockLooksToTheSide()
    => Assert.All(RiverShapes.CreateGround().Vertices.ToArray().Where(vertex => MathF.Abs(vertex.Position.X) > 8),
      vertex => Assert.True(vertex.Normal == Vector3.UnitZ || vertex.Normal.Y > 0.9f));

  /// <summary>What is behind the sheet of the fall is never in front of it.</summary>
  [Fact]
  public void TheFallIsInFrontOfTheRock()
    => Assert.All(_water.Fall.Vertices[2..].ToArray(), vertex =>
      Assert.True(RiverShapes.GetHeight(0, vertex.Position.Z) < vertex.Position.Y));
}
