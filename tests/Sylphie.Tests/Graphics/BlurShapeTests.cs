// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Sylphie.Graphics;

namespace Sylphie.Tests.Graphics;

public sealed class BlurShapeTests {
  private readonly static DepthOfField _focus = new(40, 3, 0.2f);

  public static TheoryData<int> Polygons => [.. Enumerable.Range(BlurShape.LEAST_SIDES, 6)];

  [Fact]
  public void IsADiscUntilAnotherOneIsChosen() {
    Assert.Equal(BlurShape.Disc, default);
    Assert.Equal(BlurShape.Disc, _focus.Shape);
    Assert.Equal(BlurShape.Disc, DepthOfField.Disabled.Shape);
    Assert.True(BlurShape.Disc.IsDisc);
    Assert.False(new BlurShape(3).IsDisc);
  }

  [Fact]
  public void DoesNotTurnTheBlurOn()
    => Assert.False(new DepthOfField { Shape = new BlurShape(6) }.IsEnabled);

  [Theory]
  [InlineData(0, 0)]
  [InlineData(0, 2)]
  [InlineData(3, 0)]
  [InlineData(6, -0.5f)]
  [InlineData(8, 1000)]
  public void AFrameKeepsTheOneThatItReceives(int sides, float rotation) {
    var frame = new RenderFrame { DepthOfField = _focus with { Shape = new BlurShape(sides, rotation) } };
    frame.Clear();
    Assert.Equal(new BlurShape(sides, rotation), frame.DepthOfField.Shape);
  }

  [Theory]
  [InlineData(-1, 0)]
  [InlineData(1, 0)]
  [InlineData(2, 0)]
  [InlineData(9, 0)]
  [InlineData(6, float.NaN)]
  [InlineData(6, float.PositiveInfinity)]
  [InlineData(0, float.NegativeInfinity)]
  public void RefusesValuesThatMakeNoSense(int sides, float rotation) {
    var frame = new RenderFrame { DepthOfField = _focus };
    Assert.Throws<ArgumentOutOfRangeException>(() =>
      frame.DepthOfField = _focus with { Shape = new BlurShape(sides, rotation) });
    Assert.Equal(_focus, frame.DepthOfField);
  }

  /// <summary>A polygon of size 1 has the area of a disc with a radius of 1.</summary>
  [Theory]
  [MemberData(nameof(Polygons))]
  public void ThePointsAreInRingsWithTheShapeOfThePolygon(int sides) {
    foreach (var rotation in new[] { 0, 0.4f, -2 }) {
      foreach (var point in FillRings(new BlurShape(sides, rotation))) {
        var ring = Measure(point, sides, rotation) * 4 - 0.5f;
        Assert.Equal(MathF.Round(ring), ring, 2);
        // The size that lets a point be seen is in the band of its ring.
        Assert.InRange(point.Z * 4, ring - 0.01f, ring + 1.01f);
      }
    }
  }

  [Theory]
  [MemberData(nameof(Polygons))]
  public void TheOutermostRingHasAPointInEachCorner(int sides) {
    var corner = GetRadius(sides) * 3.5f / 4;
    Assert.Equal(sides,
      FillRings(new BlurShape(sides, 0.3f)).Count(point => new Vector2(point.X, point.Y).Length() > corner * 0.999f));
  }

  /// <summary>A light with any radius gives all of its energy, so nothing jumps when the focus moves.</summary>
  [Theory]
  [MemberData(nameof(Polygons))]
  public void AsMuchIsFoundAsTheAreaThatIsSeen(int sides) {
    var points = FillRings(new BlurShape(sides));
    Assert.Equal(48, points.Sum(point => point.W), 3);
    Assert.All(points, point => Assert.InRange(point.W, 0.5f, 1.5f));
    var center = points.Aggregate(Vector2.Zero, (sum, point) => sum + new Vector2(point.X, point.Y) * point.W) / 48;
    Assert.True(center.Length() < 0.05f);
    for (var size = 0.1f; size <= 1; size += 0.01f)
      Assert.InRange(points.Where(point => point.Z < size).Sum(point => point.W) / 48, size * size - 0.04f,
        size * size + 0.04f);
  }

  [Theory]
  [MemberData(nameof(Polygons))]
  public void AFewPointsAreSpreadOverAllOfIt(int sides) {
    var points = FillSpiral(4800, new BlurShape(sides, 0.4f));
    Assert.All(points, point => Assert.Equal(Measure(point, sides, 0.4f), point.Z, 3));
    Assert.All(points, point => Assert.Equal(1, point.W));
    var parts = new int[sides, 4, 2];
    foreach (var point in points) {
      var turn = (MathF.Atan2(point.X, point.Y) - 0.4f) / MathF.Tau * sides;
      turn = turn < 0 ? turn + sides : turn;
      var side = Math.Min((int)turn, sides - 1);
      var half = MathF.PI / sides;
      var along = (MathF.Tan((turn - side) * 2 * half - half) / MathF.Tan(half) + 1) / 2;
      parts[side, Math.Clamp((int)(along * 4), 0, 3), point.Z < MathF.Sqrt(0.5f) ? 0 : 1]++;
    }

    var expected = points.Length / (sides * 8f);
    foreach (var found in parts) Assert.InRange(found, expected * 0.9f, expected * 1.1f);
  }

  /// <summary>A pixel looks for the light on the side opposite to the one that the light goes to.</summary>
  [Theory]
  [InlineData(0, 0, -1)]
  [InlineData(MathF.PI / 2, -1, 0)]
  [InlineData(-MathF.PI / 2, 1, 0)]
  [InlineData(MathF.PI, 0, 1)]
  public void ACornerPointsUpAndTurnsCounterclockwise(float rotation, float x, float y) {
    var points = FillRings(new BlurShape(3, rotation));
    var most = points.Max(point => Vector2.Dot(-new Vector2(point.X, point.Y), new Vector2(x, y)));
    var least = points.Min(point => Vector2.Dot(-new Vector2(point.X, point.Y), new Vector2(x, y)));
    // From the center, a corner is twice as far as a side.
    Assert.Equal(GetRadius(3) * 3.5f / 4, most, 3);
    Assert.Equal(-most / 2, least, 3);
  }

  [Theory]
  [InlineData(MathF.Tau)]
  [InlineData(-MathF.Tau)]
  public void AWholeTurnChangesNothing(float turn) {
    var points = FillRings(new BlurShape(5, 0.3f));
    var turned = FillRings(new BlurShape(5, 0.3f + turn));
    for (var index = 0; index < points.Length; index++)
      Assert.True(Vector4.Distance(points[index], turned[index]) < 0.0001f);
  }

  [Fact]
  public void ALittleTurnMovesEachPointALittle() {
    var last = FillRings(new BlurShape(3));
    for (var step = 1; step <= 1000; step++) {
      var next = FillRings(new BlurShape(3, step * 0.01f));
      for (var index = 0; index < next.Length; index++)
        Assert.True(Vector4.Distance(last[index], next[index]) < 0.017f);

      last = next;
    }
  }

  [Fact]
  public void KeepsTheShapeOfThePolygonWithAnyNumberThatIsFinite() {
    var points = FillRings(new BlurShape(3, float.MaxValue));
    Assert.All(points, point => Assert.True(float.IsFinite(point.X) && float.IsFinite(point.Y)));
    Assert.True(points.Max(point => new Vector2(point.X, point.Y).Length()) > 1.2f);
  }

  [Fact]
  public void HasAGroupForEachUseAndFollowsTheShape() {
    var points = new ShapePoints();
    foreach (var shape in new[]
               { new BlurShape(6, 0.2f), new BlurShape(3), new BlurShape(3), new BlurShape(6, 0.2f) }) {
      Vector4[] expected = [.. FillRings(shape), .. FillSpiral(8, shape)];
      Assert.Equal(expected, points.Get(shape));
    }
  }

  [Fact]
  public void ChangingItTakesNoMemory() {
    var frame = new RenderFrame();
    var points = new ShapePoints();
    Assert.Equal(0, Garbage.Measure(index =>
    {
      frame.DepthOfField = _focus with { Shape = new BlurShape(3 + index % 6, index) };
      _ = points.Get(frame.DepthOfField.Shape);
    }));
  }

  private static Vector4[] FillRings(BlurShape shape) {
    var points = new Vector4[ShapePoints.MANY];
    ShapePoints.FillRings(points, shape);
    return points;
  }

  private static Vector4[] FillSpiral(int count, BlurShape shape) {
    var points = new Vector4[count];
    ShapePoints.FillSpiral(points, shape);
    return points;
  }

  /// <summary>Returns how far the corners are.</summary>
  private static float GetRadius(int sides)
    => MathF.Sqrt(MathF.Tau / (sides * MathF.Sin(MathF.Tau / sides)));

  /// <summary>Returns the size of the polygon whose edge has the point that lights a pixel at the opposite place.</summary>
  private static float Measure(Vector4 point, int sides, float rotation) {
    var most = 0f;
    for (var side = 0; side < sides; side++) {
      // Up is -Y, and a turn to the left goes to -X.
      var (sine, cosine) = MathF.SinCos(rotation + (side + 0.5f) * MathF.Tau / sides);
      most = MathF.Max(most, Vector2.Dot(-new Vector2(point.X, point.Y), new Vector2(-sine, -cosine)));
    }

    return most / (GetRadius(sides) * MathF.Cos(MathF.PI / sides));
  }
}
