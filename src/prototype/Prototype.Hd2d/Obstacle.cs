// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using System.Runtime.InteropServices;

namespace Prototype.Hd2d;

/// <summary>
///   Something on the ground that stops who walks: a rectangle with sides along the axes and corners that may be round.
/// </summary>
/// <param name="Center">Center of it, as X and Z.</param>
/// <param name="Half">Half of the size of the rectangle, which is zero in a circle.</param>
/// <param name="Radius">How far it goes from the rectangle, to every side.</param>
[StructLayout(LayoutKind.Auto)]
public readonly record struct Obstacle(Vector2 Center, Vector2 Half, float Radius) {
  private const int CONTACTS = 4;

  /// <summary>Distance that stays between who walks and what stopped them, in meters.</summary>
  private const float SKIN = 0.001f;

  /// <summary>Returns a rectangle with the given center and size.</summary>
  public static Obstacle Rectangle(float x, float z, float width, float depth)
    => new(new Vector2(x, z), new Vector2(width, depth) / 2, 0);

  /// <summary>Returns a circle.</summary>
  public static Obstacle Circle(float x, float z, float radius)
    => new(new Vector2(x, z), Vector2.Zero, radius);

  /// <summary>Returns how far a point is from it, in meters. It is negative inside.</summary>
  public float GetDistance(Vector2 point) {
    var outside = Vector2.Abs(point - Center) - Half;
    return Vector2.Max(outside, Vector2.Zero).Length() + MathF.Min(MathF.Max(outside.X, outside.Y), 0) - Radius;
  }

  /// <summary>Returns where a circle ends when it moves among obstacles, sliding on the ones that it touches.</summary>
  /// <remarks>The whole way is checked, so it crosses nothing and cuts no corner, however long the move is.</remarks>
  /// <param name="obstacles">What can stop it.</param>
  /// <param name="start">Center of the circle, which must be free.</param>
  /// <param name="move">How far it goes, if nothing stops it.</param>
  /// <param name="radius">Radius of the circle.</param>
  public static Vector2 Slide(ReadOnlySpan<Obstacle> obstacles, Vector2 start, Vector2 move, float radius) {
    var (place, rest) = (start, move);
    for (var contact = 0; contact < CONTACTS; contact++) {
      var (part, normal) = (1f, Vector2.Zero);
      foreach (var obstacle in obstacles)
        if (obstacle.Hit(place, rest, radius) is { } hit &&
            hit.Part < part) { (part, normal) = hit; }

      if (normal == Vector2.Zero) { return place + rest; }

      // It stops a little before the contact, so that the next move starts free.
      part = MathF.Max(0, part + SKIN / Vector2.Dot(rest, normal));
      place += rest * part;
      rest *= 1 - part;
      rest -= normal * Vector2.Dot(rest, normal);
      // Between two walls, it would go back and forth.
      if (Vector2.Dot(rest, move) <= 0) { return place; }
    }

    return place;
  }

  /// <summary>
  ///   Returns the part of a move, from 0 to 1, after which a circle touches it, and the direction out of it, or null.
  /// </summary>
  private (float Part, Vector2 Normal)? Hit(Vector2 start, Vector2 move, float radius) {
    // The center of the circle touches the same shape with a larger radius: two rectangles and a circle at each corner.
    var reach = Radius + radius;
    var from = start - Center;
    var first = HitRectangle(from, move, Half + new Vector2(reach, 0));
    Keep(HitRectangle(from, move, Half + new Vector2(0, reach)));
    for (var corner = 0; corner < 4; corner++) {
      var side = new Vector2(corner % 2 == 0 ? 1 : -1, corner < 2 ? 1 : -1);
      Keep(HitCircle(from - Half * side, move, reach));
    }

    return first;

    void Keep((float Part, Vector2 Normal)? hit) {
      if (hit is { } found &&
          (first is null || found.Part < first.Value.Part)) { first = hit; }
    }
  }

  private static (float Part, Vector2 Normal)? HitRectangle(Vector2 from, Vector2 move, Vector2 half) {
    var (enter, leave, normal) = (float.NegativeInfinity, float.PositiveInfinity, Vector2.Zero);
    for (var axis = 0; axis < 2; axis++) {
      if (move[axis] == 0) {
        if (MathF.Abs(from[axis]) >= half[axis]) { return null; }

        continue;
      }

      var side = MathF.Sign(move[axis]);
      var near = (-half[axis] * side - from[axis]) / move[axis];
      if (near > enter) { (enter, normal) = (near, axis == 0 ? new Vector2(-side, 0) : new Vector2(0, -side)); }

      leave = MathF.Min(leave, (half[axis] * side - from[axis]) / move[axis]);
    }

    return enter is >= 0 and <= 1 && enter < leave ? (enter, normal) : null;
  }

  private static (float Part, Vector2 Normal)? HitCircle(Vector2 from, Vector2 move, float radius) {
    var approach = Vector2.Dot(from, move);
    if (approach >= 0) { return null; }

    var length = move.LengthSquared();
    var root = approach * approach - length * (from.LengthSquared() - radius * radius);
    if (root <= 0) { return null; }

    var part = MathF.Max(0, (-approach - MathF.Sqrt(root)) / length);
    return part <= 1 ? (part, Vector2.Normalize(from + move * part)) : null;
  }
}
