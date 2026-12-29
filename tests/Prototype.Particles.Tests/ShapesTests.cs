// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;

namespace Prototype.Particles.Tests;

public sealed class ShapesTests {
  [Fact]
  public void EveryFaceLooksOutside()
    => Assert.All(Shapes.CreateAll(), mesh =>
    {
      var center = mesh.Vertices.Aggregate(Vector3.Zero, (sum, vertex) => sum + vertex.Position) / mesh.Vertices.Length;
      for (var index = 0; index < mesh.Indices.Length; index += 3) {
        var first = mesh.Vertices[mesh.Indices[index]];
        var second = mesh.Vertices[mesh.Indices[index + 1]].Position;
        var third = mesh.Vertices[mesh.Indices[index + 2]].Position;
        var normal = Vector3.Cross(second - first.Position, third - first.Position);
        if (normal.Length() < 1e-6f) { continue; } // The ends of the stone.

        // The circle is flat, and is seen from above.
        var outside = mesh.Vertices.All(vertex => vertex.Position.Y == 0) ? Vector3.UnitY : first.Position - center;
        Assert.True(Vector3.Dot(normal, outside) > 0, mesh.Name);
        Assert.Equal(1, Vector3.Dot(Vector3.Normalize(normal), first.Normal), 3);
      }
    });

  [Fact]
  public void EveryShapeIsAtMostOneMeterWide()
    => Assert.All(Shapes.CreateAll(), mesh => Assert.All(mesh.Vertices, vertex =>
    {
      Assert.InRange(vertex.Position.X, -0.5f, 0.5f);
      Assert.InRange(vertex.Position.Z, -0.5f, 0.5f);
    }));
}
