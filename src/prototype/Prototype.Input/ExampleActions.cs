// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Sylphie.Input;

namespace Prototype.Input;

/// <summary>Commands of games that do not exist, for the examples of the <see cref="PromptGallery" />.</summary>
public static class ExampleActions {
  // No player has this map, so its actions are only shown.
  private readonly static ActionMap _map = new("Examples");

  /// <summary>Opens what is in front of the character.</summary>
  public static ButtonAction Open { get; } = _map.Button("Open", Key.E, GamepadButton.South);

  /// <summary>Talks to who is in front of the character.</summary>
  public static ButtonAction Talk { get; } = _map.Button("Talk", Key.F, GamepadButton.West);

  /// <summary>Shows the map.</summary>
  public static ButtonAction Map { get; } = _map.Button("Map", Key.M, GamepadButton.North);

  /// <summary>Runs.</summary>
  public static ButtonAction Run { get; } = _map.Button("Run", Key.LeftShift, GamepadButton.RightTrigger);

  /// <summary>Walks.</summary>
  public static StickAction Move { get; } = _map.Stick("Move", StickBinding.Buttons(Key.W, Key.S, Key.A, Key.D),
    StickBinding.Stick(GamepadStick.Left));

  /// <summary>Jumps.</summary>
  public static ButtonAction Jump { get; } = _map.Button("Jump", Key.Space, GamepadButton.South);

  /// <summary>Lowers the character.</summary>
  public static ButtonAction Crouch { get; } = _map.Button("Crouch", Key.LeftControl, GamepadButton.LeftStick);

  /// <summary>Aims.</summary>
  public static ButtonAction Aim { get; } = _map.Button("Aim", PointerButton.Right, GamepadButton.LeftTrigger);

  /// <summary>Throws.</summary>
  public static ButtonAction Throw { get; } = _map.Button("Throw", PointerButton.Left, GamepadButton.RightTrigger);

  /// <summary>Changes the distance.</summary>
  public static AxisAction Zoom { get; } = _map.Axis("Zoom", AxisBinding.Wheel,
    AxisBinding.Buttons(GamepadButton.DpadDown, GamepadButton.DpadUp, 1));

  /// <summary>Goes to the previous page.</summary>
  public static ButtonAction Previous { get; } = _map.Button("Previous", Key.PageUp, GamepadButton.LeftShoulder);

  /// <summary>Goes to the next page.</summary>
  public static ButtonAction Next { get; } = _map.Button("Next", Key.PageDown, GamepadButton.RightShoulder);

  /// <summary>Chooses.</summary>
  public static ButtonAction Confirm { get; } = _map.Button("Confirm", Key.Enter, GamepadButton.South);

  /// <summary>Goes back.</summary>
  public static ButtonAction Back { get; } = _map.Button("Back", Key.Escape, GamepadButton.East);

  /// <summary>Saves.</summary>
  public static ButtonAction Save { get; } =
    _map.Button("Save", Key.S.With(Modifiers.Control), GamepadButton.Start);
}
