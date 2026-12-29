// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Sylphie.UI.Elements;

namespace Sylphie.UI;

/// <summary>Follows a player while they change the value of a control, one at a time, until they finish.</summary>
/// <param name="actions">Receives what the control does after a change.</param>
internal sealed class ValueHold(List<Action> actions) {
  private bool _hasChanged;
  private bool _isSteering;

  /// <summary>Control that is changing, or null.</summary>
  internal ValueElement? Control { get; private set; }

  /// <summary>Whether the button of the pointer is down on the control, wherever the pointer went.</summary>
  internal bool FollowsPointer { get; private set; }

  /// <summary>Whether the directions belong to the control until the player confirms or goes back.</summary>
  internal bool IsEditing { get; private set; }

  /// <summary>Starts to follow the pointer.</summary>
  internal void Press(ValueElement control, Vector2 point) {
    Start(control);
    FollowsPointer = true;
    _hasChanged = control.Press(point);
  }

  /// <summary>Goes on while the pointer is down.</summary>
  internal void Follow(Vector2 point, float seconds)
    => _hasChanged |= Control!.Follow(point, seconds);

  /// <summary>Starts an edit, or finishes the one that there is.</summary>
  internal void Confirm(ValueElement control) {
    if (IsEditing) { End(); }
    else if (control.Navigation == ValueNavigation.OnConfirm) {
      Start(control);
      IsEditing = true;
    }
  }

  /// <summary>Gives a direction to the control that has the focus.</summary>
  /// <param name="control">Control that has the focus.</param>
  /// <param name="direction">Where the player goes.</param>
  /// <param name="isRepeated">Whether the direction was already down.</param>
  /// <returns>False when the direction moves the focus.</returns>
  internal bool TrySteer(ValueElement control, Direction direction, bool isRepeated) {
    if (!IsEditing &&
        control.Navigation == ValueNavigation.OnConfirm) { return false; }

    if (direction is not (Direction.Left or Direction.Right)) { return IsEditing; }

    // What was down before, such as to bring the focus here, was not meant for the value.
    if (isRepeated && !_isSteering) { return true; }

    if (Control != control) { Start(control); }

    _isSteering = true;
    _hasChanged |= control.Step(direction == Direction.Right ? 1 : -1);
    return true;
  }

  /// <summary>Follows the direction that is down now, or null.</summary>
  internal void Release(Direction? held) {
    if (held is Direction.Left or Direction.Right) { return; }

    _isSteering = false;
    if (!IsEditing &&
        !FollowsPointer) { End(); }
  }

  /// <summary>Finishes the change, whatever the reason. The control tells the game if its value is another one.</summary>
  internal void End() {
    if (_hasChanged && Control?.OnCommit is { } action) { actions.Add(action); }

    (Control, FollowsPointer, IsEditing, _hasChanged, _isSteering) = (null, false, false, false, false);
  }

  private void Start(ValueElement control) {
    End();
    Control = control;
  }
}
