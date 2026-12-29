// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Sylphie.UI;

/// <summary>Moves the elements of every screen of a player.</summary>
internal sealed class MotionClock {
  private readonly List<Element> _leaving = [];
  private readonly List<Element> _moving = [];

  /// <summary>Whether things move, instead of going at once to where they end.</summary>
  internal bool IsAnimated { get; set; } = true;

  internal void Move(Element element) {
    if (!_moving.Contains(element)) { _moving.Add(element); }
  }

  /// <summary>Waits for the removal of an element that is only drawn.</summary>
  internal void Leave(Element element)
    => _leaving.Add(element);

  internal void Forget(Element element) {
    _moving.Remove(element);
    _leaving.Remove(element);
  }

  internal void Advance(float seconds) {
    if (!IsAnimated) { seconds = float.PositiveInfinity; }

    for (var index = _moving.Count - 1; index >= 0; index--)
      if (!_moving[index].Advance(seconds)) { _moving.RemoveAt(index); }

    foreach (var element in _leaving) element.LeavingSeconds -= seconds;

    RemoveGone();
  }

  /// <summary>Removes at once everything that is leaving.</summary>
  internal void DropLeaving() {
    foreach (var element in _leaving) element.LeavingSeconds = 0;

    RemoveGone();
  }

  /// <summary>Removing an element also takes from the list the ones inside it, so the search starts again.</summary>
  private void RemoveGone() {
    while (_leaving.Find(static element => element.LeavingSeconds <= 0) is { } element) element.Remove();
  }
}
