// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Sylphie.UI.Elements;

namespace Sylphie.UI;

/// <summary>Shows what the player is dragging, one thing at a time, and finds where it may be dropped.</summary>
internal sealed class DragView(Atlas atlas, MotionClock clock, Func<PromptState> getPrompts) {
  private readonly List<Element> _leaving = [];
  private Vector2 _point;
  private Screen? _screen;

  /// <summary>What the player is dragging, or null.</summary>
  internal object? Value { get; private set; }

  /// <summary>Whether the value goes with the focus, instead of the pointer.</summary>
  internal bool FollowsFocus { get; private set; }

  /// <summary>Element that gave the value.</summary>
  internal Element? Source { get; private set; }

  /// <summary>Element that receives the value if the player drops it now, or null.</summary>
  internal Element? Target { get; private set; }

  /// <summary>Returns the closest element that can be dragged, from one to the ones around it, or null.</summary>
  internal static Element? FindSource(Element? element) {
    while (element is { DragSource: null }) element = element.Parent;

    return element is { IsEnabled: true } ? element : null;
  }

  /// <summary>Takes the value of an element, and returns false when it has none.</summary>
  internal bool TryStart(Element source, bool followsFocus) {
    Cancel();
    if (source.DragSource!.Read() is not { } value) { return false; }

    (Value, Source, FollowsFocus) = (value, source, followsFocus);
    _screen = Open(source.DragSource, value);
    return true;
  }

  /// <summary>Looks for who accepts the value, from an element to the ones around it.</summary>
  internal void Aim(Element? element) {
    while (element is not null &&
           !(element is { IsEnabled: true, DropTarget: { } target } && target.Accepts(Value!)))
      element = element.Parent;

    Target = element;
  }

  /// <summary>Lets go of the value without giving it to anyone.</summary>
  internal void Cancel() {
    if (_screen?.Close() is { } root) { _leaving.Add(root); }

    (Value, Source, Target, _screen) = (null, null, null, null);
  }

  /// <summary>Shows the value at a point of the window.</summary>
  internal void Update(Vector2 point, Vector2 size) {
    _leaving.RemoveAll(static root => !root.IsLeaving);
    _point = point;
    _screen?.Update(size);
  }

  internal void Draw(Canvas canvas) {
    foreach (var root in _leaving) root.Draw(canvas);

    _screen?.Draw(canvas);
  }

  private Screen Open(DragSource source, object value) {
    var screen = new Screen(() => new DragElement(() => _point, source.Compose(value)));
    screen.Open(atlas, clock, getPrompts());
    return screen;
  }
}
