// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Sylphie.Engine;
using Sylphie.Graphics;

namespace Sylphie.Tests.Graphics;

public sealed class CardAxesTests {
  private const float TOLERANCE = 0.0001f;

  [Fact]
  public void TheScreenHasTheAxesOfTheView() {
    var axes = CardAxes.OfScreen(Matrix4x4.CreateLookAt(new Vector3(5, 0, 0), Vector3.Zero, Vector3.UnitY));
    AssertNear(-Vector3.UnitZ, axes.Right);
    AssertNear(Vector3.UnitY, axes.Up);
  }

  [Fact]
  public void WhatStandsFacesTheFourViewsWithoutLeaning() {
    var camera = new OrbitCamera();
    for (var turn = 0; turn < 4; turn++) {
      var axes = CardAxes.Stand(CardAxes.OfScreen(camera.View));
      Assert.Equal(Vector3.UnitY, axes.Up);
      AssertNear(camera.Right, axes.Right);
      Assert.True(Vector3.Dot(Vector3.Cross(axes.Right, axes.Up), camera.Direction) > 0.8f);
      camera.Turn(1);
      camera.Update(10);
    }
  }

  /// <summary>The camera can look from above, almost from above, and from above and the side, and roll.</summary>
  [Theory]
  [InlineData(0, 10, 0, 0, 0, -1)]
  [InlineData(0, 10, 0, 1, 0, 0)]
  [InlineData(0.001f, 10, 0.001f, 0, 1, 0)]
  [InlineData(0, 0, 10, 1, 0, 0)]
  [InlineData(0, 0, 10, -1, 0, 0)]
  [InlineData(10, 5, 0, 0, 1, 1)]
  public void AnyCameraGivesAStandingDirection(float x, float y, float z, float upX, float upY, float upZ) {
    var screen = CardAxes.OfScreen(Matrix4x4.CreateLookAt(new Vector3(x, y, z), Vector3.Zero,
      new Vector3(upX, upY, upZ)));
    var axes = CardAxes.Stand(screen);
    Assert.Equal(Vector3.UnitY, axes.Up);
    Assert.Equal(0, axes.Right.Y);
    Assert.Equal(1, axes.Right.Length(), TOLERANCE);
  }

  [Fact]
  public void SeenFromAboveTheRightIsTheOneOfTheScreen() {
    var view = Matrix4x4.CreateLookAt(new Vector3(0, 10, 0), Vector3.Zero, -Vector3.UnitZ);
    AssertNear(Vector3.UnitX, CardAxes.Stand(CardAxes.OfScreen(view)).Right);
  }

  /// <summary>The camera lies on its side, so its right is the vertical, and what stands still faces it.</summary>
  [Fact]
  public void ACameraOnItsSideStillSeesWhatStands() {
    var view = Matrix4x4.CreateLookAt(new Vector3(0, 0, 10), Vector3.Zero, Vector3.UnitX);
    AssertNear(Vector3.UnitX, CardAxes.Stand(CardAxes.OfScreen(view)).Right);
  }

  [Theory]
  [InlineData(1, 1, 0, 0, 0, -1)]
  [InlineData(0, 0.1f, 1, 1, 0, 0)]
  [InlineData(0, 5, -1, -1, 0, 0)]
  public void TurnsToTheSunAroundTheVertical(float x, float y, float z, float rightX, float rightY, float rightZ) {
    var axes = CardAxes.TurnToSun(Vector3.Normalize(new Vector3(x, y, z)));
    Assert.Equal(Vector3.UnitY, axes.Up);
    AssertNear(new Vector3(rightX, rightY, rightZ), axes.Right);
  }

  [Theory]
  [InlineData(1)]
  [InlineData(-1)]
  public void TheSunRightAboveStillGivesADirection(float y) {
    var axes = CardAxes.TurnToSun(new Vector3(0, y, 0));
    AssertNear(Vector3.UnitX, axes.Right);
    Assert.Equal(Vector3.UnitY, axes.Up);
  }

  [Fact]
  public void AFixedOneFollowsItsOrientation() {
    var still = CardAxes.Turn(Quaternion.Identity);
    Assert.Equal((Vector3.UnitX, Vector3.UnitY), (still.Right, still.Up));

    // Lying on the ground, and twice as long as a unit.
    var lying = CardAxes.Turn(Quaternion.CreateFromAxisAngle(Vector3.UnitX, -MathF.PI / 2) * 2);
    AssertNear(Vector3.UnitX, lying.Right);
    AssertNear(-Vector3.UnitZ, lying.Up);
  }

  private static void AssertNear(Vector3 expected, Vector3 actual)
    => Assert.True(Vector3.Distance(expected, actual) < TOLERANCE, $"Expected {expected}, and it was {actual}.");
}
