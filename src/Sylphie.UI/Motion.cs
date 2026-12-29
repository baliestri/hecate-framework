// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Sylphie.Core;

namespace Sylphie.UI;

/// <summary>How long a change takes, and how it goes from the start to the end.</summary>
public sealed record Motion {
  private readonly Func<float, float> _curve;

  private Motion(float seconds, Func<float, float> curve) {
    ArgumentOutOfRangeException.ThrowIfNegativeOrZero(seconds);
    (Seconds, _curve) = (seconds, curve);
  }

  /// <summary>Duration, in seconds.</summary>
  public float Seconds { get; }

  /// <summary>Starts and ends slowly.</summary>
  public static Motion Smooth(float seconds)
    => new(seconds, static value => Easing.SmoothStep(0, 1, value));

  /// <summary>Passes a little of the end and comes back.</summary>
  public static Motion Bounce(float seconds)
    => new(seconds, Easing.Overshoot);

  /// <summary>Returns how much of the change happened after some seconds, where 1 is all of it.</summary>
  internal float GetProgress(float elapsed)
    => _curve(MathF.Min(elapsed / Seconds, 1));
}
