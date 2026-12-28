// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Sylphie.Graphics;

namespace Sylphie.Tests.Graphics;

public sealed class RenderFrameTests {
  [Fact]
  public void AcceptsLightsUpToTheMaximum() {
    var frame = new RenderFrame();
    for (var index = 0; index < RenderFrame.MAXIMUM_LIGHTS; index++) frame.AddLight(Lamp(index));

    Assert.Throws<InvalidOperationException>(() => frame.AddLight(Lamp(0)));
    Assert.Equal(RenderFrame.MAXIMUM_LIGHTS, frame.Lights.Count);
    frame.Clear();
    frame.AddLight(Lamp(7));
    Assert.Equal([Lamp(7)], frame.Lights);
  }

  [Fact]
  public void ForgetsTheMeshesThatItNoLongerDraws() {
    var frame = new RenderFrame();
    for (var mesh = 0; mesh < 1000; mesh++) {
      frame.Clear();
      frame.AddInstance(new MeshId(mesh), default);
      Assert.Equal([new MeshId(mesh)], frame.Meshes);
      Assert.InRange(frame.KnownMeshes, 1, 2);
    }
  }

  [Fact]
  public void KeepsTheMemoryOfTheMeshesThatItDrawsAgain() {
    const int INSTANCES = 1000;
    var frame = new RenderFrame();
    Draw();
    Draw();
    var before = GC.GetAllocatedBytesForCurrentThread();
    Draw();
    // Going through the meshes takes a little. The instances alone would take 80 KB for each one.
    Assert.InRange(GC.GetAllocatedBytesForCurrentThread() - before, 0, 2000);

    void Draw() {
      frame.Clear();
      for (var index = 0; index < INSTANCES; index++) frame.AddInstance(new MeshId(index % 2), default);
    }
  }

  private static PointLight Lamp(float x)
    => new(new Vector3(x, 0, 0), 1, Vector3.One);
}
