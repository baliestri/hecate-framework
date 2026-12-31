// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;

namespace Prototype.Watermill.Tests;

public sealed class VertexColorsTests {
  /// <summary>Only the colors change, and what the script shaded has many of them.</summary>
  [Fact]
  public void AddsTheColorsOfTheFile() {
    Assert.Equal(MillFile.Model.Meshes.Count, MillFile.Meshes.Length);
    foreach (var (before, after) in MillFile.Model.Meshes.Zip(MillFile.Meshes)) {
      Assert.Equal(before.Vertices.Select(vertex => vertex.Position), after.Vertices.Select(vertex => vertex.Position));
      Assert.All(after.Vertices,
        vertex => Assert.Equal(vertex.Color, Vector4.Clamp(vertex.Color, Vector4.Zero, new Vector4(2))));
    }

    foreach (var name in new[] { "Wood", "Stone", "Slate", "Ground", "Leaves" })
      Assert.True(MillFile.GetMesh(name).Vertices.Select(vertex => vertex.Color).Distinct().Count() > 100, name);
  }

  /// <summary>The glass and the lantern have a light of their own, in the alpha of the colors, and the walls do not.</summary>
  [Fact]
  public void TheAlphaIsALightOfItsOwn() {
    Assert.Contains(MillFile.GetMesh("Props").Vertices, vertex => vertex.Color.W > 0.9f);
    Assert.Contains(MillFile.GetMesh("Props").Vertices, vertex => vertex.Color.W is > 0.3f and < 0.6f);
    Assert.All(MillFile.GetMesh("Wood").Vertices, vertex => Assert.Equal(0, vertex.Color.W));
  }
}
