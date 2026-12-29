// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Sylphie.Animation;

namespace Prototype.Animation;

/// <summary>Shows a clip at any time by sampling it, without an <see cref="Animator" />.</summary>
/// <param name="model">Skeleton and clips of the puppet.</param>
public sealed class SampledPuppet(PuppetModel model) {
  private readonly Matrix4x4[] _matrices = new Matrix4x4[model.Skeleton.Count];
  private readonly JointPose[] _poses = new JointPose[model.Skeleton.Count];

  /// <summary>Matrix of each joint relative to the puppet.</summary>
  public ReadOnlySpan<Matrix4x4> Matrices => _matrices;

  /// <summary>Calculates the matrices for a moment of a clip.</summary>
  public void Show(PuppetClip clip, float seconds) {
    // A clip changes only the joints that it moves, so the others must go back to rest first.
    model.Skeleton.Rest.CopyTo(_poses);
    model.GetClip(clip).Sample(seconds, _poses);
    model.Skeleton.GetModelMatrices(_poses, _matrices);
  }
}
