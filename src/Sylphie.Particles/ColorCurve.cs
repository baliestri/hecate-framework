// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;

namespace Sylphie.Particles;

/// <summary>Linear color that changes with the age of a particle, by the same rules of <see cref="Curve" />.</summary>
public sealed class ColorCurve {
  private readonly float[] _ages;
  private readonly Vector3[] _colors;

  /// <summary>Creates a color that is always the same.</summary>
  /// <exception cref="ArgumentOutOfRangeException">The color is not finite.</exception>
  public ColorCurve(Vector3 color) : this((0, color)) { }

  /// <summary>Creates a curve from its points, in the order of their ages.</summary>
  /// <exception cref="ArgumentException">There are no points, or their ages are not in order from 0 to 1.</exception>
  /// <exception cref="ArgumentOutOfRangeException">A color is not finite.</exception>
  public ColorCurve(params ReadOnlySpan<(float Age, Vector3 Color)> points) {
    _ages = new float[points.Length];
    _colors = new Vector3[points.Length];
    for (var index = 0; index < points.Length; index++) {
      (_ages[index], var color) = points[index];
      _colors[index] = Check.Finite(color, nameof(points));
    }

    Check.Ages(_ages, nameof(points));
  }

  /// <summary>Returns the color at an age from 0 to 1.</summary>
  public Vector3 Evaluate(float age) {
    var point = Curve.Find(_ages, age);
    if (point < 0) { return _colors[0]; }

    return point == _ages.Length - 1
      ? _colors[point]
      : Vector3.Lerp(_colors[point], _colors[point + 1], Curve.GetAmount(_ages, point, age));
  }
}
