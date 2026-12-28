// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Drawing;
using Sylphie.UI.Elements;

namespace Sylphie.UI;

/// <summary>Remembers which control of a screen has the focus.</summary>
internal sealed class ScreenFocus {
  private readonly List<Element> _controls = [];
  private RectangleF _area;
  private int? _index;
  private bool _isHidden;
  private int _position;

  /// <summary>Control that receives the commands, or null if the screen has none.</summary>
  internal Element? Current { get; private set; }

  /// <summary>Whether the player can go to another control.</summary>
  internal bool HasOthers => _controls.Count > 1;

  /// <summary>Whether the player can take a value from some control.</summary>
  internal bool HasSources => _controls.Exists(static control => DragView.FindSource(control) is not null);

  internal void Set(Element control)
    => (Current, _area) = (control, control.Area);

  /// <summary>Goes to the next control in a direction, if there is one.</summary>
  internal void Move(Direction direction) {
    if (Current is not null &&
        FocusFinder.FindNext(_controls, Current, direction) is { } next) {
      Set(next);
      _isHidden = true;
    }
  }

  /// <summary>Goes to the control with the same position in the next elements of the screen.</summary>
  internal void KeepPosition()
    => (Current, _index) = (null, Current is null ? null : _position);

  /// <summary>Forgets the control, so that the screen chooses the first one again.</summary>
  internal void Clear() {
    (Current, _index, _area) = (null, null, RectangleF.Empty);
    _controls.Clear();
  }

  /// <summary>Leaves a control that is gone or disabled. Call after placing the elements.</summary>
  internal void Update(Element root) {
    _controls.Clear();
    root.CollectControls(_controls);
    if (Current is null ||
        !_controls.Contains(Current)) { (Current, _isHidden) = (Choose(), true); }

    _index = null;
    if (Current is null) { return; }

    _area = Current.Area;
    _position = _controls.IndexOf(Current);
    if (_isHidden) { Reveal(Current); }

    _isHidden = false;
  }

  /// <summary>Moves the scrolls around a control so that it appears.</summary>
  private void Reveal(Element control) {
    var area = control.Area;
    var scroll = ScrollElement.FindAround(control);
    while (scroll is not null) {
      area = scroll.Reveal(area, _controls.Find(IsInside) == control, _controls.FindLast(IsInside) == control);
      scroll = ScrollElement.FindAround(scroll.Parent);
    }

    bool IsInside(Element other) {
      for (var element = other; element is not null; element = element.Parent)
        if (element == scroll) { return true; }

      return false;
    }
  }

  private Element? Choose() {
    if (_index is { } index &&
        index < _controls.Count) { return _controls[index]; }

    if (_index is null &&
        !_area.IsEmpty) { return FocusFinder.FindNearest(_controls, _area); }

    foreach (var control in _controls)
      if (control.IsInitialFocus) { return control; }

    return _controls.Count > 0 ? _controls[0] : null;
  }
}
