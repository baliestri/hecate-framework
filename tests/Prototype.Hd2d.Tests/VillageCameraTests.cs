// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Sylphie.Engine;

namespace Prototype.Hd2d.Tests;

public sealed class VillageCameraTests {
  private const float ASPECT = 16 / 9f;
  private const float STEP = 1 / 60f;

  [Fact]
  public void ShowsTheCameraThatWasChosen() {
    var camera = new VillageCamera();
    Assert.Equal(new OrbitCamera().GetProjection(ASPECT), camera.GetProjection(ASPECT));
    camera.HasPerspective = true;
    Assert.Equal(new PerspectiveCamera().GetProjection(ASPECT), camera.GetProjection(ASPECT));
    Assert.Equal(new PerspectiveCamera().Distance, camera.Distance);
  }

  /// <summary>
  ///   At every moment of two turns and of a zoom, while the target moves. The point at the target is at the center, and
  ///   the ones beside it and over it, at the same distance, stay where they were.
  /// </summary>
  [Fact]
  public void ChangingItNeverMovesWhatIsAtTheTarget() {
    var camera = new VillageCamera();
    camera.Turn(2);
    camera.Zoom(3);
    for (var frame = 0; frame < 60; frame++) {
      camera.Target += new Vector3(0.05f, 0, 0.02f);
      camera.Update(STEP);
      if (frame == 30) { camera.Zoom(-6); }

      camera.HasPerspective = false;
      var before = Look();
      camera.HasPerspective = true;
      var after = Look();
      Assert.Equal((before.Yaw, before.Height, before.Target), (after.Yaw, after.Height, after.Target));
      Assert.All(before.Points.Zip(after.Points),
        pair => Assert.True(Vector2.Distance(pair.First, pair.Second) < 0.0001f));
    }

    (float Yaw, float Height, Vector3 Target, Vector2[] Points) Look() {
      var up = Vector3.Cross(camera.Direction, camera.Right);
      Vector3[] points = [camera.Target, camera.Target + camera.Right * 2, camera.Target + up * 2];
      return (camera.Yaw, camera.Height, camera.Target, [.. points.Select(Find)]);
    }

    Vector2 Find(Vector3 point) {
      return camera.Project(point, ASPECT) ?? throw new InvalidOperationException("It is behind the camera.");
    }
  }

  /// <summary>A change in the middle of a turn does not start it again, and does not lose what is left of it.</summary>
  [Fact]
  public void ATurnGoesOnInTheOtherCamera() {
    var (camera, still) = (new VillageCamera(), new OrbitCamera());
    camera.Turn(1);
    still.Turn(1);
    for (var frame = 0; frame < 30; frame++) {
      camera.HasPerspective = frame % 2 == 1;
      camera.Update(STEP);
      still.Update(STEP);
      Assert.Equal(still.Yaw, camera.Yaw);
    }

    Assert.Equal(new OrbitCamera().Yaw + MathF.PI / 2, camera.Yaw, 0.001f);
  }
}
