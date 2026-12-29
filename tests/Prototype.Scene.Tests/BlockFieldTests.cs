// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Sylphie.Engine;
using Sylphie.Graphics;

namespace Prototype.Scene.Tests;

public sealed class BlockFieldTests : IDisposable {
  private const float ASPECT = 16f / 9;

  private readonly BlockField _field;
  private readonly TestScene _scene = new();

  public BlockFieldTests()
    => _field = new BlockField(_scene.World, _scene.Model.GetMesh(ShapeModel.BLOCK));

  public void Dispose()
    => _scene.Dispose();

  [Theory]
  [InlineData(0, -4, -4)]
  [InlineData(8, 4, -4)]
  [InlineData(40, 0, 0)]
  [InlineData(80, 4, 4)]
  public void BlocksAreAroundTheOrigin(int index, float x, float z)
    => Assert.Equal(new Vector3(x, 0, z), _scene.GetTransform(_field.Blocks[index]).World.Translation);

  [Fact]
  public void EveryBlockIsACopyOfOneMesh() {
    var frame = new RenderFrame();
    new RenderExtractor(_scene.World).Extract(frame);
    Assert.Equal(81, frame.GetInstances(_scene.Model.GetMesh(ShapeModel.BLOCK)).Length);
    Assert.Single(frame.Meshes);
  }

  [Theory]
  [InlineData(0)]
  [InlineData(40)]
  [InlineData(77)]
  public void FindsTheBlockUnderThePointer(int index) {
    var camera = new OrbitCamera();
    Assert.Equal(index, _field.Find(camera, camera.Project(_field.GetTop(index), ASPECT), ASPECT));
  }

  [Fact]
  public void FindsABlockWhereItIsAfterRising() {
    using (var write = _scene.World.Write()) {
      write.Set(_field.Blocks[40], new Transform { World = Matrix4x4.CreateTranslation(0, 0.8f, 0) });
    }

    var camera = new OrbitCamera();
    var pointer = camera.Project(new Vector3(0, 0.8f + BlockField.TOP, 0), ASPECT);
    Assert.Equal(40, _field.Find(camera, pointer, ASPECT));
  }

  [Fact]
  public void FindsNothingFarFromTheBlocks()
    => Assert.Null(_field.Find(new OrbitCamera(), Vector2.Zero, ASPECT));

  [Fact]
  public void PaintsABlockAndGivesItsColorBack() {
    var before = GetTint(40);
    _field.Toggle(40);
    Assert.NotEqual(before, GetTint(40));
    Assert.Equal(before, GetTint(42));
    _field.Toggle(40);
    Assert.Equal(before, GetTint(40));
  }

  private Vector4 GetTint(int index) {
    using var read = _scene.World.Read();
    return read.Get<MeshRenderer>(_field.Blocks[index]).Tint;
  }
}
