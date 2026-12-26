// Copyright (c) Bruno Sales <me@baliestri.dev>. All rights reserved.
// See the LICENSE file in the repository root for full license text.

namespace Sylphie.Core;

/// <summary>Smooth ways to go from one value to another.</summary>
public static class Easing {
  /// <summary>Returns 0 before <paramref name="from" />, 1 after <paramref name="to" />, and a smooth curve between.</summary>
  public static float SmoothStep(float from, float to, float value) {
    var amount = Math.Clamp((value - from) / (to - from), 0, 1);
    return amount * amount * (3 - 2 * amount);
  }

  /// <summary>Approaches a target at the same speed regardless of frame rate.</summary>
  public static float Damp(float current, float target, float rate, float seconds)
    => float.Lerp(target, current, MathF.Exp(-rate * seconds));
}
