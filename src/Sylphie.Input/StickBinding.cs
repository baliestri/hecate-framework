// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Sylphie.Input;

/// <summary>What gives a direction to a <see cref="StickAction" />.</summary>
public sealed record StickBinding {
  private StickBinding() { }

  /// <summary>Stick of the controller, or null when it is made of buttons.</summary>
  public GamepadStick? Source { get; private init; }

  /// <summary>Button that goes up, or null when it is a stick.</summary>
  public ButtonBinding? Up { get; private init; }

  /// <summary>Button that goes down, or null when it is a stick.</summary>
  public ButtonBinding? Down { get; private init; }

  /// <summary>Button that goes to the left, or null when it is a stick.</summary>
  public ButtonBinding? Left { get; private init; }

  /// <summary>Button that goes to the right, or null when it is a stick.</summary>
  public ButtonBinding? Right { get; private init; }

  /// <summary>A stick of the controller.</summary>
  public static StickBinding Stick(GamepadStick stick)
    => new() { Source = stick };

  /// <summary>Four buttons, such as W, S, A and D.</summary>
  public static StickBinding Buttons(ButtonBinding up, ButtonBinding down, ButtonBinding left, ButtonBinding right)
    => new() { Up = up, Down = down, Left = left, Right = right };

  /// <summary>Whether a device has some part of it. The buttons may be of different devices.</summary>
  public bool Uses(InputDevice device)
    => Source is null
      ? Up?.Device == device || Down?.Device == device || Left?.Device == device || Right?.Device == device
      : device == InputDevice.Gamepad;
}
