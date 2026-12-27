// Copyright (c) Bruno Sales <me@baliestri.dev>. All rights reserved.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Sylphie.Engine;
using Sylphie.Graphics;

namespace Prototype.Scene.Tests;

public sealed class BlockFieldTests : IDisposable {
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
}
