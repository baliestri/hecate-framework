// Copyright (c) Bruno Sales <me@baliestri.dev>. All rights reserved.
// See the LICENSE file in the repository root for full license text.

using Sylphie.Input;

namespace Sylphie.UI;

/// <summary>Actions of every interface. Players should not change them, or a wrong choice could trap them.</summary>
public static class InterfaceActions {
  /// <summary>Give it to the <see cref="PlayerInput" />. The <see cref="ScreenStack" /> activates it.</summary>
  public static ActionMap Map { get; } = new("Interface");

  /// <summary>Moves to the control above.</summary>
  public static ButtonAction Up { get; } = Map.Button("Up", Key.Up, GamepadButton.DpadUp);

  /// <summary>Moves to the control below.</summary>
  public static ButtonAction Down { get; } = Map.Button("Down", Key.Down, GamepadButton.DpadDown);

  /// <summary>Moves to the control at the left.</summary>
  public static ButtonAction Left { get; } = Map.Button("Left", Key.Left, GamepadButton.DpadLeft);

  /// <summary>Moves to the control at the right.</summary>
  public static ButtonAction Right { get; } = Map.Button("Right", Key.Right, GamepadButton.DpadRight);

  /// <summary>Moves to a control in any direction.</summary>
  public static StickAction Move { get; } = Map.Stick("Move", StickBinding.Stick(GamepadStick.Left));

  /// <summary>Presses the control that has the focus.</summary>
  public static ButtonAction Confirm { get; } =
    Map.Button("Confirm", Key.Enter, Key.NumpadEnter, GamepadButton.South);

  /// <summary>Leaves the screen.</summary>
  public static ButtonAction Back { get; } = Map.Button("Back", Key.Escape, GamepadButton.East);
}
