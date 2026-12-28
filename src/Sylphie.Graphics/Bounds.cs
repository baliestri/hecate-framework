// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using System.Runtime.InteropServices;
using Sylphie.Assets;

namespace Sylphie.Graphics;

/// <summary>Box aligned with the axes. The one that <see cref="Empty" /> returns contains nothing.</summary>
[StructLayout(LayoutKind.Auto)]
internal readonly record struct Bounds(Vector3 Minimum, Vector3 Maximum) {
  internal static Bounds Empty => new(new Vector3(float.PositiveInfinity), new Vector3(float.NegativeInfinity));

  internal Vector3 Center => (Minimum + Maximum) / 2;

  internal bool IsEmpty => Minimum.X > Maximum.X;

  internal static Bounds Of(ReadOnlySpan<MeshVertex> vertices) {
    var result = Empty;
    foreach (ref readonly var vertex in vertices)
      result = new Bounds(Vector3.Min(result.Minimum, vertex.Position), Vector3.Max(result.Maximum, vertex.Position));

    return result;
  }

  internal Bounds Union(in Bounds other)
    => new(Vector3.Min(Minimum, other.Minimum), Vector3.Max(Maximum, other.Maximum));

  /// <summary>Returns a box around this one after a transform, which turning can make larger than needed.</summary>
  internal Bounds Transform(in Matrix4x4 matrix) {
    var center = Vector3.Transform(Center, matrix);
    var half = (Maximum - Minimum) / 2;
    var reach = Vector3.Abs(new Vector3(matrix.M11, matrix.M12, matrix.M13)) * half.X +
                Vector3.Abs(new Vector3(matrix.M21, matrix.M22, matrix.M23)) * half.Y +
                Vector3.Abs(new Vector3(matrix.M31, matrix.M32, matrix.M33)) * half.Z;
    return new Bounds(center - reach, center + reach);
  }
}
