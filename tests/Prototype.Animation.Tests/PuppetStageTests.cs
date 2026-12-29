// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Sylphie.Animation;
using Sylphie.Graphics;

namespace Prototype.Animation.Tests;

public sealed class PuppetStageTests {
  private readonly static int _hips = TestPuppet.GetJoint("Hips");
  private readonly static int _hand = TestPuppet.GetJoint("Arm_Right");
  private readonly PuppetStage _stage = new(TestPuppet.Model, PuppetClip.Jump);

  [Fact]
  public void BothPuppetsAgreeWhileOneClipPlays() {
    _stage.Advance(0.25f);
    Assert.True(GetDistance() < 0.001f);
    Assert.Equal(2.27f, _stage.Faded[_hips].Translation.Y, 2);
  }

  [Fact]
  public void OnlyTheAnimatorFadesToTheNextClip() {
    _stage.Advance(0.3f);
    _stage.Play(PuppetClip.Idle);
    _stage.Advance(0);
    Assert.Equal(2.3f, _stage.Faded[_hips].Translation.Y, 2);
    Assert.Equal(1.5f, _stage.Sampled[_hips].Translation.Y, 2);
    _stage.Advance(Animator.FADE_SECONDS / 2);
    Assert.Equal(1.9f, _stage.Faded[_hips].Translation.Y, 2);
    _stage.Advance(Animator.FADE_SECONDS / 2 + 0.001f);
    Assert.True(GetDistance() < 0.001f);
  }

  [Fact]
  public void TheNextClipStartsFromItsBeginning() {
    _stage.Advance(0.3f);
    _stage.Play(PuppetClip.Walk);
    _stage.Advance(0.2f);
    var expected = new SampledPuppet(TestPuppet.Model);
    expected.Show(PuppetClip.Walk, 0.2f);
    Assert.Equal(expected.Matrices[_hand], _stage.Sampled[_hand]);
    Assert.True(GetDistance() < 0.001f);
  }

  [Fact]
  public void PlayingTheSameClipDoesNotStartItAgain() {
    _stage.Advance(0.3f);
    _stage.Play(PuppetClip.Jump);
    _stage.Advance(0);
    Assert.Equal(2.3f, _stage.Sampled[_hips].Translation.Y, 2);
    Assert.True(GetDistance() < 0.001f);
  }

  [Fact]
  public void StaysStillWhilePausedAndMovesOneStepAtATime() {
    _stage.Advance(0.1f);
    _stage.TogglePause();
    var paused = _stage.Faded[_hips].Translation.Y;
    _stage.Advance(0.1f);
    Assert.Equal(paused, _stage.Faded[_hips].Translation.Y);
    _stage.Step();
    var expected = 1.5f + 0.8f * MathF.Sin((0.1f + PuppetStage.STEP_SECONDS) / 1.2f * MathF.Tau);
    Assert.Equal(expected, _stage.Faded[_hips].Translation.Y, 2);
    Assert.True(GetDistance() < 0.001f);
    _stage.TogglePause();
    _stage.Advance(0.1f);
    Assert.True(_stage.Faded[_hips].Translation.Y > expected);
  }

  [Fact]
  public void AStepPausesFirst() {
    _stage.Step();
    var stepped = _stage.Faded[_hips].Translation.Y;
    Assert.True(stepped > 1.55f);
    _stage.Advance(0.1f);
    Assert.Equal(stepped, _stage.Faded[_hips].Translation.Y);
  }

  [Fact]
  public void ClipsThatStartWhilePausedAlsoFade() {
    _stage.Advance(0.3f);
    _stage.TogglePause();
    _stage.Play(PuppetClip.Idle);
    _stage.Advance(0.1f);
    Assert.Equal(2.3f, _stage.Faded[_hips].Translation.Y, 2);
    Assert.Equal(1.5f, _stage.Sampled[_hips].Translation.Y, 2);
  }

  [Theory]
  [InlineData(1, 2)]
  [InlineData(9, 2)]
  [InlineData(0, 1)]
  [InlineData(-1, 0.5f)]
  [InlineData(-9, 0.125f)]
  public void SpeedDoublesOrHalvesWithinLimits(int steps, float expected) {
    _stage.ChangeSpeed(steps);
    Assert.Equal(expected, _stage.Speed);
    _stage.Advance(0.1f);
    Assert.Equal(1.5f + 0.8f * MathF.Sin(0.1f * expected / 1.2f * MathF.Tau), _stage.Faded[_hips].Translation.Y, 2);
  }

  [Fact]
  public void DrawsThePuppetsApart() {
    var frame = new RenderFrame();
    _stage.Draw(frame);
    var stand = new MeshId(TestPuppet.Data.Nodes[TestPuppet.GetJoint("Stand")].Mesh!.Value);
    var stands = frame.GetInstances(stand).ToArray();
    Assert.Equal(2, stands.Length);
    Assert.True(Vector3.Distance(stands[0].World.Translation, stands[1].World.Translation) > 2);
    Assert.NotEqual(stands[0].Tint, stands[1].Tint);
  }

  // Compares the hand too, because it depends on every joint above it.
  private float GetDistance()
    => MathF.Max(Vector3.Distance(_stage.Faded[_hips].Translation, _stage.Sampled[_hips].Translation),
      Vector3.Distance(_stage.Faded[_hand].GetRow(1).AsVector3(), _stage.Sampled[_hand].GetRow(1).AsVector3()));
}
