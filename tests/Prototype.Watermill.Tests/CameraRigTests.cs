// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Sylphie.Engine;

namespace Prototype.Watermill.Tests;

public sealed class CameraRigTests {
  private const float STEP = 1 / 60f;

  [Theory]
  [InlineData(1)]
  [InlineData(-1)]
  public void StopsWhereThePlaceEnds(int side) {
    var rig = new CameraRig(Options.Parse(["--yaw", "30"]));
    var start = rig.Get(true).Target;
    Move(rig, side, 0, 10);
    foreach (var hasPerspective in new[] { true, false }) {
      var camera = rig.Get(hasPerspective);
      var expected = start + camera.Right * (side * CameraRig.REACH);
      Assert.InRange(Vector3.Distance(expected, camera.Target), 0, 0.01f);
    }
  }

  /// <summary>The first frame barely moves, and the camera goes on a little after the key is released.</summary>
  [Fact]
  public void StartsAndStopsSoftly() {
    var rig = new CameraRig(new Options());
    var start = rig.Get(true).Target.X;
    rig.Move(1, 0, STEP);
    Assert.InRange(rig.Get(true).Target.X - start, 0.0001f, 3 * STEP / 10);
    Move(rig, 1, 0, 1);
    var released = rig.Get(true).Target.X;
    rig.Move(0, 0, STEP);
    Assert.True(rig.Get(true).Target.X > released);
    Move(rig, 0, 0, 5);
    var stopped = rig.Get(true).Target.X;
    Move(rig, 0, 0, 1);
    Assert.Equal(stopped, rig.Get(true).Target.X, 4);
  }

  /// <summary>Nothing starts to move by itself, so the window opens with the shot of a capture.</summary>
  [Fact]
  public void StaysInTheShotWithoutKeys() {
    var options = new Options();
    var rig = new CameraRig(options);
    Move(rig, 0, 0, 1);
    Assert.Equal(options.CreateCamera().View, rig.Get(true).View);
    Assert.Equal(options.CreateCamera().GetProjection(1.5f), rig.Get(true).GetProjection(1.5f));
  }

  /// <summary>A zoom changes the distance to the target, and the planes are measured from it.</summary>
  [Fact]
  public void ThePlanesFollowTheZoom() {
    var rig = new CameraRig(new Options());
    Move(rig, 0, 1, 2);
    var camera = Assert.IsType<PerspectiveCamera>(rig.Get(true));
    Assert.Equal(OrbitCamera.MINIMUM_HEIGHT, camera.Height, 2);
    Assert.Equal(new ClipPlanes(camera.Distance * 0.2f, camera.Distance + 48), camera.Planes);
    Assert.Equal(camera.Height, rig.Get(false).Height, 3);
  }

  private static void Move(CameraRig rig, float side, float zoom, float seconds) {
    for (var time = 0f; time < seconds; time += STEP) rig.Move(side, zoom, STEP);
  }
}
