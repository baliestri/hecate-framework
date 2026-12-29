// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using System.Runtime.CompilerServices;

namespace Sylphie.Particles;

/// <summary>Refuses numbers that would break the calculations later, when nobody would know where they came from.</summary>
internal static class Check {
  internal static float Finite(float value, [CallerArgumentExpression(nameof(value))] string name = "")
    => float.IsFinite(value) ? value : throw new ArgumentOutOfRangeException(name, value, "The number must be finite.");

  internal static Vector3 Finite(Vector3 value, string name) {
    Finite(value.X, name);
    Finite(value.Y, name);
    Finite(value.Z, name);
    return value;
  }

  internal static float NotNegative(float value, [CallerArgumentExpression(nameof(value))] string name = "") {
    ArgumentOutOfRangeException.ThrowIfNegative(Finite(value, name), name);
    return value;
  }

  internal static float Positive(float value, [CallerArgumentExpression(nameof(value))] string name = "") {
    ArgumentOutOfRangeException.ThrowIfNegativeOrZero(Finite(value, name), name);
    return value;
  }

  internal static int AtLeast(int minimum, int value, string name)
    => value >= minimum
      ? value
      : throw new ArgumentOutOfRangeException(name, value, $"The value must be at least {minimum}.");

  /// <summary>Checks the ages of the points of a curve.</summary>
  internal static void Ages(ReadOnlySpan<float> ages, string name) {
    if (ages.IsEmpty) { throw new ArgumentException("A curve needs at least one point.", name); }

    var last = 0f;
    foreach (var age in ages) {
      if (!(age >= last && age <= 1)) {
        throw new ArgumentException($"The ages must go from 0 to 1, in order, and {age} does not.", name);
      }

      last = age;
    }
  }
}
