// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Sylphie.Animation;
using Sylphie.Assets;

namespace Sylphie.Tests.Animation;

public sealed class AnimatorTests {
  // The child comes first, as exported files may do.
  private readonly static Skeleton _skeleton = new([
    new ModelNode("Hand", 1, Matrix4x4.CreateTranslation(1, 0, 0), Matrix4x4.Identity, 0),
    new ModelNode("Arm", null, Matrix4x4.CreateTranslation(0, 2, 0), Matrix4x4.Identity, null)
  ]);

  private readonly static AnimationClip _still = new(new AnimationData("Still", 1, []));

  private readonly static AnimationClip _rise = new(new AnimationData("Rise", 1, [
    new AnimationTrack(1, [new Keyframe<Vector3>(0, Vector3.Zero), new Keyframe<Vector3>(1, new Vector3(0, 4, 0))], [])
  ]));

  [Fact]
  public void RestPoseFollowsTheHierarchy()
    => AssertHand(new Animator(_skeleton, _still), 2);

  [Fact]
  public void InterpolatesAndLoops() {
    var animator = new Animator(_skeleton, _rise);
    animator.Update(0.25f);
    AssertHand(animator, 1);
    animator.Update(1.5f);
    AssertHand(animator, 3);
  }

  [Fact]
  public void FadesFromThePoseOnScreen() {
    var animator = new Animator(_skeleton, _rise);
    animator.Update(0.75f);
    animator.Play(_still);
    animator.Update(0);
    AssertHand(animator, 3);
    animator.Update(Animator.FADE_SECONDS / 2);
    AssertHand(animator, 2.5f);
    animator.Update(Animator.FADE_SECONDS);
    AssertHand(animator, 2);
  }

  [Fact]
  public void PlayingTheSameClipDoesNotRestartIt() {
    var animator = new Animator(_skeleton, _rise);
    animator.Update(0.5f);
    animator.Play(_rise);
    animator.Update(0.25f);
    AssertHand(animator, 3);
  }

  [Fact]
  public void RejectsScaledNodes()
    => Assert.Throws<AssetException>(() => new Skeleton([
      new ModelNode("Big", null, Matrix4x4.CreateScale(2), Matrix4x4.Identity, null)
    ]));

  private static void AssertHand(Animator animator, float height) {
    var position = animator.Matrices[0].Translation;
    Assert.Equal(1, position.X, 4);
    Assert.Equal(height, position.Y, 4);
  }
}
