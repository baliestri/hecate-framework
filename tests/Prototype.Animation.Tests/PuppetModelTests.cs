// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Sylphie.Assets;
using Sylphie.Graphics;

namespace Prototype.Animation.Tests;

public sealed class PuppetModelTests {
  [Theory]
  [InlineData(PuppetClip.Idle, 2)]
  [InlineData(PuppetClip.Walk, 0.8f)]
  [InlineData(PuppetClip.Jump, 1.2f)]
  [InlineData(PuppetClip.Wave, 1)]
  public void EveryClipIsInTheFile(PuppetClip clip, float seconds) {
    Assert.Equal($"{clip}", TestPuppet.Model.GetClip(clip).Name);
    Assert.Equal(seconds, TestPuppet.Model.GetClip(clip).Seconds, 3);
  }

  [Fact]
  public void NamesAClipThatIsMissing() {
    var data = TestPuppet.Data with { Animations = [] };
    Assert.Contains("Idle",
      Assert.Throws<AssetException>(() => new PuppetModel(data, TestPuppet.GetMeshes())).Message,
      StringComparison.Ordinal);
  }

  [Fact]
  public void EveryBlockFollowsItsJoint() {
    var matrices = new Matrix4x4[TestPuppet.Model.Skeleton.Count];
    for (var joint = 0; joint < matrices.Length; joint++) matrices[joint] = Matrix4x4.CreateTranslation(joint, 0, 0);

    var frame = new RenderFrame();
    // A turn of the place moves the joints around it, which shows the order of the matrices.
    var place = Matrix4x4.CreateRotationY(MathF.PI / 2) * Matrix4x4.CreateTranslation(0, 5, 0);
    TestPuppet.Model.Draw(frame, matrices, place, Vector4.One);
    Assert.Equal(9, frame.Meshes.Count());
    foreach (var (joint, node) in TestPuppet.Data.Nodes.Index().Where(node => node.Item.Mesh is not null)) {
      var instance = Assert.Single(frame.GetInstances(new MeshId(node.Mesh!.Value)).ToArray());
      Assert.True(Vector3.Distance(new Vector3(0, 5, -joint), instance.World.Translation) < 0.001f);
    }
  }

  [Fact]
  public void OnlyTheStandTakesTheColor() {
    var frame = new RenderFrame();
    var color = new Vector4(0.5f, 0.25f, 1, 1);
    TestPuppet.Model.Draw(frame, new Matrix4x4[TestPuppet.Model.Skeleton.Count], Matrix4x4.Identity, color);
    var stand = new MeshId(TestPuppet.Data.Nodes[TestPuppet.GetJoint("Stand")].Mesh!.Value);
    Assert.All(frame.Meshes,
      mesh => Assert.Equal(mesh == stand ? color : Vector4.One, frame.GetInstances(mesh)[0].Tint));
  }
}
