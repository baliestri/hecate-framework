// Copyright (c) Bruno Sales <me@baliestri.dev>. All rights reserved.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Sylphie.Assets;

namespace Prototype.Scene.Tests;

public sealed class ShapeModelTests : IDisposable {
  private readonly TestScene _scene = new();

  public void Dispose()
    => _scene.Dispose();

  [Fact]
  public void PlacesOnlyTheShapesThatStayWhereTheFilePutsThem()
    => Assert.Equal(["Board", "Tower", "Tower_Ring"],
      _scene.Model.Place(_scene.World).Keys.Order(StringComparer.Ordinal), StringComparer.Ordinal);

  [Fact]
  public void AShapeInsideAnotherIsPlacedInTheWorld() {
    var entities = _scene.Model.Place(_scene.World);
    var ring = TestScene.GetNode("Tower_Ring");
    Assert.Equal("Tower", TestScene.Data.Nodes[ring.Parent!.Value].Name);
    Assert.Equal(new Vector3(0, 2, 0), ring.Local.Translation);
    var place = _scene.GetTransform(entities["Tower_Ring"]).World.Translation;
    Assert.True(Vector3.Distance(new Vector3(-5.2f, 2, -5.2f), place) < 1e-4f);
  }

  [Theory]
  [InlineData(ShapeModel.BLOCK)]
  [InlineData(ShapeModel.MARKER)]
  public void FindsTheShapesThatAreCopied(string name)
    => Assert.Equal(TestScene.GetNode(name).Mesh, _scene.Model.GetMesh(name).Index);

  [Fact]
  public void NamesAShapeThatIsMissing()
    => Assert.Contains("Pyramid", Assert.Throws<AssetException>(() => _scene.Model.GetMesh("Pyramid")).Message,
      StringComparison.Ordinal);

  [Fact]
  public void TheTopOfTheBoardIsTheGround() {
    var positions = TestScene.Data.Meshes[TestScene.GetNode("Board").Mesh!.Value].Vertices;
    Assert.Equal(0, positions.Max(vertex => vertex.Position.Y), 3);
    Assert.Equal(6, positions.Max(vertex => vertex.Position.X), 3);
  }
}
