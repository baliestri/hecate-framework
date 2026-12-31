// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;

namespace Prototype.Watermill.Tests;

public sealed class ShotTests {
  private const float ASPECT = 16 / 9f;

  /// <summary>Both cameras see the same meters at the target, so the two can be compared.</summary>
  [Theory]
  [InlineData(true)]
  [InlineData(false)]
  public void SeesItsHeightAtTheTarget(bool hasPerspective) {
    var shot = new Shot { HasPerspective = hasPerspective };
    var view = shot.View * shot.GetProjection(ASPECT);
    var up = Vector3.Normalize(Vector3.Cross(shot.Direction, Vector3.UnitX));
    Assert.Equal(Vector2.Zero, Project(shot.Target, view), (first, second) => Vector2.Distance(first, second) < 0.001f);
    Assert.Equal(1, Project(shot.Target + up * shot.Height / 2, view).Y, 0.001f);
    Assert.Equal(1, Project(shot.Target + Vector3.UnitX * shot.Height * ASPECT / 2, view).X, 0.001f);
  }

  private static Vector2 Project(Vector3 point, Matrix4x4 view) {
    var clip = Vector4.Transform(new Vector4(point, 1), view);
    return new Vector2(clip.X, clip.Y) / clip.W;
  }
}
