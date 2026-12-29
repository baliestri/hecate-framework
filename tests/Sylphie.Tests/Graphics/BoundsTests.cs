// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Sylphie.Assets;
using Sylphie.Graphics;

namespace Sylphie.Tests.Graphics;

public sealed class BoundsTests {
  private readonly static Bounds _box = new(new Vector3(-1, 0, -2), new Vector3(1, 3, 2));

  [Fact]
  public void SurroundsTheVertices() {
    MeshVertex[] vertices = [At(1, -2, 3), At(-4, 5, 0), At(0, 0, -6)];
    Assert.Equal(new Bounds(new Vector3(-4, -2, -6), new Vector3(1, 5, 3)), Bounds.Of(vertices));
  }

  [Fact]
  public void NothingIsEmpty() {
    Assert.True(Bounds.Of([]).IsEmpty);
    Assert.False(_box.IsEmpty);
    Assert.Equal(_box, Bounds.Empty.Union(_box));
  }

  [Fact]
  public void AUnionSurroundsBoth()
    => Assert.Equal(new Bounds(new Vector3(-1, -5, -2), new Vector3(7, 3, 2)),
      _box.Union(new Bounds(new Vector3(6, -5, 0), new Vector3(7, 1, 1))));

  [Fact]
  public void ATransformSurroundsEveryCorner() {
    var matrix = Matrix4x4.CreateScale(2, 0.5f, -1) * Matrix4x4.CreateFromYawPitchRoll(0.7f, -0.4f, 1.9f) *
                 Matrix4x4.CreateTranslation(10, -4, 3);
    var expected = Bounds.Empty;
    for (var corner = 0; corner < 8; corner++) {
      var point = Vector3.Transform(
        new Vector3((corner & 1) == 0 ? -1 : 1, (corner & 2) == 0 ? 0 : 3, (corner & 4) == 0 ? -2 : 2), matrix);
      expected = expected.Union(new Bounds(point, point));
    }

    var actual = _box.Transform(matrix);
    Assert.True(Vector3.Distance(expected.Minimum, actual.Minimum) < 1e-4f);
    Assert.True(Vector3.Distance(expected.Maximum, actual.Maximum) < 1e-4f);
  }

  private static MeshVertex At(float x, float y, float z)
    => new(new Vector3(x, y, z), Vector3.UnitY, Vector4.One);
}
