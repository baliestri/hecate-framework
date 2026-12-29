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
    Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);

    void Draw() {
      frame.Clear();
      for (var index = 0; index < INSTANCES; index++) frame.AddInstance(new MeshId(index % 2), default);
    }
  }

  [Fact]
  public void ListsTheMeshesInTheOrderOfTheirNumbers() {
    var frame = new RenderFrame();
    foreach (var mesh in new[] { 5, 1, 9, 5, 0, 1 }) frame.AddInstance(new MeshId(mesh), default);

    Assert.Equal([0, 1, 5, 9], frame.Meshes.Select(mesh => mesh.Index));
    frame.Clear();
    Assert.Empty(frame.Meshes);
  }

  [Fact]
  public void ForgetsTheBillboardsWhenCleared() {
    var frame = new RenderFrame();
    frame.AddBillboard(new Billboard(Vector3.One, Vector2.One, Vector4.One));
    Assert.Equal(Vector3.One, Assert.Single(frame.Billboards.ToArray()).Position);
    frame.Clear();
    Assert.Empty(frame.Billboards.ToArray());
  }

  [Theory]
  [InlineData(0, false, false)]
  [InlineData(0, true, false)]
  [InlineData(0.5f, false, false)]
  [InlineData(1, false, true)]
  public void AcceptsMasks(float cutoff, bool isAdditive, bool castsShadow) {
    var frame = new RenderFrame();
    frame.AddBillboard(Square() with { Cutoff = cutoff, IsAdditive = isAdditive, CastsShadow = castsShadow });
    Assert.Single(frame.Billboards.ToArray());
  }

  [Theory]
  [InlineData(-0.1f, false, false)]
  [InlineData(1.1f, false, false)]
  [InlineData(float.NaN, false, false)]
  [InlineData(0.5f, true, false)]
  [InlineData(0, false, true)]
  public void RefusesAMaskThatMakesNoSense(float cutoff, bool isAdditive, bool castsShadow) {
    var frame = new RenderFrame();
    Assert.Throws<ArgumentException>(() =>
      frame.AddBillboard(Square() with { Cutoff = cutoff, IsAdditive = isAdditive, CastsShadow = castsShadow }));
    Assert.Empty(frame.Billboards.ToArray());
  }

  [Theory]
  [InlineData(0)]
  [InlineData(float.NaN)]
  [InlineData(float.PositiveInfinity)]
  public void RefusesAnOrientationThatIsNotATurn(float w) {
    var billboard = Square() with { Orientation = new Quaternion(0, 0, 0, w) };
    var frame = new RenderFrame();
    // Only a fixed one reads it.
    frame.AddBillboard(billboard);
    Assert.Throws<ArgumentException>(() => frame.AddBillboard(billboard with { Facing = BillboardFacing.Fixed }));
  }

  private static Billboard Square()
    => new(Vector3.Zero, Vector2.One, Vector4.One);

  private static PointLight Lamp(float x)
    => new(new Vector3(x, 0, 0), 1, Vector3.One);
}
