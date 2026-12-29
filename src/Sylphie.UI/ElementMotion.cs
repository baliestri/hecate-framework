// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Sylphie.UI;

/// <summary>Follows an element while it enters or leaves.</summary>
internal sealed class ElementMotion(Transition transition) {
  private float _elapsed;
  private bool _isLeaving;
  private bool _isMoving;
  private float _start;

  internal Transition Transition => transition;

  /// <summary>From 0, out of the screen, to 1, in the normal place. It may pass a little of 1.</summary>
  internal float Presence { get; private set; } = 1;

  internal void Enter()
    => (_elapsed, _isLeaving, _isMoving, Presence) = (0, false, true, 0);

  /// <summary>Starts to leave from where the element is.</summary>
  internal void Leave()
    => (_elapsed, _isLeaving, _isMoving, _start) = (0, true, true, Presence);

  /// <summary>Shows the element in its normal place.</summary>
  internal void Stop()
    => (_isMoving, Presence) = (false, 1);

  /// <summary>Returns whether there is still something to move.</summary>
  internal bool Advance(float seconds) {
    if (!_isMoving) { return false; }

    _elapsed += seconds;
    var motion = _isLeaving ? transition.Leave : transition.Motion;
    var progress = motion.GetProgress(_elapsed);
    Presence = _isLeaving ? _start * (1 - progress) : progress;
    _isMoving = _elapsed < motion.Seconds;
    return _isMoving;
  }
}
