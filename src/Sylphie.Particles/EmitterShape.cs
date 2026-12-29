// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using System.Runtime.InteropServices;

namespace Sylphie.Particles;

/// <summary>Where the particles of an emitter are born, and to where they go. The default is a point.</summary>
[StructLayout(LayoutKind.Auto)]
public readonly record struct EmitterShape {
  private readonly float _angle;
  private readonly bool _isCone;
  private readonly float _radius;

  private EmitterShape(float angle, float radius)
    => (_isCone, _angle, _radius) = (true, angle, radius);

  /// <summary>Every particle is born in the place of the emitter and goes to any side.</summary>
  public static EmitterShape Point => default;

  /// <summary>
  ///   The particles are born in a disc on the ground of the emitter and go up, along its Y axis, opening to the sides.
  /// </summary>
  /// <param name="angle">
  ///   Radians between the axis and the direction that is the farthest from it, from 0, where all of them are parallel, to
  ///   π, where they go to any side.
  /// </param>
  /// <param name="radius">Radius of the disc in meters, or 0 for all of them to be born in the center.</param>
  /// <exception cref="ArgumentOutOfRangeException">The angle or the radius is out of its limits.</exception>
  public static EmitterShape Cone(float angle, float radius = 0) {
    Check.NotNegative(angle);
    ArgumentOutOfRangeException.ThrowIfGreaterThan(angle, MathF.PI);
    return new EmitterShape(angle, Check.NotNegative(radius));
  }

  /// <summary>Returns where a particle is born and the unit vector to where it goes, in the space of the emitter.</summary>
  /// <remarks>It always takes four numbers, so that a change of shape does not change the rest of the sequence.</remarks>
  internal (Vector3 Origin, Vector3 Direction) Sample(ref ParticleRandom random) {
    // The square root spreads them over the area of the disc instead of along its radius.
    var distance = _radius * MathF.Sqrt(random.NextSingle());
    var (z, x) = MathF.SinCos(MathF.Tau * random.NextSingle());
    var origin = new Vector3(x, 0, z) * distance;

    // The height of a point on a sphere is spread evenly, which spreads the points over its surface.
    var lowest = _isCone ? MathF.Cos(_angle) : -1;
    var height = float.Lerp(1, lowest, random.NextSingle());
    (z, x) = MathF.SinCos(MathF.Tau * random.NextSingle());
    return (origin, new Vector3(x, 0, z) * MathF.Sqrt(MathF.Max(1 - height * height, 0)) + new Vector3(0, height, 0));
  }
}
