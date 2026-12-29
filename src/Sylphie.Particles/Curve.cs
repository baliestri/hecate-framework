// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Sylphie.Particles;

/// <summary>
///   Number that changes with the age of a particle, from 0 when it is born to 1 when it dies. Between two points it
///   changes evenly, and before the first one and after the last one it does not change.
/// </summary>
public sealed class Curve {
  private readonly float[] _ages;
  private readonly float[] _areas; // From the birth to each point.
  private readonly float[] _values;

  /// <summary>Creates a curve that is always the same.</summary>
  /// <exception cref="ArgumentOutOfRangeException">The value is not finite.</exception>
  public Curve(float value) : this((0, value)) { }

  /// <summary>
  ///   Creates a curve from its points, in the order of their ages. Two of them at the same age make a jump, and the last
  ///   of them is the value at that age.
  /// </summary>
  /// <exception cref="ArgumentException">There are no points, or their ages are not in order from 0 to 1.</exception>
  /// <exception cref="ArgumentOutOfRangeException">A value is not finite.</exception>
  public Curve(params ReadOnlySpan<(float Age, float Value)> points) {
    _ages = new float[points.Length];
    _areas = new float[points.Length];
    _values = new float[points.Length];
    for (var index = 0; index < points.Length; index++)
      (_ages[index], _values[index]) = (points[index].Age, Check.Finite(points[index].Value, nameof(points)));

    Check.Ages(_ages, nameof(points));
    _areas[0] = _ages[0] * _values[0];
    for (var index = 1; index < _ages.Length; index++)
      _areas[index] = _areas[index - 1] +
                      (_ages[index] - _ages[index - 1]) * (_values[index - 1] + _values[index]) / 2;
  }

  /// <summary>Returns the value at an age from 0 to 1.</summary>
  public float Evaluate(float age) {
    var point = Find(_ages, age);
    return point < 0 ? _values[0] : Evaluate(point, age);
  }

  /// <summary>Returns the area under the curve from the birth to an age, which turns a speed into a distance.</summary>
  public float Integrate(float age) {
    var point = Find(_ages, age);
    return point < 0
      ? age * _values[0]
      : _areas[point] + (age - _ages[point]) * (_values[point] + Evaluate(point, age)) / 2;
  }

  /// <summary>Returns the last point that is not after an age, or -1 when all of them are.</summary>
  internal static int Find(ReadOnlySpan<float> ages, float age) {
    // Curves have few points, so there is nothing faster.
    var point = ages.Length - 1;
    while (point >= 0 &&
           ages[point] > age) point--;

    return point;
  }

  /// <summary>Returns how far an age is between a point and the next one, from 0 to 1.</summary>
  internal static float GetAmount(ReadOnlySpan<float> ages, int point, float age)
    => (age - ages[point]) / (ages[point + 1] - ages[point]);

  private float Evaluate(int point, float age)
    => point == _ages.Length - 1
      ? _values[point]
      : float.Lerp(_values[point], _values[point + 1], GetAmount(_ages, point, age));
}
