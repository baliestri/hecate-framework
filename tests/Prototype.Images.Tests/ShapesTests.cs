// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;

namespace Prototype.Images.Tests;

public sealed class ShapesTests {
  /// <summary>A large floor does not need vertices for each stone.</summary>
  [Fact]
  public void TheFloorIsOneRectangleThatRepeatsItsImage() {
    var floor = Shapes.CreateFloor();
    Assert.Equal(4, floor.Vertices.Length);
    var ends = floor.Vertices.Select(vertex => vertex.TextureCoordinate).ToArray();
    Assert.Equal((Vector2.Zero, new Vector2(12)), (ends.Aggregate(Vector2.Min), ends.Aggregate(Vector2.Max)));
    for (var index = 0; index < 6; index += 3) {
      var corners = floor.Indices.AsSpan(index, 3).ToArray().Select(corner => floor.Vertices[corner].Position)
        .ToArray();
      Assert.True(Vector3.Cross(corners[1] - corners[0], corners[2] - corners[0]).Y > 0);
    }
  }

  [Fact]
  public void EveryFaceLooksOutside()
    => Assert.All(Shapes.CreateAll(), mesh =>
    {
      for (var index = 0; index < mesh.Indices.Length; index += 3) {
        var first = mesh.Vertices[mesh.Indices[index]];
        var second = mesh.Vertices[mesh.Indices[index + 1]].Position;
        var third = mesh.Vertices[mesh.Indices[index + 2]].Position;
        var normal = Vector3.Cross(second - first.Position, third - first.Position);
        Assert.True(Vector3.Dot(normal, first.Position - new Vector3(0, 0.5f, 0)) > 0);
        Assert.Equal(1, Vector3.Dot(Vector3.Normalize(normal), first.Normal), 3);
      }
    });
}
