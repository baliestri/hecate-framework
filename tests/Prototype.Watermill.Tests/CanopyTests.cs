// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;

namespace Prototype.Watermill.Tests;

public sealed class CanopyTests {
  /// <summary>A leaf under the top of something would leave that top in the sun, over a wall in the shade.</summary>
  [Fact]
  public void IsOverEverythingThatItShades() {
    var highest = MillFile.Model.Nodes.Where(node => node.Mesh is not null)
      .SelectMany(node => MillFile.Model.Meshes[node.Mesh.GetValueOrDefault()].Vertices
        .Select(vertex => Vector3.Transform(vertex.Position, node.World).Y)).Max();
    var canopy = Canopy.Build(new Options().SunDirection);
    Assert.NotEmpty(canopy.Indices);
    Assert.All(canopy.Vertices, vertex => Assert.InRange(vertex.Position.Y, highest, 35));
  }

  /// <summary>The sun reaches the characters, and most of the rest is in the shade.</summary>
  [Fact]
  public void LeavesTheCharactersInTheSun() {
    var sun = new Options().SunDirection;
    Assert.All(MillFile.People, name => Assert.True(Canopy.IsLit(MillFile.GetNode(name).World.Translation, sun), name));

    var lit = 0;
    for (var x = -20; x < 20; x++)
      for (var z = -20; z < 14; z++)
        if (Canopy.IsLit(new Vector3(x, 0, z), sun)) { lit++; }

    Assert.InRange(lit / (40 * 34f), 0.1f, 0.5f);
  }
}
