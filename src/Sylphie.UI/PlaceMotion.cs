// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;

namespace Sylphie.UI;

/// <summary>Follows an element that slides when its place inside another one changes.</summary>
internal sealed class PlaceMotion {
  /// <summary>Smaller changes, in pixels, only come from the calculations.</summary>
  private const float TOLERANCE = 0.5f;

  private float _elapsed;
  private bool _isMoving;
  private Vector2 _place;
  private Vector2 _start;

  /// <summary>How to go to the new place, or null to go at once.</summary>
  internal Motion? Motion { get; set; }

  /// <summary>Distance, in whole pixels, from where the element is drawn to its place.</summary>
  internal Vector2 Shift
    => _isMoving && Motion is not null ? Vector2.Round(_start * (1 - Motion.GetProgress(_elapsed))) : Vector2.Zero;

  /// <summary>Goes at once to a place.</summary>
  internal void Set(Vector2 place)
    => (_place, _isMoving) = (place, false);

  /// <summary>Starts to slide from what is on the screen, and returns whether the place is another one.</summary>
  internal bool Go(Vector2 place) {
    if (Vector2.Distance(place, _place) < TOLERANCE) { return false; }

    (_start, _place, _elapsed, _isMoving) = (Shift + _place - place, place, 0, Motion is not null);
    return _isMoving;
  }

  /// <summary>Goes to the end.</summary>
  internal void Stop()
    => _isMoving = false;

  /// <summary>Returns whether there is still something to move.</summary>
  internal bool Advance(float seconds) {
    _elapsed += seconds;
    _isMoving = _isMoving && _elapsed < Motion?.Seconds;
    return _isMoving;
  }
}
