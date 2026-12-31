// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Sylphie.Engine;

namespace Prototype.Hd2d.Tests;

public sealed class WalkerTests {
  private readonly Walker _walker = new(Vector2.Zero, 0);

  /// <summary>Up is away from the camera, and right is the right of the screen, from every side.</summary>
  [Theory]
  [InlineData(false)]
  [InlineData(true)]
  public void MovesWithTheScreen(bool hasPerspective) {
    ICamera camera = hasPerspective ? new PerspectiveCamera() : new OrbitCamera();
    for (var turn = 0; turn < 4; turn++) {
      foreach (var stick in new[] { Vector2.UnitX, Vector2.UnitY, -Vector2.UnitX, -Vector2.UnitY }) {
        camera.Target = _walker.Feet;
        _walker.Update(stick, camera, [], 0.1f);
        var moved = camera.Project(_walker.Feet, 1)!.Value - new Vector2(0.5f);
        // On the screen, Y goes down.
        Assert.True(Vector2.Dot(Vector2.Normalize(moved), stick with { Y = -stick.Y }) > 0.999f, $"{stick}: {moved}");
      }

      camera.Turn(1);
      camera.Update(10);
    }
  }

  [Fact]
  public void HasTheSameSpeedInEveryDirection() {
    for (var index = 0; index < 16; index++) {
      var (sine, cosine) = MathF.SinCos(index * MathF.Tau / 16);
      var before = _walker.Place;
      // Two keys at once are longer than one.
      _walker.Update(new Vector2(cosine, sine) * 1.4f, new OrbitCamera(), [], 0.5f);
      Assert.Equal(Walker.SPEED * 0.5f, Vector2.Distance(before, _walker.Place), 0.001f);
    }
  }

  [Fact]
  public void WalksSlowlyWithTheStickAlmostStill() {
    _walker.Update(new Vector2(0.5f, 0), new OrbitCamera(), [], 1);
    Assert.Equal(Walker.SPEED / 2, _walker.Place.Length(), 0.001f);
    // The legs are as slow as the walk, so that the feet do not slide more.
    _walker.Update(new Vector2(0.5f, 0), new OrbitCamera(), [], 1);
    Assert.Equal(0.5f, _walker.Time, 0.001f);
  }

  /// <summary>Down on the screen is to the camera, which is the same angle.</summary>
  [Fact]
  public void LooksWhereItGoes() {
    var camera = new OrbitCamera();
    _walker.Update(-Vector2.UnitY, camera, [], 0.1f);
    Assert.Equal(0, Views.GetDirection(_walker.Facing, camera.Yaw));
    _walker.Update(new Vector2(1, -1), camera, [], 0.1f);
    Assert.Equal(1, Views.GetDirection(_walker.Facing, camera.Yaw));
    _walker.Update(-Vector2.UnitX, camera, [], 0.1f);
    Assert.Equal(6, Views.GetDirection(_walker.Facing, camera.Yaw));
  }

  [Fact]
  public void KeepsItsDirectionWhenItStops() {
    var camera = new OrbitCamera();
    _walker.Update(Vector2.UnitX, camera, [], 0.1f);
    var facing = _walker.Facing;
    Assert.NotEqual(0, facing);
    camera.Turn(1);
    camera.Update(10);
    _walker.Update(Vector2.Zero, camera, [], 0.1f);
    Assert.Equal(facing, _walker.Facing);
  }

  [Fact]
  public void CountsTheTimeOfEachPose() {
    var camera = new OrbitCamera();
    _walker.Update(Vector2.Zero, camera, [], 0.2f);
    _walker.Update(Vector2.Zero, camera, [], 0.2f);
    Assert.Equal((false, 0.4f), (_walker.IsWalking, _walker.Time));
    _walker.Update(Vector2.UnitX, camera, [], 0.1f);
    Assert.Equal((true, 0), (_walker.IsWalking, _walker.Time));
    _walker.Update(Vector2.UnitX, camera, [], 0.1f);
    Assert.Equal((true, 0.1f), (_walker.IsWalking, _walker.Time));
  }

  [Fact]
  public void StopsAtAnObstacle() {
    var camera = new OrbitCamera();
    var ahead = camera.Right * 2;
    _walker.Update(Vector2.UnitX, camera, [Obstacle.Circle(ahead.X, ahead.Z, 1)], 5);
    Assert.Equal(1 - Walker.RADIUS, _walker.Place.Length(), 0.005f);
  }

  /// <summary>Who pushes a wall stands, looks at it, and breathes, and walks again as soon as there is a way.</summary>
  [Fact]
  public void StandsWhenNothingMoves() {
    var camera = new OrbitCamera();
    var ahead = camera.Right * 2;
    Obstacle[] obstacles = [Obstacle.Circle(ahead.X, ahead.Z, 1)];
    for (var frame = 0; frame < 60; frame++) _walker.Update(Vector2.UnitX, camera, obstacles, 1 / 60f);

    Assert.False(_walker.IsWalking);
    Assert.InRange(_walker.Time, 0.5f, 1);
    Assert.Equal(2, Views.GetDirection(_walker.Facing, camera.Yaw));
    _walker.Update(-Vector2.UnitX, camera, obstacles, 1 / 60f);
    Assert.True(_walker.IsWalking);
  }

  /// <summary>
  ///   Along a wall, the legs are as slow as the body, but never so slow that they seem to have stopped.
  /// </summary>
  [Theory]
  [InlineData(60, 0.866f)]
  [InlineData(10, Walker.SLOWEST_STEP)]
  public void TheLegsFollowTheBodyAlongAWall(float degrees, float expected) {
    var camera = new OrbitCamera();
    camera.Turn(1);
    camera.Update(10);
    // The angle is the one between the way and the direction into the wall, which is X.
    var way = new Vector2(MathF.Cos(float.DegreesToRadians(degrees)), MathF.Sin(float.DegreesToRadians(degrees)));
    var right = new Vector2(camera.Right.X, camera.Right.Z);
    var away = -Vector2.Normalize(new Vector2(camera.Direction.X, camera.Direction.Z));
    var stick = new Vector2(Vector2.Dot(way, right), Vector2.Dot(way, away));
    Obstacle[] obstacles = [Obstacle.Rectangle(1, 0, 1, 100)];
    for (var frame = 0; frame < 30; frame++) _walker.Update(stick, camera, obstacles, 1 / 60f);

    var before = _walker.Time;
    for (var frame = 0; frame < 60; frame++) _walker.Update(stick, camera, obstacles, 1 / 60f);

    Assert.True(_walker.IsWalking);
    Assert.Equal(expected, _walker.Time - before, 0.01f);
  }

  /// <summary>A turn does not start the step again.</summary>
  [Fact]
  public void KeepsTheStepWhenItTurns() {
    var camera = new OrbitCamera();
    foreach (var stick in new[] { Vector2.UnitX, Vector2.UnitY, -Vector2.UnitX, -Vector2.UnitY })
      _walker.Update(stick, camera, [], 0.1f);

    // The first frame starts the walk.
    Assert.Equal(0.3f, _walker.Time, 0.001f);
  }
}
