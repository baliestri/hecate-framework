// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Sylphie.Input;

/// <summary>Waits for the player to choose a button for an action.</summary>
internal sealed class BindingCapture(ButtonAction action) {
  private readonly HashSet<ButtonBinding> _modifiers = [];

  internal ButtonAction Action { get; } = action;
  internal bool IsFinished { get; private set; }

  /// <summary>Returns what the player chose in this frame. Finishing without a choice is a cancellation.</summary>
  internal ButtonBinding? Update(InputState state) {
    var pressed = state.GetPressed().ToArray();
    if (pressed.Contains(Key.Escape) ||
        pressed.Contains(GamepadButton.Start)) { return Finish(null); }

    foreach (var button in pressed) {
      if (button.Device == InputDevice.Gamepad) { return Finish(button); }

      if (!IsModifier(button)) { return Finish(button with { Modifiers = state.Modifiers }); }

      _modifiers.Add(button);
    }

    foreach (var modifier in _modifiers)
      if (!state.IsDown(modifier)) { return Finish(modifier); }

    return null;
  }

  private ButtonBinding? Finish(ButtonBinding? binding) {
    IsFinished = true;
    return binding;
  }

  private static bool IsModifier(ButtonBinding button)
    => button.Key is Key.LeftControl or Key.RightControl or Key.LeftShift or Key.RightShift or Key.LeftAlt;
}
