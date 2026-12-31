// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;

namespace Sylphie.Graphics;

/// <summary>
///   Places where the depth of field looks for the light that reaches a pixel, when its shape is a polygon. The shaders
///   find the ones of the disc on their own.
/// </summary>
internal sealed class ShapePoints {
  /// <summary>Points of the blur. DepthOfField.hlsl has the same number.</summary>
  internal const int MANY = 48;

  /// <summary>Points of what hides the space between the others, also in DepthOfField.hlsl.</summary>
  private const int FEW = 8;

  /// <summary>Bytes of all of them.</summary>
  internal const uint SIZE = (MANY + FEW) * 16;

  /// <summary>Part of a turn from a point to the next one that leaves no lines between them.</summary>
  private const float GOLDEN = 0.381966f;

  private readonly Vector4[] _points = new Vector4[MANY + FEW];
  private BlurShape _shape;

  /// <summary>Returns the two groups of a polygon. They stay the same until the next call.</summary>
  internal ReadOnlySpan<Vector4> Get(BlurShape shape) {
    if (shape == _shape) { return _points; }

    FillRings(_points.AsSpan(0, MANY), shape);
    FillSpiral(_points.AsSpan(MANY, FEW), shape);
    _shape = shape;
    return _points;
  }

  /// <summary>
  ///   Puts points in rings with the shape of a polygon, which has the area of a disc with a radius of 1. The outermost
  ///   one has a point in each corner, for the edges to be straight. In X and Y is the place, with Y down, in Z the size
  ///   that the polygon of a light needs to reach the point, up to 1, and in W how much the point counts, around 1.
  /// </summary>
  internal static void FillRings(Span<Vector4> points, BlurShape shape) {
    const int RINGS = 4;
    const float AREA = 1f / (RINGS * RINGS); // Of the innermost ring. The next ones have 3, 5, and 7 times as much.
    var outermost = (int)(points.Length * AREA * (2 * RINGS - 1) / shape.Sides + 0.5f) * shape.Sides;
    var inner = points.Length - outermost;
    var first = 0;
    for (var ring = 0; ring < RINGS; ring++) {
      // The other rings divide what is left, as much to each one as its area.
      var next = ring == RINGS - 1
        ? points.Length
        : (int)MathF.Round(inner * (ring + 1f) * (ring + 1) / ((RINGS - 1) * (RINGS - 1)));
      var count = next - first;
      for (var index = 0; index < count; index++) {
        // Half a space from a ring to the next one, so that the points make no lines from the center.
        var place = GetEdge(shape, (index + (RINGS - 1 - ring) * 0.5f) / count) * ((ring + 0.5f) / RINGS);
        // The sizes of the points of a ring go through all of its width. With the same one, a light would jump when its
        // radius passes it.
        var size = MathF.Sqrt((ring * ring + (2 * ring + 1) * ((index + 0.5f) * GOLDEN % 1)) * AREA);
        points[first + index] = new Vector4(place, size, (2 * ring + 1) * AREA * points.Length / count);
      }

      first = next;
    }
  }

  /// <summary>Same as <see cref="FillRings" />, for so few points that rings would leave holes.</summary>
  internal static void FillSpiral(Span<Vector4> points, BlurShape shape) {
    for (var index = 0; index < points.Length; index++) {
      var size = MathF.Sqrt((index + 0.5f) / points.Length);
      points[index] = new Vector4(GetEdge(shape, index * GOLDEN) * size, size, 1);
    }
  }

  /// <summary>
  ///   Returns the place at the edge of the polygon after a part of a turn, in a straight line from a corner to the next
  ///   one. A pixel looks for light on the side opposite to the one that the light goes to, so the first corner points
  ///   down.
  /// </summary>
  private static Vector2 GetEdge(BlurShape shape, float part) {
    var angle = MathF.Tau / shape.Sides;
    var radius = MathF.Sqrt(2 / (shape.Sides * MathF.Sin(angle)) * MathF.PI);
    var rotation = MathF.IEEERemainder(shape.Rotation, MathF.Tau);
    var turn = part % 1 * shape.Sides;
    var side = MathF.Floor(turn);
    return Vector2.Lerp(GetCorner(side), GetCorner(side + 1), turn - side);

    Vector2 GetCorner(float corner) {
      var (sine, cosine) = MathF.SinCos(rotation + corner * angle);
      return new Vector2(sine, cosine) * radius;
    }
  }
}
