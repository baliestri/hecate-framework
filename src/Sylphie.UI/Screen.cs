// Copyright (c) Bruno Sales <me@baliestri.dev>. All rights reserved.
// See the LICENSE file in the repository root for full license text.

using System.Drawing;
using System.Numerics;
using Sylphie.UI.Elements;

namespace Sylphie.UI;

/// <summary>
///   Elements that fill the window, shown by a <see cref="ScreenStack" />. The function that composes them runs once,
///   when the screen opens.
/// </summary>
/// <param name="compose">Creates the elements.</param>
public sealed class Screen(Func<Element> compose) {
  private readonly List<Slot> _eachFrame = [];
  private readonly List<Slot> _scheduled = [];
  private readonly List<Slot> _work = [];
  private Atlas? _atlas;
  private Func<Element> _compose = compose;
  private float _drawnScale;
  private Element? _root;

  /// <summary>Whether the screens below receive nothing from the player while this one is open.</summary>
  public bool IsModal { get; init; }

  /// <summary>
  ///   What Esc and the button at the right of the controller do while the screen has the focus. Without an action,
  ///   they close a modal screen, and in the others they give the focus back.
  /// </summary>
  public Action? OnBack { get; init; }

  /// <summary>Whether the screen is in a stack.</summary>
  public bool IsOpen => _root is not null;

  internal Atlas Atlas => _atlas!;

  internal float Scale => Atlas.Scale;

  internal Vector2 Size { get; private set; }

  internal ScreenFocus Focus { get; } = new();

  /// <summary>
  ///   Composes the elements again, forgetting the state of the previous ones. The focus stays in the same position.
  /// </summary>
  public void Rebuild()
    => Rebuild(_compose);

  /// <summary>Changes the elements for the ones of another function. After an error, the previous ones stay.</summary>
  /// <exception cref="InvalidOperationException">
  ///   The screen is not open, an element is in two places, or a OneWay binding read no signal.
  /// </exception>
  public void Rebuild(Func<Element> compose) {
    ArgumentNullException.ThrowIfNull(compose);
    var previous = GetRoot();
    _root = Create(compose);
    _compose = compose;
    previous.Detach();
    Focus.KeepPosition();
  }

  /// <summary>Composes the elements and reads their bindings.</summary>
  internal void Open(Atlas atlas) {
    if (_root is not null) { throw new InvalidOperationException("The screen is already open."); }

    _atlas = atlas;
    _root = Create(_compose);
  }

  /// <summary>Removes the elements, which stop following the state. The screen can open again.</summary>
  internal void Close() {
    _root?.Detach();
    _root = null;
    Focus.Clear();
    _scheduled.Clear();
    _eachFrame.Clear();
  }

  /// <summary>Applies what changed since the last call and places the elements.</summary>
  internal void Update(Vector2 size) {
    Refresh();
    Place(size);
  }

  /// <summary>Calculates again the sizes and places that are no longer valid.</summary>
  internal void Place(Vector2 size) {
    if (size.X <= 0 ||
        size.Y <= 0) { return; }

    var root = GetRoot();
    if (size != Size ||
        !_drawnScale.Equals(Atlas.DrawnScale)) {
      root.InvalidateTree();
      (Size, _drawnScale) = (size, Atlas.DrawnScale);
    }

    root.Measure(size.X);
    root.Arrange(new RectangleF(0, 0, size.X, size.Y));
  }

  /// <summary>Leaves a control that is gone. Call after <see cref="Update" />, while the screen is in focus.</summary>
  internal void UpdateFocus()
    => Focus.Update(GetRoot());

  internal void Draw(Canvas canvas)
    => GetRoot().Draw(canvas);

  /// <summary>Returns what is drawn at a point of the window, or null.</summary>
  internal Element? Find(Vector2 point)
    => GetRoot().Find(point);

  /// <summary>Reads a binding again in the next update.</summary>
  internal void Schedule(Slot slot)
    => _scheduled.Add(slot);

  internal void AddEachFrame(Slot slot)
    => _eachFrame.Add(slot);

  private Element GetRoot()
    => _root ?? throw new InvalidOperationException("The screen is not open.");

  private Element Create(Func<Element> compose) {
    var root = new StackElement([compose()]);
    try { root.Attach(this, null); }
    catch {
      root.Detach();
      throw;
    }

    return root;
  }

  private void Refresh() {
    _eachFrame.RemoveAll(static slot => !slot.IsOpen);
    _work.Clear();
    _work.AddRange(_eachFrame);
    _work.AddRange(_scheduled);
    _scheduled.Clear();
    // Outer elements first: they may remove inner ones, whose bindings would read state that no longer exists.
    _work.Sort(static (first, second) => first.Depth.CompareTo(second.Depth));
    var done = 0;
    try {
      while (done < _work.Count) {
        var slot = _work[done++];
        if (slot.IsOpen) { slot.Refresh(); }
      }
    }
    finally {
      // After an error, the others are read in the next update.
      for (; done < _work.Count; done++)
        if (!_work[done].IsEachFrame) { _scheduled.Add(_work[done]); }
    }
  }
}
