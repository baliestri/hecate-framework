// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;

namespace Prototype.Animation.Tests;

public sealed class SampledPuppetTests {
  private readonly static int _hips = TestPuppet.GetJoint("Hips");
  private readonly static int _hand = TestPuppet.GetJoint("Arm_Right");
  private readonly SampledPuppet _puppet = new(TestPuppet.Model);

  [Fact]
  public void ShowsTheClipAtATime() {
    _puppet.Show(PuppetClip.Jump, 0);
    var ground = _puppet.Matrices[_hips].Translation;
    _puppet.Show(PuppetClip.Jump, 0.3f);
    var top = _puppet.Matrices[_hips].Translation;
    Assert.Equal(1.5f, ground.Y, 3);
    Assert.Equal(2.3f, top.Y, 2);
  }

  [Theory]
  [InlineData(PuppetClip.Idle)]
  [InlineData(PuppetClip.Walk)]
  [InlineData(PuppetClip.Jump)]
  [InlineData(PuppetClip.Wave)]
  public void EveryClipEndsWhereItStarts(PuppetClip clip) {
    _puppet.Show(clip, 0);
    var start = _puppet.Matrices.ToArray();
    _puppet.Show(clip, TestPuppet.Model.GetClip(clip).Seconds - 1e-4f);
    foreach (var (first, last) in start.Zip(_puppet.Matrices.ToArray())) {
      Assert.True(Vector3.Distance(first.Translation, last.Translation) < 0.01f);
      Assert.True(Vector3.Distance(first.GetRow(1).AsVector3(), last.GetRow(1).AsVector3()) < 0.01f);
    }
  }

  [Fact]
  public void JointsThatNoClipMovesStayAtRest() {
    _puppet.Show(PuppetClip.Walk, 0);
    var body = _puppet.Matrices[TestPuppet.GetJoint("Body")].Translation;
    var block = _puppet.Matrices[TestPuppet.GetJoint("Body_Block")].Translation;
    Assert.Equal(1.6f, Vector3.Distance(body, block), 3);
  }

  [Fact]
  public void AClipDoesNotKeepThePoseOfTheOneBefore() {
    _puppet.Show(PuppetClip.Walk, 0);
    var expected = _puppet.Matrices[_hand];
    _puppet.Show(PuppetClip.Jump, 0.3f);
    Assert.NotEqual(expected, _puppet.Matrices[_hand]);
    _puppet.Show(PuppetClip.Walk, 0);
    Assert.Equal(expected, _puppet.Matrices[_hand]);
  }
}
