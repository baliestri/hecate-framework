// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Sylphie.Input;

namespace Prototype.Input;

/// <summary>Plays the role of the window in a capture, which must not depend on who is at the keyboard.</summary>
public static class Simulation {
  /// <summary>Holds what makes the piece jump while it runs to the top right. Call once, in the first frame.</summary>
  public static void Press(InputState state, SimulatedDevice device) {
    ArgumentNullException.ThrowIfNull(state);
    state.MovePointer(new Vector2(0.5f, 0.25f), Vector2.One);
    if (device == SimulatedDevice.Keyboard) {
      state.SetKey(Key.W, true);
      state.SetKey(Key.D, true);
      state.SetKey(Key.LeftShift, true);
      state.SetKey(Key.Space, true);
      return;
    }

    state.SetGamepad(true);
    state.SetButton(GamepadButton.South, true);
    state.SetAxis(GamepadAxis.LeftX, 0.8f);
    state.SetAxis(GamepadAxis.LeftY, 0.5f);
    state.SetAxis(GamepadAxis.RightTrigger, 0.7f);
  }

  /// <summary>Presses what opens a screen. The piece is always there.</summary>
  public static void Open(InputState state, SimulatedDevice device, CaptureView view) {
    ArgumentNullException.ThrowIfNull(state);
    if (view == CaptureView.Piece) { return; }

    var isList = view == CaptureView.Bindings;
    if (device == SimulatedDevice.Keyboard) { state.SetKey(isList ? Key.F1 : Key.F2, true); }
    else { state.SetButton(isList ? GamepadButton.Start : GamepadButton.RightStick, true); }
  }
}
