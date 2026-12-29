// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using System.Runtime.InteropServices;

namespace Sylphie.Animation;

/// <summary>Position and rotation of a joint, relative to its parent.</summary>
/// <param name="Translation">Position relative to the parent.</param>
/// <param name="Rotation">Rotation relative to the parent.</param>
[StructLayout(LayoutKind.Auto)]
public readonly record struct JointPose(Vector3 Translation, Quaternion Rotation) {
  /// <summary>Mixes two poses, from the first one at 0 to the second one at 1.</summary>
  public static JointPose Blend(in JointPose from, in JointPose to, float amount)
    => new(Vector3.Lerp(from.Translation, to.Translation, amount),
      Quaternion.Slerp(from.Rotation, to.Rotation, amount));

  /// <summary>Returns the matrix that takes points from the joint to its parent.</summary>
  public Matrix4x4 ToMatrix()
    => Matrix4x4.CreateFromQuaternion(Rotation) * Matrix4x4.CreateTranslation(Translation);
}
