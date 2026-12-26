// Copyright (c) Bruno Sales <me@baliestri.dev>. All rights reserved.
// See the LICENSE file in the repository root for full license text.

namespace Sylphie.Input;

/// <summary>What changes an <see cref="AxisAction" />.</summary>
public sealed record AxisBinding {
  private AxisBinding() { }

  /// <summary>The wheel of the mouse, where each step is worth 1.</summary>
  public static AxisBinding Wheel { get; } = new();

  internal ButtonBinding? Negative { get; private init; }
  internal ButtonBinding? Positive { get; private init; }
  internal float Speed { get; private init; }

  /// <summary>Two buttons that decrease and increase the value while they are down.</summary>
  /// <param name="negative">Button that decreases it.</param>
  /// <param name="positive">Button that increases it.</param>
  /// <param name="speed">How much it changes in a second.</param>
  public static AxisBinding Buttons(ButtonBinding negative, ButtonBinding positive, float speed) {
    ArgumentOutOfRangeException.ThrowIfNegativeOrZero(speed);
    return new AxisBinding { Negative = negative, Positive = positive, Speed = speed };
  }
}
