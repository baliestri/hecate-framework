// Copyright (c) Bruno Sales <me@baliestri.dev>. All rights reserved.
// See the LICENSE file in the repository root for full license text.

namespace Sylphie.Input;

/// <summary>What gives a direction to a <see cref="StickAction" />.</summary>
public sealed record StickBinding {
  private StickBinding() { }

  internal GamepadStick? Source { get; private init; }
  internal ButtonBinding? Up { get; private init; }
  internal ButtonBinding? Down { get; private init; }
  internal ButtonBinding? Left { get; private init; }
  internal ButtonBinding? Right { get; private init; }

  /// <summary>A stick of the controller.</summary>
  public static StickBinding Stick(GamepadStick stick)
    => new() { Source = stick };

  /// <summary>Four buttons, such as W, S, A and D.</summary>
  public static StickBinding Buttons(ButtonBinding up, ButtonBinding down, ButtonBinding left, ButtonBinding right)
    => new() { Up = up, Down = down, Left = left, Right = right };
}
