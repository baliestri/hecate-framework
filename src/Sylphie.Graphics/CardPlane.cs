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

  /// <summary>
  ///   Returns a box around a billboard. The one of a billboard that turns with the camera has room for every direction,
  ///   so that turning the camera changes nothing.
  /// </summary>
  internal static Bounds GetBounds(in Billboard billboard) {
    if (billboard.Facing is BillboardFacing.Fixed) {
      return Create(billboard, CardAxes.Turn(billboard.Orientation)).GetBounds();
    }

    // As if the pivot were at zero and the rectangle on the plane of X and Y.
    var box = Create(billboard with { Position = Vector3.Zero }, new CardAxes(Vector3.UnitX, Vector3.UnitY))
      .GetBounds();
    var width = MathF.Max(-box.Minimum.X, box.Maximum.X);
    var height = MathF.Max(-box.Minimum.Y, box.Maximum.Y);
    // Parallel to the screen, its height also goes along the ground.
    var reach = billboard.Facing is BillboardFacing.Camera ? new Vector2(width, height).Length() : width;
    return new Bounds(billboard.Position + new Vector3(-reach, MathF.Min(box.Minimum.Y, 0), -reach),
      billboard.Position + new Vector3(reach, MathF.Max(box.Maximum.Y, 0), reach));
  }

  private Bounds GetBounds() {
    var least = Corner + Vector3.Min(Right, Vector3.Zero) + Vector3.Min(Up, Vector3.Zero);
    var greatest = Corner + Vector3.Max(Right, Vector3.Zero) + Vector3.Max(Up, Vector3.Zero);
    return new Bounds(least, greatest);
  }
}
