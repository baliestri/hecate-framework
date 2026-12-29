// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Sylphie.UI.Elements;

namespace Sylphie.UI;

/// <summary>Shows the tooltip of the element that the player looks at, one at a time.</summary>
internal sealed class TooltipView(Atlas atlas, MotionClock clock, Func<PromptState> getPrompts) {
  /// <summary>How long the player has to stay at an element.</summary>
  private const float WAIT = 0.4f;

  /// <summary>How long after a tooltip the next one still appears at once.</summary>
  private const float MEMORY = 0.3f;

  private readonly List<Element> _leaving = [];
  private bool _isDismissed;
  private Element? _owner;
  private Screen? _screen;
  private float _sinceShown = float.PositiveInfinity;
  private float _waited;

  /// <summary>Handles a frame, after the elements were placed.</summary>
  /// <param name="element">What the player looks at, or null.</param>
  /// <param name="isDismissed">Whether the player did something else, such as pressing it.</param>
  /// <param name="size">Size of the window, in pixels.</param>
  /// <param name="seconds">Time since the previous call.</param>
  internal void Update(Element? element, bool isDismissed, Vector2 size, float seconds) {
    _leaving.RemoveAll(static root => !root.IsLeaving);
    (_waited, _sinceShown) = (_waited + seconds, _sinceShown + seconds);
    var owner = FindOwner(element);
    if (owner != _owner) {
      Hide();
      (_owner, _waited, _isDismissed) = (owner, 0, false);
    }

    if (isDismissed) {
      Hide();
      // Only going to another element brings tooltips back, and it has to wait again.
      (_isDismissed, _sinceShown) = (true, float.PositiveInfinity);
    }

    if (_owner is { TooltipContent: { } compose } &&
        !_isDismissed &&
        (_waited >= WAIT || _sinceShown <= MEMORY)) {
      _sinceShown = 0;
      _screen ??= Open(_owner, compose);
    }

    _screen?.Update(size);
  }

  internal void Draw(Canvas canvas) {
    foreach (var root in _leaving) root.Draw(canvas);

    _screen?.Draw(canvas);
  }

  private static Element? FindOwner(Element? element) {
    while (element is { TooltipContent: null }) element = element.Parent;

    return element is { Screen: not null, IsLeaving: false } ? element : null;
  }

  private Screen Open(Element owner, Func<Element> compose) {
    var screen = new Screen(() => new TooltipElement(owner, compose()));
    screen.Open(atlas, clock, getPrompts());
    return screen;
  }

  private void Hide() {
    if (_screen?.Close() is { } root) { _leaving.Add(root); }

    _screen = null;
  }
}
