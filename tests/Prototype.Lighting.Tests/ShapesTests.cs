// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Sylphie.Assets;

namespace Prototype.Lighting.Tests;

public sealed class ShapesTests {
  public static TheoryData<string> Names => ["Box", "Column", "Ball", "Bulb", "Ring"];

  [Theory]
  [MemberData(nameof(Names))]
  public void EveryTriangleFacesTheSameSideAsItsNormals(string name) {
    var mesh = Find(name);
    Assert.Equal(0, mesh.Indices.Length % 3);
    for (var index = 0; index < mesh.Indices.Length; index += 3) {
      var (first, second, third) =
        (mesh.Vertices[mesh.Indices[index]], mesh.Vertices[mesh.Indices[index + 1]],
          mesh.Vertices[mesh.Indices[index + 2]]);
      var front = Vector3.Cross(second.Position - first.Position, third.Position - first.Position);
      Assert.True(front.Length() > 1e-6f, $"Triangle {index / 3} of {name} has no area.");
      Assert.True(Vector3.Dot(front, first.Normal + second.Normal + third.Normal) > 0,
        $"Triangle {index / 3} of {name} is seen from the back.");
    }
  }

  [Theory]
  [MemberData(nameof(Names))]
  public void EveryNormalIsAUnitVector(string name)
    => Assert.All(Find(name).Vertices, vertex => Assert.Equal(1, vertex.Normal.Length(), 5));

  [Theory]
  [InlineData("Box", 0, 1)]
  [InlineData("Column", 0, 1)]
  [InlineData("Ball", -0.5f, 0.5f)]
  [InlineData("Ring", 0, 1 / 3f)]
  public void EveryShapeIsOneMeterWide(string name, float bottom, float top) {
    var positions = Find(name).Vertices.Select(vertex => vertex.Position).ToArray();
    Assert.Equal(new Vector3(-0.5f, bottom, -0.5f), positions.Aggregate(Vector3.Min),
      (a, b) => Vector3.Distance(a, b) < 1e-5f);
    Assert.Equal(new Vector3(0.5f, top, 0.5f), positions.Aggregate(Vector3.Max),
      (a, b) => Vector3.Distance(a, b) < 1e-5f);
  }

  [Fact]
  public void OnlyTheBulbGlows() {
    Assert.All(Find("Bulb").Vertices, vertex => Assert.Equal(4, vertex.Color.W));
    Assert.All(new[] { "Box", "Column", "Ball", "Ring" }.SelectMany(name => Find(name).Vertices),
      vertex => Assert.Equal(new Vector4(1, 1, 1, 0), vertex.Color));
  }

  [Fact]
  public void RefusesShapesWithTooFewSides() {
    Assert.Throws<ArgumentOutOfRangeException>(() => Shapes.CreateColumn("Column", 2));
    Assert.Throws<ArgumentOutOfRangeException>(() => Shapes.CreateBall("Ball", 1, 8, 0));
    Assert.Throws<ArgumentOutOfRangeException>(() => Shapes.CreateBall("Ball", 4, 2, 0));
    Assert.Throws<ArgumentOutOfRangeException>(() => Shapes.CreateRing("Ring", 2, 8));
    Assert.Throws<ArgumentOutOfRangeException>(() => Shapes.CreateRing("Ring", 8, 2));
  }

  private static MeshData Find(string name)
    => LightingScene.CreateMeshes().Single(mesh => string.Equals(mesh.Name, name, StringComparison.Ordinal));
}
