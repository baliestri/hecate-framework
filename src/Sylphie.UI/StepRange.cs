// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Globalization;
using System.Runtime.InteropServices;

namespace Sylphie.UI;

/// <summary>
///   Values that a player can choose, from a minimum to a maximum. When the last step does not fit, it is shorter.
/// </summary>
/// <param name="Minimum">First value.</param>
/// <param name="Maximum">Last value.</param>
/// <param name="Step">Distance between the values, from the minimum.</param>
[StructLayout(LayoutKind.Auto)]
internal readonly record struct StepRange(double Minimum, double Maximum, double Step) {
  /// <summary>Part of a step that only comes from numbers such as 0.05, which are never exact.</summary>
  private const double TOLERANCE = 1e-4;

  /// <summary>How many steps there are, with the shorter one.</summary>
  private double Count => Math.Max(1, Math.Ceiling((Maximum - Minimum) / Step - TOLERANCE));

  /// <summary>Uses the numbers as someone wrote them, such as 0.05 and not 0.0500000007.</summary>
  internal static StepRange Create(float minimum, float maximum, float step) {
    return new StepRange(Read(minimum), Read(maximum), Read(step));

    static double Read(float value) {
      return double.Parse(value.ToString(CultureInfo.InvariantCulture), CultureInfo.InvariantCulture);
    }
  }

  /// <summary>Returns the closest value that is not outside.</summary>
  internal double Limit(double value)
    => double.IsNaN(value) ? Minimum : Math.Clamp(value, Minimum, Maximum);

  /// <summary>Returns the first value after another one, which may be between two steps.</summary>
  /// <param name="value">Where to start.</param>
  /// <param name="direction">1 to go to the maximum, or -1 to the minimum.</param>
  internal double GetNext(double value, int direction) {
    var position = (Limit(value) - Minimum) / Step;
    return GetValue(direction > 0 ? Math.Floor(position + TOLERANCE) + 1 : Math.Ceiling(position - TOLERANCE) - 1);
  }

  /// <summary>Returns the value closest to another one.</summary>
  internal double GetNearest(double value) {
    value = Limit(value);
    var index = Math.Floor((value - Minimum) / Step);
    var (before, after) = (GetValue(index), GetValue(index + 1));
    return value - before < after - value ? before : after;
  }

  /// <summary>Each value comes from its index, because adding steps would also add their errors.</summary>
  private double GetValue(double index)
    => index >= Count ? Maximum : Minimum + Math.Max(0, index) * Step;
}
