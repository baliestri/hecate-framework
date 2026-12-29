// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Sylphie.Assets;

namespace Prototype.Scene.Tests;

public sealed class ShapeModelTests : IDisposable {
  private readonly TestScene _scene = new();

  public void Dispose()
    => _scene.Dispose();

  [Theory]
  [InlineData(Landmark.Tower, "Board", "Tower", "Tower_Ring")]
  [InlineData(Landmark.Arch, "Arch", "Arch_Ring", "Board")]
  public void PlacesOnlyTheShapesThatStayWhereTheirFilePutsThem(Landmark landmark, params string[] expected) {
    using var scene = new TestScene(landmark);
    Assert.Equal(expected, scene.Model.Place(scene.World).Keys.Order(StringComparer.Ordinal), StringComparer.Ordinal);
  }

  [Fact]
  public void AShapeInsideAnotherIsPlacedInTheWorld() {
    var entities = _scene.Model.Place(_scene.World);
    var (ring, file) = _scene.Find("Tower_Ring");
    Assert.Equal("Tower", file.Nodes[ring.Parent!.Value].Name);
    Assert.Equal(new Vector3(0, 2, 0), ring.Local.Translation);
    var place = _scene.GetTransform(entities["Tower_Ring"]).World.Translation;
    Assert.True(Vector3.Distance(new Vector3(-5.2f, 2, -5.2f), place) < 1e-4f);
  }

  /// <summary>Every file counts its meshes from zero, and the renderer receives them all together.</summary>
  [Theory]
  [InlineData("Board")]
  [InlineData(ShapeModel.BLOCK)]
  [InlineData(ShapeModel.MARKER)]
  [InlineData("Tower")]
  [InlineData("Tower_Ring")]
  public void FindsTheMeshOfAShapeInAnyFile(string name) {
    var (node, file) = _scene.Find(name);
    Assert.Same(file.Meshes[node.Mesh!.Value], _scene.GetMeshes()[_scene.Model.GetMesh(name).Index]);
  }

  [Fact]
  public void NamesAShapeThatIsMissing()
    => Assert.Contains("Pyramid", Assert.Throws<AssetException>(() => _scene.Model.GetMesh("Pyramid")).Message,
      StringComparison.Ordinal);

  [Fact]
  public void TheTopOfTheBoardIsTheGround() {
    var positions = _scene.GetMeshes()[_scene.Model.GetMesh("Board").Index].Vertices;
    Assert.Equal(0, positions.Max(vertex => vertex.Position.Y), 3);
    Assert.Equal(6, positions.Max(vertex => vertex.Position.X), 3);
  }
}
