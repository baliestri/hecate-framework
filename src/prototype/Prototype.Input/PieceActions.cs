// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Sylphie.Input;

namespace Prototype.Input;

/// <summary>What the player does with the piece, while no screen has the focus.</summary>
public static class PieceActions {
  /// <summary>Actions of this class.</summary>
  public readonly static ActionMap Map = new("Piece");

  /// <summary>Walks. The keys give a direction like the one of a stick.</summary>
  public readonly static StickAction Move = Map.Stick("Move", StickBinding.Buttons(Key.W, Key.S, Key.A, Key.D),
    StickBinding.Stick(GamepadStick.Left));

  /// <summary>Changes the size: by steps with the wheel, and little by little with the others.</summary>
  public readonly static AxisAction Resize = Map.Axis("Resize", AxisBinding.Wheel,
    AxisBinding.Buttons(Key.PageDown, Key.PageUp, 6), AxisBinding.Gamepad(GamepadAxis.RightY, 6));

  /// <summary>Walks faster while it is held.</summary>
  public readonly static ButtonAction Run = Map.Button("Run", Key.LeftShift, GamepadButton.RightTrigger);

  /// <summary>Jumps, when it is on the ground.</summary>
  public readonly static ButtonAction Jump = Map.Button("Jump", Key.Space, GamepadButton.South);

  /// <summary>Changes the color.</summary>
  public readonly static ButtonAction Paint = Map.Button("Paint", Key.C, GamepadButton.West);

  /// <summary>Goes back to the center. The key alone does nothing.</summary>
  public readonly static ButtonAction Center =
    Map.Button("Center", Key.R.With(Modifiers.Control), GamepadButton.North);
}
