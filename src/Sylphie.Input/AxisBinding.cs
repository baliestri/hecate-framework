// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Sylphie.Input;

/// <summary>What changes an <see cref="AxisAction" />.</summary>
public sealed record AxisBinding {
  private AxisBinding() { }

  /// <summary>The wheel of the mouse, where each step is worth 1.</summary>
  public static AxisBinding Wheel { get; } = new();

  /// <summary>Button that decreases the value, or null when it is not made of buttons.</summary>
  public ButtonBinding? Negative { get; private init; }

  /// <summary>Button that increases the value, or null when it is not made of buttons.</summary>
  public ButtonBinding? Positive { get; private init; }

  /// <summary>Stick or trigger of the controller, or null.</summary>
  public GamepadAxis? Axis { get; private init; }

  internal float Speed { get; private init; }

  /// <summary>A stick or a trigger of the controller.</summary>
  /// <param name="axis">Part of the controller.</param>
  /// <param name="speed">How much the value changes in a second with the axis at 1.</param>
  public static AxisBinding Gamepad(GamepadAxis axis, float speed) {
    ArgumentOutOfRangeException.ThrowIfZero(speed);
    return new AxisBinding { Axis = axis, Speed = speed };
  }

  /// <summary>Two buttons that decrease and increase the value while they are down.</summary>
  /// <param name="negative">Button that decreases it.</param>
  /// <param name="positive">Button that increases it.</param>
  /// <param name="speed">How much it changes in a second.</param>
  public static AxisBinding Buttons(ButtonBinding negative, ButtonBinding positive, float speed) {
    ArgumentOutOfRangeException.ThrowIfNegativeOrZero(speed);
    return new AxisBinding { Negative = negative, Positive = positive, Speed = speed };
  }

  /// <summary>Whether a device has some part of it. Two buttons may be of different devices.</summary>
  public bool Uses(InputDevice device)
    => Negative?.Device == device || Positive?.Device == device ||
       Negative is null && device == (Axis is null ? InputDevice.KeyboardAndMouse : InputDevice.Gamepad);
}
