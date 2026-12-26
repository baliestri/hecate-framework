// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Roxy.Entities;
using Sylphie.Engine;
using Sylphie.Graphics;

namespace Sylphie.Tests.Engine;

public sealed class RenderExtractorTests {
  [Fact]
  public void GroupsInstancesByMeshAndClearsBetweenFrames() {
    using var world = new RuntimeBuilder().AddModule<EngineModule>().Build().CreateWorld();
    Add(world, 1, 10);
    Add(world, 0, 20);
    Add(world, 1, 30);
    var extractor = new RenderExtractor(world);
    var frame = new RenderFrame();
    for (var repeat = 0; repeat < 2; repeat++) {
      frame.Clear();
      extractor.Extract(frame);
      Assert.Equal([new MeshId(0), new MeshId(1)], frame.Meshes);
      Assert.Equal(20, frame.GetInstances(new MeshId(0))[0].World.M41);
      Assert.Equal(2, frame.GetInstances(new MeshId(1)).Length);
    }
  }

  private static void Add(World world, int mesh, float x) {
    var entity = world.Create();
    world.Add(entity, new Transform { World = Matrix4x4.CreateTranslation(x, 0, 0) });
    world.Add(entity, new MeshRenderer { Mesh = new MeshId(mesh), Tint = Vector4.One });
  }
}
