// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Sylphie.Input;
using Sylphie.UI;

namespace Prototype.Interface;

/// <summary>Plays the role of the player in a capture, which must not depend on who is at the keyboard.</summary>
public static class Simulation {
  /// <summary>Frames until everything stopped moving.</summary>
  public const int FRAMES = 120;

  private const int INTERVAL = 8;
  private const int TYPING = INTERVAL * 2 - 1;

  /// <summary>Changes the devices for a frame. Each step is a button that goes down and up.</summary>
  /// <param name="state">State of the devices, in a new frame.</param>
  /// <param name="page">Page that is open.</param>
  /// <param name="device">Device to pretend to use.</param>
  /// <param name="frame">Number of the frame, from zero.</param>
  public static void Play(InputState state, Page page, InputDevice device, int frame) {
    ArgumentNullException.ThrowIfNull(state);
    if (device == InputDevice.Gamepad) { state.SetGamepad(true, GamepadFamily.Xbox); }

    if (page == Page.Text &&
        device == InputDevice.KeyboardAndMouse &&
        frame == TYPING) { state.AddText("Written with the keyboard"); }

    var steps = GetSteps(page);
    var (index, moment) = Math.DivRem(frame - INTERVAL, INTERVAL);
    // The interface only listens after its screen opens, in the first frame.
    if (frame < INTERVAL ||
        index >= steps.Length) { return; }

    foreach (var button in steps[index].Defaults.Where(button => button.Device == device).Take(1))
      if (moment == 0) { Set(state, button, true); }
      else if (moment == INTERVAL / 2) { Set(state, button, false); }
  }

  private static ButtonAction[] GetSteps(Page page)
    => page switch {
      Page.Buttons => [
        InterfaceActions.Right, InterfaceActions.Up, InterfaceActions.Confirm, InterfaceActions.Down,
        InterfaceActions.Right, InterfaceActions.Confirm, InterfaceActions.Right
      ],
      Page.Values => [
        InterfaceActions.Right, InterfaceActions.Up, InterfaceActions.Up, InterfaceActions.Up, InterfaceActions.Right,
        InterfaceActions.Down, InterfaceActions.Right, InterfaceActions.Down, InterfaceActions.Confirm,
        InterfaceActions.Right
      ],
      Page.Settings => [
        InterfaceActions.Right, InterfaceActions.Right, InterfaceActions.Up, InterfaceActions.Right,
        InterfaceActions.Up, InterfaceActions.Confirm, InterfaceActions.Up, InterfaceActions.Up, InterfaceActions.Left
      ],
      Page.Layout => [InterfaceActions.Right, InterfaceActions.Down, InterfaceActions.Down],
      Page.Text => [InterfaceActions.Right, InterfaceActions.Confirm],
      Page.Surfaces =>
        [InterfaceActions.Right, InterfaceActions.Right, InterfaceActions.Confirm, InterfaceActions.Right],
      Page.Drag => [
        InterfaceActions.Right, InterfaceActions.Up, InterfaceActions.Grab, InterfaceActions.Down,
        InterfaceActions.Right, InterfaceActions.Right
      ],
      Page.Hud => [
        InterfaceActions.Right, InterfaceActions.Confirm, InterfaceActions.Confirm, InterfaceActions.Confirm,
        InterfaceActions.Confirm, InterfaceActions.Confirm, InterfaceActions.Confirm, InterfaceActions.Right,
        InterfaceActions.Confirm, InterfaceActions.Right, InterfaceActions.Confirm
      ],
      var _ => throw new ArgumentOutOfRangeException(nameof(page))
    };

  private static void Set(InputState state, ButtonBinding button, bool isDown) {
    if (button.Key is { } key) { state.SetKey(key, isDown); }
    else if (button.GamepadButton is { } gamepad) { state.SetButton(gamepad, isDown); }
  }
}
