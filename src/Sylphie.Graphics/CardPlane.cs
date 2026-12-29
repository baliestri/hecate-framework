// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using System.Runtime.InteropServices;

namespace Sylphie.Graphics;

/// <summary>Rectangle in the world.</summary>
/// <param name="Corner">Its bottom left.</param>
/// <param name="Right">Along its whole width.</param>
/// <param name="Up">Along its whole height.</param>
[StructLayout(LayoutKind.Auto)]
internal readonly record struct CardPlane(Vector3 Corner, Vector3 Right, Vector3 Up) {
  internal Vector3 Center => Corner + (Right + Up) / 2;

  /// <summary>Places a billboard along the given axes, with its pivot in its position.</summary>
  internal static CardPlane Create(in Billboard billboard, in CardAxes axes) {
    var (sine, cosine) = MathF.SinCos(billboard.Rotation);
    var right = (axes.Right * cosine + axes.Up * sine) * billboard.Size.X;
    var up = (axes.Up * cosine - axes.Right * sine) * billboard.Size.Y;
    return new CardPlane(billboard.Position - right * billboard.Pivot.X - up * billboard.Pivot.Y, right, up);
  }
}
