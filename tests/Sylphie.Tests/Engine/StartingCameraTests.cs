// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Sylphie.Engine;

namespace Sylphie.Tests.Engine;

/// <summary>What a game chooses when it creates a camera, which is the same in both of them.</summary>
public sealed class StartingCameraTests {
  private const float DEGREE = MathF.PI / 180;
  private const float QUARTER = MathF.PI / 2;
  private const float WIDE = 16f / 9;

  /// <summary>Angles around the target and elevations, in degrees, in both cameras.</summary>
  public static TheoryData<bool, float, float> Angles
    => new MatrixTheoryData<bool, float, float>([false, true], [0, 20, -75, 180, 360], [10, 19, 30, 80]);

  /// <summary>A game that chooses nothing sees what it always saw, to the last bit.</summary>
  [Theory]
  [InlineData(false)]
  [InlineData(true)]
  public void WithoutThemTheMatricesAreTheSame(bool hasPerspective) {
    var target = new Vector3(3, 1, -2);
    ICamera camera = hasPerspective
      ? new PerspectiveCamera { Target = target }
      : new OrbitCamera { Target = target };
    for (var quarter = 0; quarter < 4; quarter++) {
      var yaw = (quarter + 0.5f) * QUARTER;
      var direction = new Vector3(MathF.Cos(MathF.PI / 6) * MathF.Sin(yaw), MathF.Sin(MathF.PI / 6),
        MathF.Cos(MathF.PI / 6) * MathF.Cos(yaw));
      var distance = hasPerspective ? 13 / (2 * MathF.Tan(MathF.PI / 9 / 2)) : 40;
      Assert.Equal(Matrix4x4.CreateLookAt(target + direction * distance, target, Vector3.UnitY), camera.View);
      Assert.Equal(hasPerspective
          ? Matrix4x4.CreatePerspectiveFieldOfView(MathF.PI / 9, WIDE, camera.Planes.Near, camera.Planes.Far)
          : Matrix4x4.CreateOrthographic(13 * WIDE, 13, 0.1f, 80),
        camera.GetProjection(WIDE));
      camera.Turn(1);
      camera.Update(OrbitCamera.TURN_SECONDS);
    }
  }

  [Theory]
  [MemberData(nameof(Angles))]
  public void LooksFromTheChosenAngle(bool hasPerspective, float yaw, float elevation) {
    var camera = Create(hasPerspective, yaw, elevation);
    var (up, across) = MathF.SinCos(elevation * DEGREE);
    var (side, front) = MathF.SinCos(yaw * DEGREE);
    AssertNear(new Vector3(across * side, up, across * front), camera.Direction);
    AssertNear(new Vector3(front, 0, -side), camera.Right);
    Assert.Equal(yaw * DEGREE, camera.Yaw, 5);
    AssertNear(new Vector3(0, 0, -camera.Distance), Vector3.Transform(camera.Target, camera.View));
  }

  /// <summary>The turns are still quarters, and four of them come back.</summary>
  [Theory]
  [MemberData(nameof(Angles))]
  public void TurnsFromTheChosenAngle(bool hasPerspective, float yaw, float elevation) {
    var camera = Create(hasPerspective, yaw, elevation);
    var start = camera.Direction;
    camera.Turn(1);
    camera.Update(OrbitCamera.TURN_SECONDS / 2);
    Assert.Equal(yaw * DEGREE + QUARTER / 2, camera.Yaw, 4);
    camera.Update(OrbitCamera.TURN_SECONDS);
    Assert.Equal(yaw * DEGREE + QUARTER, camera.Yaw, 4);
    AssertNear(new Vector3(start.Z, start.Y, -start.X), camera.Direction);
    camera.Turn(3);
    camera.Update(2);
    AssertNear(start, camera.Direction);
  }

  [Theory]
  [MemberData(nameof(Angles))]
  public void PickingAgreesWithTheMatrices(bool hasPerspective, float yaw, float elevation) {
    var camera = Create(hasPerspective, yaw, elevation);
    camera.Turn(1);
    camera.Zoom(2);
    foreach (var seconds in new[] { 0, 0.1f, 1 }) {
      camera.Update(seconds);
      var toScreen = camera.View * camera.GetProjection(WIDE);
      foreach (var place in new[] { new Vector2(0.5f), new Vector2(0.1f, 0.8f), new Vector2(0.9f, 0.3f) }) {
        var ray = camera.GetRay(place, WIDE);
        var point = ray.Origin + ray.Direction * camera.Distance;
        AssertNear(new Vector3(place, 0), new Vector3(camera.Project(point, WIDE)!.Value, 0));
        var clip = Vector4.Transform(new Vector4(point, 1), toScreen);
        AssertNear(new Vector3(place, 0), new Vector3(clip.X / clip.W / 2 + 0.5f, 0.5f - clip.Y / clip.W / 2, 0));
        Assert.Equal(-Vector3.Transform(point, camera.View).Z, camera.GetDepth(point), 3);
      }
    }
  }

  [Theory]
  [InlineData(false, OrbitCamera.MINIMUM_HEIGHT)]
  [InlineData(true, OrbitCamera.MINIMUM_HEIGHT)]
  [InlineData(false, 14)]
  [InlineData(true, 14)]
  [InlineData(false, OrbitCamera.MAXIMUM_HEIGHT)]
  [InlineData(true, OrbitCamera.MAXIMUM_HEIGHT)]
  public void StartsAtTheChosenHeight(bool hasPerspective, float height) {
    ICamera camera = hasPerspective
      ? new PerspectiveCamera { StartingHeight = height }
      : new OrbitCamera { StartingHeight = height };
    Assert.Equal(height, camera.Height);
    // It stays there, and the zoom counts from there.
    camera.Update(5);
    Assert.Equal(height, camera.Height);
    camera.Zoom(height > 10 ? 2 : -2);
    camera.Update(5);
    Assert.Equal(height + (height > 10 ? -2 : 2), camera.Height, 3);
  }

  /// <summary>A game can read them to come back, whatever the player did since.</summary>
  [Fact]
  public void TheyStayAsTheyWereChosen() {
    var orbit = new OrbitCamera { StartingYaw = 1, StartingHeight = 9 };
    var perspective = new PerspectiveCamera { StartingYaw = 1, StartingHeight = 9 };
    foreach (var camera in new ICamera[] { orbit, perspective }) {
      camera.Turn(1);
      camera.Zoom(-3);
      camera.Update(5);
    }

    Assert.Equal((1, 9), (orbit.StartingYaw, orbit.StartingHeight));
    Assert.Equal((1, 9), (perspective.StartingYaw, perspective.StartingHeight));
  }

  /// <summary>Someone who changes from one camera to the other sees the same thing at the target.</summary>
  [Fact]
  public void BothCamerasCanStartTheSame() {
    var (orbit, perspective) = (Create(false, 20, 19), Create(true, 20, 19));
    Assert.Equal((orbit.Direction, orbit.Right, orbit.Yaw),
      (perspective.Direction, perspective.Right, perspective.Yaw));
  }

  /// <summary>
  ///   From a low angle, the ground on the screen goes far to both sides of the target. None of it can be cut, with the
  ///   most zoomed out view, also where the ground is a meter under the target.
  /// </summary>
  [Theory]
  [InlineData(10)]
  [InlineData(11)]
  [InlineData(14)]
  [InlineData(19)]
  [InlineData(30)]
  [InlineData(80)]
  public void TheGroundIsInsideThePlanes(float elevation) {
    var camera = new OrbitCamera {
      Elevation = ToElevation(elevation), StartingHeight = OrbitCamera.MAXIMUM_HEIGHT, Target = new Vector3(0, 1, 0)
    };
    foreach (var y in new[] { 0, 1 })
      foreach (var ground in new[] { 0, 1 }) {
        var place = camera.GetRay(new Vector2(0.5f, y), WIDE).HitPlane(ground);
        Assert.NotNull(place);
        Assert.InRange(camera.GetDepth(place.Value), camera.Planes.Near, camera.Planes.Far);
      }
  }

  [Theory]
  [InlineData(float.NaN)]
  [InlineData(float.PositiveInfinity)]
  [InlineData(float.NegativeInfinity)]
  [InlineData(MathF.Tau + 0.001f)]
  [InlineData(-MathF.Tau - 0.001f)]
  public void RejectsAnglesOutOfTheLimits(float value) {
    Assert.Throws<ArgumentOutOfRangeException>("StartingYaw", () => new OrbitCamera { StartingYaw = value });
    Assert.Throws<ArgumentOutOfRangeException>("StartingYaw", () => new PerspectiveCamera { StartingYaw = value });
  }

  [Theory]
  [InlineData(float.NaN)]
  [InlineData(float.PositiveInfinity)]
  [InlineData(OrbitCamera.MINIMUM_HEIGHT - 0.001f)]
  [InlineData(OrbitCamera.MAXIMUM_HEIGHT + 0.001f)]
  public void RejectsHeightsOutOfTheLimits(float value) {
    Assert.Throws<ArgumentOutOfRangeException>("StartingHeight", () => new OrbitCamera { StartingHeight = value });
    Assert.Throws<ArgumentOutOfRangeException>("StartingHeight",
      () => new PerspectiveCamera { StartingHeight = value });
  }

  [Theory]
  [InlineData(float.NaN)]
  [InlineData(PerspectiveCamera.MINIMUM_ELEVATION - 0.001f)]
  [InlineData(PerspectiveCamera.MAXIMUM_ELEVATION + 0.001f)]
  public void TheOtherCameraHasTheSameLimitsOfElevation(float value)
    => Assert.Throws<ArgumentOutOfRangeException>("Elevation", () => new OrbitCamera { Elevation = value });

  private static ICamera Create(bool hasPerspective, float yaw, float elevation) {
    var target = new Vector3(3, 1, -2);
    return hasPerspective
      ? new PerspectiveCamera { StartingYaw = yaw * DEGREE, Elevation = ToElevation(elevation), Target = target }
      : new OrbitCamera { StartingYaw = yaw * DEGREE, Elevation = ToElevation(elevation), Target = target };
  }

  // The ends of the limits, in degrees, can be a little out of them in radians.
  private static float ToElevation(float degrees)
    => Math.Clamp(degrees * DEGREE, PerspectiveCamera.MINIMUM_ELEVATION, PerspectiveCamera.MAXIMUM_ELEVATION);

  private static void AssertNear(Vector3 expected, Vector3 actual)
    => Assert.True(Vector3.Distance(expected, actual) < 0.0005f, $"Expected {expected}, but it was {actual}.");
}
