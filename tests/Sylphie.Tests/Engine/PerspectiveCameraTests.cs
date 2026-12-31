// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Sylphie.Engine;
using Sylphie.Graphics;

namespace Sylphie.Tests.Engine;

public sealed class PerspectiveCameraTests {
  private const float DEGREE = MathF.PI / 180;
  private const float WIDE = 16f / 9;

  /// <summary>The proportions of old, common, and very wide screens, and of one that stands.</summary>
  public static TheoryData<float> Aspects => [4f / 3, WIDE, 21f / 9, 9f / 16];

  /// <summary>Fields of view and elevations, in degrees, up to both ends of each one.</summary>
  public static TheoryData<float, float> Lenses
    => new MatrixTheoryData<float, float>([10, 20, 35, 60],
      [10, 15, 30, 45, 80]);

  [Fact]
  public void StartsNarrowAndWithTheElevationOfTheOtherCamera() {
    var camera = new PerspectiveCamera();
    Assert.Equal(20 * DEGREE, camera.FieldOfView, 5);
    Assert.Equal(new OrbitCamera().Direction, camera.Direction);
    Assert.Equal(36.86f, camera.Distance, 2);
  }

  [Theory]
  [MemberData(nameof(Lenses))]
  public void LooksFromTheElevation(float fieldOfView, float elevation) {
    var camera = Create(fieldOfView, elevation);
    Assert.Equal(MathF.Sin(elevation * DEGREE), camera.Direction.Y, 5);
    Assert.Equal(1, camera.Direction.Length(), 5);
  }

  /// <summary>The height at the target is what the zoom says, so the distance is what changes.</summary>
  [Theory]
  [InlineData(100, OrbitCamera.MINIMUM_HEIGHT, 19.85f)]
  [InlineData(-100, OrbitCamera.MAXIMUM_HEIGHT, 45.37f)]
  public void TheDistanceFollowsTheZoom(float steps, float height, float distance) {
    var camera = new PerspectiveCamera { Target = new Vector3(1, 2, 3) };
    camera.Zoom(steps);
    camera.Update(10);
    Assert.Equal(height, camera.Height, 3);
    Assert.Equal(distance, camera.Distance, 2);
    var top = camera.Target + Vector3.Cross(camera.Direction, camera.Right) * (height / 2);
    AssertNear(new Vector2(0.5f, 0), camera.Project(top, WIDE));
  }

  /// <summary>Someone who changes from one camera to the other sees the same thing at the target.</summary>
  [Fact]
  public void ShowsThePlaneOfTheTargetAsTheOtherCamera() {
    ICamera[] cameras = [new OrbitCamera(), new PerspectiveCamera()];
    foreach (var camera in cameras) camera.Target = new Vector3(4, 1, -7);

    for (var step = 0; step < 40; step++) {
      foreach (var camera in cameras) {
        if (step == 3) { camera.Turn(2); }

        if (step == 9) { camera.Zoom(3); }

        camera.Update(0.04f);
        Assert.Equal(camera.Distance, camera.GetDepth(camera.Target));
      }

      var (orbit, perspective) = (cameras[0], cameras[1]);
      Assert.Equal(orbit.Yaw, perspective.Yaw);
      Assert.Equal(orbit.Height, perspective.Height);
      Assert.Equal(orbit.Right, perspective.Right);
      var up = Vector3.Cross(orbit.Direction, orbit.Right);
      foreach (var place in new[] { Vector2.Zero, new Vector2(3, 2), new Vector2(-5, 3), new Vector2(6, -4) }) {
        var point = orbit.Target + orbit.Right * place.X + up * place.Y;
        AssertNear(orbit.Project(point, WIDE)!.Value, perspective.Project(point, WIDE));
      }
    }
  }

  [Fact]
  public void WhatIsFartherLooksSmaller() {
    var camera = new PerspectiveCamera();
    var back = Vector3.Normalize(camera.Direction with { Y = 0 });
    Assert.True(GetWidth(back * 5) > GetWidth(Vector3.Zero) * 1.1f);
    Assert.True(GetWidth(back * -5) < GetWidth(Vector3.Zero) * 0.9f);

    float GetWidth(Vector3 place) {
      return camera.Project(place + camera.Right, WIDE)!.Value.X - camera.Project(place, WIDE)!.Value.X;
    }
  }

  [Theory]
  [MemberData(nameof(Aspects))]
  public void ProjectIsTheInverseOfTheRay(float aspect) {
    var camera = CreateMoving();
    // At rest, in the middle of a turn, and in the middle of a zoom.
    foreach (var seconds in new[] { 0, 0.1f, 0.13f, 0.02f, 5 }) {
      camera.Update(seconds);
      foreach (var x in new[] { 0, 0.5f, 1 })
        foreach (var y in new[] { 0, 0.5f, 1 }) {
          var ray = camera.GetRay(new Vector2(x, y), aspect);
          Assert.Equal(1, ray.Direction.Length(), 5);
          foreach (var distance in new[] { 3, 30, 90 })
            AssertNear(new Vector2(x, y), camera.Project(ray.Origin + ray.Direction * distance, aspect));
        }
    }
  }

  /// <summary>The matrices are what the renderer draws with, so picking has to agree with them.</summary>
  [Theory]
  [MemberData(nameof(Aspects))]
  public void ProjectAndDepthAgreeWithTheMatrices(float aspect) {
    var camera = CreateMoving();
    camera.Update(0.1f);
    var toScreen = camera.View * camera.GetProjection(aspect);
    foreach (var place in new[] {
               Vector3.Zero, new Vector3(3, 0, -2), new Vector3(-8, 4, 5), new Vector3(0, -3, 60),
               camera.Direction * (camera.Distance - 1) + camera.Right
             }) {
      var point = camera.Target + place;
      var clip = Vector4.Transform(new Vector4(point, 1), toScreen);
      AssertNear(new Vector2(clip.X / clip.W * 0.5f + 0.5f, 0.5f - clip.Y / clip.W * 0.5f),
        camera.Project(point, aspect));
      Assert.Equal(clip.W, camera.GetDepth(point), 3);
    }
  }

  [Fact]
  public void WhatIsBehindTheCameraHasNoPlaceOnTheScreen() {
    var camera = new PerspectiveCamera { Target = new Vector3(1, 2, 3) };
    var eye = camera.Target + camera.Direction * camera.Distance;
    Assert.Null(camera.Project(eye, WIDE));
    Assert.Null(camera.Project(eye + camera.Right, WIDE));
    Assert.Null(camera.Project(eye + camera.Direction * 0.01f, WIDE));
    Assert.Null(camera.Project(eye + camera.Direction * 100, WIDE));
    Assert.True(camera.GetDepth(eye + camera.Direction * 5) < -4.9f);
    // Much closer than the closest plane, which has no say in it.
    Assert.NotNull(camera.Project(eye - camera.Direction * 0.01f, WIDE));
  }

  [Fact]
  public void WhatIsOutOfTheScreenHasAPlaceOutOfIt() {
    var camera = new PerspectiveCamera();
    Assert.True(camera.Project(camera.Right * 50, WIDE) is { X: > 1 });
    Assert.True(camera.Project(camera.Right * -50, WIDE) is { X: < 0 });
    Assert.True(camera.Project(Vector3.UnitY * 12, WIDE) is { Y: < 0 });
  }

  [Theory]
  [MemberData(nameof(Lenses))]
  public void ThePlanesAreAlwaysValid(float fieldOfView, float elevation) {
    foreach (var steps in new[] { -100, 0, 100 }) {
      var camera = Create(fieldOfView, elevation);
      camera.Zoom(steps);
      camera.Update(10);
      var (near, far) = camera.Planes;
      Assert.Equal(camera.Distance / 10, near, 4);
      Assert.InRange(far, camera.Distance * 1.1f, camera.Distance * 4.0001f);
      Assert.Equal(near, FindDepth(camera, 0), near * 0.001f);
      Assert.Equal(far, FindDepth(camera, 1), far * 0.001f);
    }

    // Where a depth of the screen is, in meters.
    static float FindDepth(PerspectiveCamera camera, float depth) {
      Assert.True(Matrix4x4.Invert(camera.GetProjection(WIDE), out var toView));
      var place = Vector4.Transform(new Vector4(0, 0, depth, 1), toView);
      return -place.Z / place.W;
    }
  }

  [Theory]
  [InlineData(100, 1.985f, 40)]
  [InlineData(0, 3.686f, 74.3f)]
  [InlineData(-100, 4.537f, 91.45f)]
  public void ThePlanesFollowTheZoom(float steps, float near, float far) {
    var camera = new PerspectiveCamera();
    camera.Zoom(steps);
    camera.Update(10);
    Assert.Equal(near, camera.Planes.Near, 0.01f);
    Assert.Equal(far, camera.Planes.Far, 0.1f);
  }

  /// <summary>Everything on the screen above a ground that is a fifth of the distance below the target.</summary>
  [Theory]
  [MemberData(nameof(Lenses))]
  public void NothingAboveTheLowestGroundIsTooFar(float fieldOfView, float elevation) {
    var camera = Create(fieldOfView, elevation);
    camera.Target = new Vector3(5, 3, -2);
    var lowest = camera.Target.Y - camera.Distance / 5;
    foreach (var x in new[] { 0, 0.5f, 1 }) {
      var hit = camera.GetRay(new Vector2(x, 0), WIDE).HitPlane(lowest);
      var depth = hit is { } ground ? camera.GetDepth(ground) : float.PositiveInfinity;
      // As close as possible: right there, or at the limit.
      Assert.Equal(MathF.Min(depth, camera.Distance * 4), camera.Planes.Far, camera.Distance * 0.001f);
    }
  }

  /// <summary>Around the elevation in which the top of the screen becomes level, and then looks at the sky.</summary>
  [Fact]
  public void AnAlmostLevelViewKeepsTheFarthestPlane() {
    foreach (var difference in new[] { -0.01f, -0.0000001f, 0, 0.0000001f, 0.01f }) {
      var camera = new PerspectiveCamera { FieldOfView = 40 * DEGREE, Elevation = 20 * DEGREE + difference };
      Assert.Equal(camera.Distance * 4, camera.Planes.Far, 0.01f);
    }
  }

  [Fact]
  public void AGameCanChooseThePlanes() {
    var camera = new PerspectiveCamera();
    var automatic = camera.Planes;
    camera.CustomPlanes = new ClipPlanes(0.5f, 300);
    Assert.Equal(new ClipPlanes(0.5f, 300), camera.Planes);
    Assert.Equal(300, Fog.GetFarthestDepth(camera.GetProjection(WIDE)), 0.1f);
    camera.Zoom(3);
    camera.Update(10);
    Assert.Equal(new ClipPlanes(0.5f, 300), camera.Planes);
    camera.Zoom(-3);
    camera.Update(10);
    camera.CustomPlanes = null;
    Assert.Equal(automatic.Far, camera.Planes.Far, 0.01f);
  }

  [Theory]
  [InlineData(0, 10)]
  [InlineData(-1, 10)]
  [InlineData(10, 10)]
  [InlineData(10, 9)]
  [InlineData(1, float.PositiveInfinity)]
  [InlineData(float.NaN, 10)]
  [InlineData(1, float.NaN)]
  public void RejectsPlanesThatShowNothing(float near, float far) {
    var camera = new PerspectiveCamera();
    Assert.Throws<ArgumentOutOfRangeException>(() => camera.CustomPlanes = new ClipPlanes(near, far));
    Assert.Null(camera.CustomPlanes);
  }

  [Theory]
  [InlineData(PerspectiveCamera.MINIMUM_FIELD_OF_VIEW - 0.001f)]
  [InlineData(PerspectiveCamera.MAXIMUM_FIELD_OF_VIEW + 0.001f)]
  [InlineData(float.NaN)]
  public void RejectsFieldsOfViewOutOfTheLimits(float value)
    => Assert.Throws<ArgumentOutOfRangeException>(() => new PerspectiveCamera { FieldOfView = value });

  [Theory]
  [InlineData(PerspectiveCamera.MINIMUM_ELEVATION - 0.001f)]
  [InlineData(PerspectiveCamera.MAXIMUM_ELEVATION + 0.001f)]
  [InlineData(float.NaN)]
  public void RejectsElevationsOutOfTheLimits(float value)
    => Assert.Throws<ArgumentOutOfRangeException>(() => new PerspectiveCamera { Elevation = value });

  [Theory]
  [InlineData(0)]
  [InlineData(-1)]
  [InlineData(float.NaN)]
  public void RejectsAScreenWithoutASize(float aspect) {
    var camera = new PerspectiveCamera();
    Assert.Throws<ArgumentOutOfRangeException>(() => camera.GetProjection(aspect));
    Assert.Throws<ArgumentOutOfRangeException>(() => camera.GetRay(Vector2.Zero, aspect));
    Assert.Throws<ArgumentOutOfRangeException>(() => camera.Project(Vector3.Zero, aspect));
  }

  [Fact]
  public void AFrameMakesNoGarbage() {
    ICamera[] cameras = [new OrbitCamera(), new PerspectiveCamera()];
    var sum = 0f;
    Assert.Equal(0, Garbage.Measure(() =>
    {
      foreach (var camera in cameras) {
        camera.Turn(1);
        camera.Zoom(0.1f);
        camera.Update(0.016f);
        sum += camera.View.M11 + camera.GetProjection(WIDE).M11 + camera.GetDepth(Vector3.One);
        sum += camera.GetRay(new Vector2(0.3f), WIDE).Direction.X + (camera.Project(Vector3.One, WIDE)?.X ?? 0);
      }
    }));
    Assert.True(float.IsFinite(sum));
  }

  private static PerspectiveCamera Create(float fieldOfView, float elevation)
    => new() {
      FieldOfView = Math.Clamp(fieldOfView * DEGREE, PerspectiveCamera.MINIMUM_FIELD_OF_VIEW,
        PerspectiveCamera.MAXIMUM_FIELD_OF_VIEW),
      Elevation = Math.Clamp(elevation * DEGREE, PerspectiveCamera.MINIMUM_ELEVATION,
        PerspectiveCamera.MAXIMUM_ELEVATION)
    };

  private static PerspectiveCamera CreateMoving() {
    var camera = new PerspectiveCamera { Target = new Vector3(12, 1, -30) };
    camera.Turn(1);
    camera.Zoom(4);
    return camera;
  }

  private static void AssertNear(Vector2 expected, Vector2? actual) {
    Assert.NotNull(actual);
    Assert.True(Vector2.Distance(expected, actual.Value) < 0.0002f, $"Expected {expected}, but it was {actual}.");
  }
}
