// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Sylphie.Input;

namespace Sylphie.UI;

/// <summary>Reads where the player wants to take the focus.</summary>
internal sealed class DirectionReader {
  /// <summary>How far a stick goes before it moves the focus.</summary>
  private const float STICK_LIMIT = 0.5f;

  private readonly Repeater<Direction> _repeater = new();
  private bool _awaitsStick = true;

  /// <summary>Direction that is down, or null.</summary>
  internal Direction? Held => _repeater.Held;

  /// <summary>Whether the last direction was already down.</summary>
  internal bool IsRepeating => _repeater.IsRepeating;

  /// <summary>Ignores the stick until the player lets go of it, because it was doing something else.</summary>
  internal void AwaitStick()
    => _awaitsStick = true;

  /// <summary>Returns where to go in this frame, or null.</summary>
  /// <param name="player">Input of the player.</param>
  /// <param name="seconds">Time since the previous call.</param>
  /// <param name="isWriting">Whether the left and right arrows belong to a text.</param>
  internal Direction? Read(PlayerInput player, float seconds, bool isWriting) {
    var (pressed, held) = (GetPressed(player), GetHeld(player));
    if (isWriting &&
        player.Device == InputDevice.KeyboardAndMouse) {
      // These keys move the caret.
      if (pressed is Direction.Left or Direction.Right) { pressed = null; }

      if (held is Direction.Left or Direction.Right) { held = null; }
    }

    return _repeater.Update(pressed, held, seconds);
  }

  private static Direction? GetPressed(PlayerInput player)
    => player.WasPressed(InterfaceActions.Up) ? Direction.Up
      : player.WasPressed(InterfaceActions.Down) ? Direction.Down
      : player.WasPressed(InterfaceActions.Left) ? Direction.Left
      : player.WasPressed(InterfaceActions.Right) ? Direction.Right : null;

  private Direction? GetHeld(PlayerInput player) {
    if (player.IsDown(InterfaceActions.Up)) { return Direction.Up; }

    if (player.IsDown(InterfaceActions.Down)) { return Direction.Down; }

    if (player.IsDown(InterfaceActions.Left)) { return Direction.Left; }

    if (player.IsDown(InterfaceActions.Right)) { return Direction.Right; }

    var stick = player.Read(InterfaceActions.Move);
    // Who was walking when the screen opened has to let go first. The action only responds in the next frame.
    _awaitsStick &= player.State.LeftStick.Length() >= STICK_LIMIT;
    return _awaitsStick || stick.Length() < STICK_LIMIT ? null
      : MathF.Abs(stick.X) > MathF.Abs(stick.Y) ? stick.X > 0 ? Direction.Right : Direction.Left
      : stick.Y > 0 ? Direction.Up : Direction.Down;
  }
}
