// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Sylphie.Animation;
using Sylphie.Core;
using Sylphie.Graphics;

namespace Prototype.Animation;

/// <summary>Two puppets with the same clip at the same time: one with an <see cref="Animator" /> and one without.</summary>
public sealed class PuppetStage {
  /// <summary>How much time passes in a step.</summary>
  public const float STEP_SECONDS = 1f / 60;

  private const int SLOWEST = -3;
  private const int FASTEST = 1;
  private readonly static Matrix4x4 _fadedPlace = Matrix4x4.CreateTranslation(-1.5f, 0, 0);
  private readonly static Matrix4x4 _sampledPlace = Matrix4x4.CreateTranslation(1.5f, 0, 0);
  private readonly static Vector4 _fadedColor = LinearColor.FromRgb(0x4F8FBF);
  private readonly static Vector4 _sampledColor = LinearColor.FromRgb(0xBF5F4F);
  private readonly Animator _animator;
  private readonly PuppetModel _model;
  private readonly SampledPuppet _sampled;
  private PuppetClip _clip;
  private int _doublings;
  private bool _isPaused;
  private float _time;

  /// <summary>Starts both puppets with a clip.</summary>
  public PuppetStage(PuppetModel model, PuppetClip clip) {
    ArgumentNullException.ThrowIfNull(model);
    _model = model;
    _clip = clip;
    _animator = new Animator(model.Skeleton, model.GetClip(clip));
    _sampled = new SampledPuppet(model);
    _sampled.Show(clip, 0);
  }

  /// <summary>Joints of the puppet that fades from one clip to the next.</summary>
  public ReadOnlySpan<Matrix4x4> Faded => _animator.Matrices;

  /// <summary>Joints of the puppet that jumps to the next clip.</summary>
  public ReadOnlySpan<Matrix4x4> Sampled => _sampled.Matrices;

  /// <summary>How fast the time passes, from 0.125 to 2.</summary>
  public float Speed => MathF.Pow(2, _doublings);

  /// <summary>Starts a clip from its beginning, unless it is already playing.</summary>
  public void Play(PuppetClip clip) {
    if (clip == _clip) { return; }

    _animator.Play(_model.GetClip(clip));
    _clip = clip;
    _time = 0;
  }

  /// <summary>Stops the time, or lets it go on.</summary>
  public void TogglePause()
    => _isPaused = !_isPaused;

  /// <summary>Pauses and advances a little, whatever the speed is.</summary>
  public void Step() {
    _isPaused = true;
    Move(STEP_SECONDS);
  }

  /// <summary>Doubles the speed the given number of times, or halves it when the number is negative.</summary>
  public void ChangeSpeed(int doublings)
    => _doublings = Math.Clamp(_doublings + doublings, SLOWEST, FASTEST);

  /// <summary>Moves both puppets, unless they are paused.</summary>
  public void Advance(float seconds)
    => Move(_isPaused ? 0 : seconds * Speed);

  /// <summary>Adds both puppets to a frame.</summary>
  public void Draw(RenderFrame frame) {
    _model.Draw(frame, Faded, _fadedPlace, _fadedColor);
    _model.Draw(frame, Sampled, _sampledPlace, _sampledColor);
  }

  private void Move(float seconds) {
    _time += seconds;
    _animator.Update(seconds);
    _sampled.Show(_clip, _time);
  }
}
