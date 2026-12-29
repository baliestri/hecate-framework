// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Runtime.InteropServices;

namespace Sylphie.Particles;

/// <summary>Values between which each particle gets its own when it is born.</summary>
[StructLayout(LayoutKind.Auto)]
public readonly record struct FloatRange {
  /// <summary>Creates a range.</summary>
  /// <exception cref="ArgumentOutOfRangeException">
  ///   The minimum is above the maximum, or one of them is not finite.
  /// </exception>
  public FloatRange(float minimum, float maximum) {
    Check.Finite(minimum);
    Check.Finite(maximum);
    ArgumentOutOfRangeException.ThrowIfGreaterThan(minimum, maximum);
    (Minimum, Maximum) = (minimum, maximum);
  }

  /// <summary>Creates a range with a single value, which every particle gets.</summary>
  /// <exception cref="ArgumentOutOfRangeException">The value is not finite.</exception>
  public FloatRange(float value) : this(value, value) { }

  /// <summary>Least value.</summary>
  public float Minimum { get; }

  /// <summary>Greatest value.</summary>
  public float Maximum { get; }

  /// <param name="amount">Place in the range, from 0 to 1.</param>
  internal float At(float amount)
    => Minimum + (Maximum - Minimum) * amount;
}
