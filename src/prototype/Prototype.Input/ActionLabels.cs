// Copyright (c) Bruno Sales <me@baliestri.dev>. All rights reserved.
// See the LICENSE file in the repository root for full license text.

using Sylphie.Input;

namespace Prototype.Input;

/// <summary>Names what triggers each action, to show it to the player.</summary>
/// <param name="player">Input of the player.</param>
/// <param name="getLabel">Names a key or a button, such as <c>SdlWindow.GetLabel</c>.</param>
public sealed class ActionLabels(PlayerInput player, Func<ButtonBinding, string> getLabel) {
  /// <summary>Shown when there is nothing to name.</summary>
  public const string NONE = "-";

  private readonly static ButtonBinding[] _buttons = [
    .. Enum.GetValues<Key>().Select(key => (ButtonBinding)key),
    .. Enum.GetValues<PointerButton>().Select(button => (ButtonBinding)button),
    .. Enum.GetValues<GamepadButton>().Select(button => (ButtonBinding)button)
  ];

  /// <summary>Returns what triggers an action in the device that the player used last.</summary>
  public string GetCurrent(InputAction action)
    => Get(action, player.Device);

  /// <summary>Returns everything that triggers an action in a device.</summary>
  public string Get(InputAction action, InputDevice device) {
    if (action is ButtonAction button) {
      return Join(player.Bindings.Get(button).Where(binding => binding.Device == device));
    }

    // Axes and sticks do not tell what they are made of, and this showcase does not change them.
    if (device == InputDevice.Gamepad) { return action == PieceActions.Move ? "Left stick" : "Right stick"; }

    return action == PieceActions.Move
      ? Join([Key.W, Key.A, Key.S, Key.D])
      : $"Wheel, {Join([Key.PageDown, Key.PageUp])}";
  }

  /// <summary>Returns every key and button that is down, of any device.</summary>
  public string GetPressed()
    => Join(_buttons.Where(IsDown));

  private bool IsDown(ButtonBinding button)
    => button.Key is { } key ? player.State.IsDown(key)
      : button.PointerButton is { } pointer ? player.State.IsDown(pointer)
      : button.GamepadButton is { } gamepad && player.State.IsDown(gamepad);

  private string Join(IEnumerable<ButtonBinding> bindings)
    => string.Join(", ", bindings.Select(getLabel).Distinct(StringComparer.Ordinal)) is { Length: > 0 } text
      ? text
      : NONE;
}
