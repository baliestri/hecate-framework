// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Prototype.Watermill.Tests;

/// <summary>What <c>build_models.py</c> writes in the colors of the vertices and in the materials.</summary>
public sealed class ShadeTests {
  [Theory]
  [InlineData("Wood")]
  [InlineData("Stone")]
  [InlineData("Slate")]
  [InlineData("Ground")]
  [InlineData("Leaves")]
  public void WhatIsShadedHasManyColors(string name)
    => Assert.True(MillFile.GetMesh(name).Vertices.Select(vertex => vertex.Color).Distinct().Count() > 100);

  /// <summary>Only the glass and the lantern have a light of their own, which comes from their materials.</summary>
  [Fact]
  public void TheGlassAndTheLanternGlow() {
    Assert.Equal([0, 0.5f, 1], MillFile.GetMesh("Props").Vertices.Select(vertex => vertex.Color.W).Distinct().Order());
    Assert.All(MillFile.Model.Meshes.Where(mesh => mesh.Name is not "Props").SelectMany(mesh => mesh.Vertices),
      vertex => Assert.Equal(0, vertex.Color.W));
  }
}
