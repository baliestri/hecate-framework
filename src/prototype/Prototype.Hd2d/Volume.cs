// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Sylphie.Core;

namespace Prototype.Hd2d;

/// <summary>A convex part of a building, which can hide someone.</summary>
public sealed class Volume {
  /// <summary>Less than this inside of it, in meters, hides nothing.</summary>
  private const float LEAST = 0.01f;

  /// <summary>Points inside have a product with each normal that is not larger than its distance.</summary>
  private readonly (Vector3 Normal, float Distance)[] _sides;

  private Volume(params (Vector3 Normal, float Distance)[] sides)
    => _sides = sides;

  /// <summary>Returns a box between two corners.</summary>
  public static Volume CreateBox(Vector3 least, Vector3 most)
    => new((Vector3.UnitX, most.X), (-Vector3.UnitX, -least.X), (Vector3.UnitY, most.Y), (-Vector3.UnitY, -least.Y),
      (Vector3.UnitZ, most.Z), (-Vector3.UnitZ, -least.Z));

  /// <summary>Returns a roof that fills a box: its top is a line along X, and it goes down to both sides.</summary>
  public static Volume CreateRoof(Vector3 least, Vector3 most) {
    var middle = (least.Z + most.Z) / 2;
    var half = most.Z - middle;
    var top = new Vector3(0, most.Y, middle);
    var front = Vector3.Normalize(new Vector3(0, half, most.Y - least.Y));
    var back = front with { Z = -front.Z };
    return new Volume((Vector3.UnitX, most.X), (-Vector3.UnitX, -least.X), (-Vector3.UnitY, -least.Y),
      (front, Vector3.Dot(front, top)), (back, Vector3.Dot(back, top)));
  }

  /// <summary>Whether a ray goes through it before a distance.</summary>
  public bool Blocks(in Ray ray, float distance) {
    var (enter, leave) = (0f, distance);
    foreach (var (normal, side) in _sides) {
      var speed = Vector3.Dot(normal, ray.Direction);
      var space = side - Vector3.Dot(normal, ray.Origin);
      if (speed == 0) {
        if (space < 0) { return false; }
      }
      else if (speed < 0) { enter = MathF.Max(enter, space / speed); }
      else { leave = MathF.Min(leave, space / speed); }
    }

    return leave - enter > LEAST;
  }
}
