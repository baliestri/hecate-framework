// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Sylphie.Engine;
using Sylphie.Graphics;

namespace Sylphie.Tests.Graphics;

public sealed class CardPlaneTests {
  private const float TOLERANCE = 0.0001f;
  private readonly static CardAxes _front = new(Vector3.UnitX, Vector3.UnitY);

  /// <summary>Two meters wide and four tall, with the feet at (1, 0, 5).</summary>
  private readonly static Billboard _person = new(new Vector3(1, 0, 5), new Vector2(2, 4), Vector4.One) {
    Facing = BillboardFacing.Upright, Pivot = new Vector2(0.5f, 0), Cutoff = 0.5f
  };

  [Fact]
  public void ThePivotStaysInThePosition() {
    var plane = CardPlane.Create(_person, _front);
    Assert.Equal(new Vector3(0, 0, 5), plane.Corner);
    Assert.Equal(new Vector3(2, 0, 0), plane.Right);
    Assert.Equal(new Vector3(0, 4, 0), plane.Up);
    Assert.Equal(new Vector3(1, 2, 5), plane.Center);
  }

  [Fact]
  public void TurnsAroundThePivotCounterclockwise() {
    var plane = CardPlane.Create(_person with { Rotation = MathF.PI / 2 }, _front);
    AssertNear(new Vector3(0, 2, 0), plane.Right);
    AssertNear(new Vector3(-4, 0, 0), plane.Up);
    AssertNear(_person.Position, plane.Corner + plane.Right / 2);
  }

  [Fact]
  public void TheFeetStayInTheFourViewsAndInEveryRotation() {
    var camera = new OrbitCamera();
    for (var step = 0; step < 40; step++) {
      var billboard = _person with { Rotation = step * 0.3f };
      var plane = CardPlane.Create(billboard, CardAxes.Stand(CardAxes.OfScreen(camera.View)));
      AssertNear(billboard.Position, plane.Corner + plane.Right / 2);
      camera.Turn(1);
      camera.Update(0.1f);
    }
  }

  /// <summary>The size of the area with shadows comes from it, so turning the camera must not change it.</summary>
  [Theory]
  [InlineData(BillboardFacing.Upright)]
  [InlineData(BillboardFacing.Camera)]
  public void TheBoxOfWhatTurnsHasEveryDirection(BillboardFacing facing) {
    var billboard = _person with { Facing = facing, Rotation = 0.4f, Pivot = new Vector2(0.2f, 0.1f) };
    var bounds = CardPlane.GetBounds(billboard);
    for (var step = 0; step < 32; step++) {
      var (sine, cosine) = MathF.SinCos(step * MathF.Tau / 32);
      var plane = CardPlane.Create(billboard, new CardAxes(new Vector3(cosine, 0, sine), Vector3.UnitY));
      foreach (var corner in GetCorners(plane)) AssertInside(bounds, corner);
    }
  }

  /// <summary>A box with room below the ground would make every shadow of the scene softer.</summary>
  [Fact]
  public void TheBoxOfAPersonStartsAtTheFeetAndEndsAtTheHead() {
    var bounds = CardPlane.GetBounds(_person);
    Assert.Equal((0, 4), (bounds.Minimum.Y, bounds.Maximum.Y));
    Assert.Equal((0, 2), (bounds.Minimum.X, bounds.Maximum.X));
    Assert.Equal((4, 6), (bounds.Minimum.Z, bounds.Maximum.Z));
  }

  [Fact]
  public void WhatIsParallelToTheScreenFitsInItsBox() {
    var billboard = _person with { Facing = BillboardFacing.Camera };
    var bounds = CardPlane.GetBounds(billboard);
    var camera = new OrbitCamera();
    for (var turn = 0; turn < 4; turn++) {
      foreach (var corner in GetCorners(CardPlane.Create(billboard, CardAxes.OfScreen(camera.View))))
        AssertInside(bounds, corner);

      camera.Turn(1);
      camera.Update(10);
    }
  }

  [Fact]
  public void TheBoxOfAFixedOneIsItsOwn() {
    var orientation = Quaternion.CreateFromAxisAngle(Vector3.UnitY, MathF.PI / 2);
    var bounds = CardPlane.GetBounds(_person with { Facing = BillboardFacing.Fixed, Orientation = orientation });
    AssertNear(new Vector3(1, 0, 4), bounds.Minimum);
    AssertNear(new Vector3(1, 4, 6), bounds.Maximum);
  }

  private static Vector3[] GetCorners(in CardPlane plane)
    => [
      plane.Corner, plane.Corner + plane.Right, plane.Corner + plane.Up, plane.Corner + plane.Right + plane.Up
    ];

  private static void AssertInside(in Bounds bounds, Vector3 point) {
    var closest = Vector3.Clamp(point, bounds.Minimum, bounds.Maximum);
    Assert.True(Vector3.Distance(closest, point) < TOLERANCE, $"{point} is outside {bounds}.");
  }

  private static void AssertNear(Vector3 expected, Vector3 actual)
    => Assert.True(Vector3.Distance(expected, actual) < TOLERANCE, $"Expected {expected}, and it was {actual}.");
}
