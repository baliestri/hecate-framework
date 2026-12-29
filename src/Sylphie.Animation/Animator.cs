// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Sylphie.Core;

namespace Sylphie.Animation;

/// <summary>Plays one clip at a time and fades between them.</summary>
public sealed class Animator {
  /// <summary>How long it takes to go from one clip to the next.</summary>
  public const float FADE_SECONDS = 0.15f;

  private readonly JointPose[] _from;
  private readonly Matrix4x4[] _matrices;
  private readonly JointPose[] _poses;
  private readonly Skeleton _skeleton;
  private AnimationClip _clip;
  private float _fade = FADE_SECONDS;
  private float _time;

  /// <summary>Starts with a clip, without fading.</summary>
  public Animator(Skeleton skeleton, AnimationClip clip) {
    ArgumentNullException.ThrowIfNull(skeleton);
    ArgumentNullException.ThrowIfNull(clip);
    _skeleton = skeleton;
    _clip = clip;
    _from = skeleton.Rest.ToArray();
    _poses = skeleton.Rest.ToArray();
    _matrices = new Matrix4x4[skeleton.Count];
    Update(0);
  }

  /// <summary>Matrix of each joint relative to the model, after the last update.</summary>
  public ReadOnlySpan<Matrix4x4> Matrices => _matrices;

  /// <summary>Starts a clip, fading from the pose on screen. Playing the current clip again does nothing.</summary>
  public void Play(AnimationClip clip) {
    ArgumentNullException.ThrowIfNull(clip);
    if (ReferenceEquals(clip, _clip)) { return; }

    _poses.CopyTo(_from, 0);
    _clip = clip;
    _time = 0;
    _fade = 0;
  }

  /// <summary>Advances the clip and the fade, and calculates the matrices.</summary>
  public void Update(float seconds) {
    ArgumentOutOfRangeException.ThrowIfNegative(seconds);
    _time += seconds;
    _fade = MathF.Min(_fade + seconds, FADE_SECONDS);
    _skeleton.Rest.CopyTo(_poses);
    _clip.Sample(_time, _poses);
    var amount = Easing.SmoothStep(0, FADE_SECONDS, _fade);
    if (amount < 1) {
      for (var joint = 0; joint < _poses.Length; joint++)
        _poses[joint] = JointPose.Blend(_from[joint], _poses[joint], amount);
    }

    _skeleton.GetModelMatrices(_poses, _matrices);
  }
}
