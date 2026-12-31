// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;

namespace Prototype.Hd2d.Tests;

public sealed class ObstacleTests {
  private const float RADIUS = 0.35f;

  [Fact]
  public void MovesFreely()
    => Assert.Equal(new Vector2(3, 4), Slide(new Vector2(1, 1), new Vector2(2, 3), Obstacle.Circle(-3, 0, 1)));

  [Fact]
  public void StopsAtAWall() {
    var end = Slide(Vector2.Zero, new Vector2(50, 0), Obstacle.Rectangle(5, 0, 0.1f, 4));
    AssertNear(new Vector2(4.95f - RADIUS, 0), end);
  }

  [Fact]
  public void SlidesOnAWall() {
    var end = Slide(Vector2.Zero, new Vector2(3, 2), Obstacle.Rectangle(2, 0, 2, 20));
    AssertNear(new Vector2(1 - RADIUS, 2), end);
    // Again, from the wall itself.
    AssertNear(new Vector2(1 - RADIUS, 5), Slide(end, new Vector2(2, 3), Obstacle.Rectangle(2, 0, 2, 20)));
  }

  /// <summary>Leaving a wall is as free as any other move.</summary>
  [Fact]
  public void LeavesAWall() {
    var wall = Obstacle.Rectangle(2, 0, 2, 20);
    var end = Slide(Vector2.Zero, new Vector2(3, 0), wall);
    AssertNear(end - new Vector2(2, 0), Slide(end, new Vector2(-2, 0), wall));
  }

  [Fact]
  public void StopsInACorner() {
    var end = Slide(Vector2.Zero, new Vector2(9, 9), Obstacle.Rectangle(3, 0, 2, 20), Obstacle.Rectangle(0, 3, 20, 2));
    AssertNear(new Vector2(2 - RADIUS), end);
  }

  /// <summary>The corner is round, so who touches it goes around it instead of stopping.</summary>
  [Fact]
  public void GoesAroundACorner() {
    var wall = Obstacle.Rectangle(2, 0, 2, 2);
    var place = new Vector2(0, 1.2f);
    for (var step = 0; step < 200; step++) place = Slide(place, new Vector2(0.04f, 0), wall);

    Assert.True(place.X > 4, $"It stopped at {place}.");
  }

  /// <summary>Random ways, with short and long steps: no point of them is inside of anything.</summary>
  [Fact]
  public void NothingIsCrossed() {
    var random = new Random(15);
    Obstacle[] obstacles = [
      Obstacle.Rectangle(-3, 2, 5, 4), Obstacle.Rectangle(3, 0, 0.05f, 6), Obstacle.Circle(0, -3, 0.12f),
      Obstacle.Circle(1, 3, 1), Obstacle.Rectangle(0, 6.5f, 20, 1), Obstacle.Rectangle(0, -6.5f, 20, 1),
      Obstacle.Rectangle(6.5f, 0, 1, 20), Obstacle.Rectangle(-6.5f, 0, 1, 20)
    ];
    for (var way = 0; way < 200; way++) {
      var place = new Vector2(0.8f, -1);
      for (var step = 0; step < 100; step++) {
        var seconds = way % 2 == 0 ? 0.001f + random.NextSingle() * 0.03f : random.NextSingle();
        var (sine, cosine) = MathF.SinCos(random.NextSingle() * MathF.Tau);
        var move = new Vector2(cosine, sine) * (seconds * 8);
        var end = Obstacle.Slide(obstacles, place, move, RADIUS);
        Assert.True(Vector2.Distance(place, end) <= move.Length() + 0.0001f, "It went farther than it could.");
        foreach (var obstacle in obstacles)
          Assert.True(obstacle.GetDistance(end) >= RADIUS - 0.0001f, $"{end} is inside of {obstacle}.");

        // The thin wall is the one that a check of only the end would miss.
        var isLeft = place.X < 3;
        if (MathF.Abs(place.Y) < 2 &&
            MathF.Abs(end.Y) < 2 &&
            move.Length() < 1) { Assert.Equal(isLeft, end.X < 3); }

        place = end;
      }
    }
  }

  [Fact]
  public void KnowsHowFarAPointIs() {
    var wall = Obstacle.Rectangle(0, 0, 4, 2);
    Assert.Equal(1, wall.GetDistance(new Vector2(3, 0)), 0.0001f);
    Assert.Equal(5, wall.GetDistance(new Vector2(5, 5)), 0.0001f);
    Assert.Equal(-1, wall.GetDistance(Vector2.Zero), 0.0001f);
    Assert.Equal(2, Obstacle.Circle(1, 0, 1).GetDistance(new Vector2(4, 0)), 0.0001f);
  }

  private static Vector2 Slide(Vector2 start, Vector2 move, params ReadOnlySpan<Obstacle> obstacles)
    => Obstacle.Slide(obstacles, start, move, RADIUS);

  private static void AssertNear(Vector2 expected, Vector2 found)
    => Assert.True(Vector2.Distance(expected, found) < 0.005f, $"Expected {expected}, and it is {found}.");
}
