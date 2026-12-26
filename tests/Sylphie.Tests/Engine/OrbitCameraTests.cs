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

  [Fact]
  public void TargetProjectsToTheCenterOfTheScreen() {
    var camera = new OrbitCamera { Target = new Vector3(2, 0, -1) };
    var clip = Vector4.Transform(new Vector4(camera.Target, 1), camera.View * camera.GetProjection(16f / 9));
    Assert.Equal(0, clip.X, 4);
    Assert.Equal(0, clip.Y, 4);
    Assert.InRange(clip.Z, 0, 1);
  }
}
