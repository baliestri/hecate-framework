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

  private static void AssertNear(Vector3 expected, Vector3 actual)
    => Assert.True(Vector3.Distance(expected, actual) < TOLERANCE, $"Expected {expected}, and it was {actual}.");
}
