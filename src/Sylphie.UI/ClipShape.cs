// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Drawing;
using System.Numerics;
using System.Runtime.InteropServices;

namespace Sylphie.UI;

/// <summary>Shape outside which nothing is drawn, with soft edges.</summary>
/// <param name="Area">Place on the screen, in pixels.</param>
/// <param name="Radius">Radius of each corner, in pixels.</param>
/// <param name="Slant">Angle of its sides, in radians. A positive one takes the top to the right.</param>
[StructLayout(LayoutKind.Auto)]
public readonly record struct ClipShape(RectangleF Area, Corners Radius, float Slant) {
  /// <summary>Returns a slant that can be drawn, whose sides go at most as much to the side as up.</summary>
  /// <exception cref="ArgumentOutOfRangeException">It is not less than an eighth of a turn, to any side.</exception>
  internal static float VerifySlant(float slant)
    => MathF.Abs(slant) < MathF.PI / 4
      ? slant
      : throw new ArgumentOutOfRangeException(nameof(slant), slant,
        "A slant must be less than an eighth of a turn, to any side.");

  /// <summary>Returns whether a point is inside.</summary>
  internal bool Contains(Vector2 point) {
    var (x, y) = (point.X - Area.X - Area.Width / 2, point.Y - Area.Y - Area.Height / 2);
    x += y * MathF.Tan(Slant);
    var radius = (x > 0, y > 0) switch {
      (false, false) => Radius.TopLeft, (true, false) => Radius.TopRight, (true, true) => Radius.BottomRight,
      var _ => Radius.BottomLeft
    };
    var outside = new Vector2(MathF.Abs(x) - Area.Width / 2 + radius, MathF.Abs(y) - Area.Height / 2 + radius);
    return MathF.Max(outside.X, outside.Y) <= radius &&
           Vector2.Max(outside, Vector2.Zero).LengthSquared() <= radius * radius;
  }
}
