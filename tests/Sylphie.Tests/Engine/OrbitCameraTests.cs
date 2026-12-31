// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Sylphie.Engine;

namespace Sylphie.Tests.Engine;

public sealed class OrbitCameraTests {
  private const float QUARTER = MathF.PI / 2;

  [Fact]
  public void StartsLookingFromTheCorner() {
    var direction = new OrbitCamera().Direction;
    Assert.Equal(direction.X, direction.Z, 5);
    Assert.Equal(0.5f, direction.Y, 5);
  }

  [Theory]
  [InlineData(1, 0.3f, 1.5f)]
  [InlineData(-1, 0.3f, -0.5f)]
  [InlineData(1, 0.15f, 1)]
  [InlineData(2, 0.3f, 1.5f)]
  [InlineData(2, 0.6f, 2.5f)]
  public void PlaysQueuedTurnsInSequence(int quarters, float seconds, float expectedQuarters) {
    var camera = new OrbitCamera();
    camera.Turn(quarters);
    camera.Update(seconds);
    Assert.Equal(expectedQuarters * QUARTER, camera.Yaw, 4);
  }

  [Fact]
  public void IsAtItsDistanceFromTheTarget() {
    var camera = new OrbitCamera { Target = new Vector3(1, 2, 3) };
    Assert.Equal(-camera.Distance, Vector3.Transform(camera.Target, camera.View).Z, 4);
  }

  [Fact]
  public void ProjectIsTheInverseOfTheRay() {
    var camera = new OrbitCamera { Target = new Vector3(1, 2, 3) };
    camera.Turn(1);
    camera.Update(1);
    var point = new Vector2(0.2f, 0.7f);
    var floor = camera.GetRay(point, 1.6f).HitPlane(0)!.Value;
    Assert.True(Vector2.Distance(point, camera.Project(floor, 1.6f)) < 0.0001f);
  }

  /// <summary>Also in the middle of a turn, when nothing is aligned with the axes.</summary>
  [Theory]
  [InlineData(0)]
  [InlineData(0.1f)]
  [InlineData(1)]
  public void RightIsTheRightOfTheScreen(float seconds) {
    var camera = new OrbitCamera { Target = new Vector3(1, 2, 3) };
    camera.Turn(1);
    camera.Update(seconds);
    Assert.Equal(1, camera.Right.Length(), 5);
    var point = camera.Project(camera.Target + camera.Right, 1.6f);
    Assert.Equal(0.5f + 1 / (camera.Height * 1.6f), point.X, 4);
    Assert.Equal(0.5f, point.Y, 4);
  }

  [Fact]
  public void OppositeTurnsCancelOut() {
    var camera = new OrbitCamera();
    var before = camera.Yaw;
    camera.Turn(1);
    camera.Turn(-1);
    camera.Update(1);
    Assert.Equal(before, camera.Yaw);
  }

  [Fact]
  public void FourTurnsReturnToTheSameDirection() {
    var camera = new OrbitCamera();
    var before = camera.Direction;
    camera.Turn(4);
    camera.Update(2);
    Assert.True(Vector3.Distance(before, camera.Direction) < 0.0001f);
  }

  [Theory]
  [InlineData(100, OrbitCamera.MINIMUM_HEIGHT)]
  [InlineData(-100, OrbitCamera.MAXIMUM_HEIGHT)]
  public void ZoomStopsAtTheLimits(float steps, float expected) {
    var camera = new OrbitCamera();
    camera.Zoom(steps);
    camera.Update(10);
    Assert.Equal(expected, camera.Height, 3);
  }

  [Theory]
  [InlineData(0.5f, 0.5f)]
  [InlineData(0.2f, 0.7f)]
  [InlineData(0.9f, 0.1f)]
  public void RayPassesThroughThePointOfTheScreen(float x, float y) {
    var camera = new OrbitCamera { Target = new Vector3(1, 1, 2) };
    camera.Turn(1);
    camera.Update(0.1f);
    var hit = camera.GetRay(new Vector2(x, y), 1.5f).HitPlane(0);
    Assert.NotNull(hit);
    var clip = Vector4.Transform(new Vector4(hit.Value, 1), camera.View * camera.GetProjection(1.5f));
    Assert.Equal(x, clip.X / 2 + 0.5f, 3);
    Assert.Equal(y, 0.5f - clip.Y / 2, 3);
  }

  [Fact]
  public void TargetProjectsToTheCenterOfTheScreen() {
    var camera = new OrbitCamera { Target = new Vector3(2, 0, -1) };
    var clip = Vector4.Transform(new Vector4(camera.Target, 1), camera.View * camera.GetProjection(16f / 9));
    Assert.Equal(0, clip.X, 4);
    Assert.Equal(0, clip.Y, 4);
    Assert.InRange(clip.Z, 0, 1);
  }

  [Fact]
  public void DepthIsTheOneOfTheView() {
    var camera = new OrbitCamera { Target = new Vector3(1, 2, 3) };
    var point = new Vector3(4, 1, -6);
    Assert.Equal(-Vector3.Transform(point, camera.View).Z, camera.GetDepth(point), 4);
    Assert.Equal(new ClipPlanes(0.1f, 80), camera.Planes);
  }

  /// <summary>Without a perspective, what is behind the camera still has a place on the screen.</summary>
  [Fact]
  public void EveryPointHasAPlaceOnTheScreen() {
    var camera = new OrbitCamera();
    var behind = camera.Direction * 60 + camera.Right;
    Assert.True(camera.GetDepth(behind) < 0);
    Assert.Equal(camera.Project(behind, 1.6f), ((ICamera)camera).Project(behind, 1.6f));
  }
}
