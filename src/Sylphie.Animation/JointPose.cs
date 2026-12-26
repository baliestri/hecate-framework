// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using System.Runtime.InteropServices;

namespace Sylphie.Animation;

/// <summary>Position and rotation of a joint, relative to its parent.</summary>
[StructLayout(LayoutKind.Auto)]
public readonly record struct JointPose(Vector3 Translation, Quaternion Rotation) {
  public static JointPose Blend(in JointPose from, in JointPose to, float amount)
    => new(Vector3.Lerp(from.Translation, to.Translation, amount),
      Quaternion.Slerp(from.Rotation, to.Rotation, amount));

  public Matrix4x4 ToMatrix()
    => Matrix4x4.CreateFromQuaternion(Rotation) * Matrix4x4.CreateTranslation(Translation);
}
