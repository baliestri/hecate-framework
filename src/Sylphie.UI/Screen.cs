// Copyright (c) Bruno Sales <me@baliestri.dev>. All rights reserved.
// See the LICENSE file in the repository root for full license text.

using System.Drawing;
using System.Numerics;
using Sylphie.UI.Elements;

namespace Sylphie.UI;

/// <summary>Elements that fill the window. The function that composes them runs once, when the screen opens.</summary>
/// <param name="compose">Creates the elements.</param>
public sealed class Screen(Func<Element> compose) {
  private readonly List<Slot> _eachFrame = [];
  private readonly List<Slot> _scheduled = [];
  private readonly List<Slot> _work = [];
  private Atlas? _atlas;
  private Func<Element> _compose = compose;
  private float _drawnScale;
  private Element? _root;

  internal Atlas Atlas => _atlas!;

  internal float Scale => Atlas.Scale;

  internal Vector2 Size { get; private set; }

  /// <summary>Composes the elements and reads their bindings.</summary>
  /// <param name="atlas">Fonts and images of the elements.</param>
  /// <exception cref="InvalidOperationException">
  ///   The screen is already open, an element is in two places, or a OneWay binding read no signal.
  /// </exception>
  public void Open(Atlas atlas) {
    ArgumentNullException.ThrowIfNull(atlas);
    if (_root is not null) { throw new InvalidOperationException("The screen is already open."); }

    _atlas = atlas;
    _root = Create(_compose);
  }

  /// <summary>Removes the elements, which stop following the state. The screen can open again.</summary>
  public void Close() {
    _root?.Detach();
    _root = null;
    _scheduled.Clear();
    _eachFrame.Clear();
  }

  /// <summary>Composes the elements again, forgetting the state of the previous ones.</summary>
  public void Rebuild()
    => Rebuild(_compose);

  /// <summary>Changes the elements for the ones of another function. After an error, the previous ones stay.</summary>
  public void Rebuild(Func<Element> compose) {
    ArgumentNullException.ThrowIfNull(compose);
    var previous = GetRoot();
    _root = Create(compose);
    _compose = compose;
    previous.Detach();
  }

  /// <summary>Applies what changed since the last call and places the elements. Call after the update of the atlas.</summary>
  /// <param name="size">Size of the window, in pixels.</param>
  public void Update(Vector2 size) {
    var root = GetRoot();
    Refresh();
    if (size.X <= 0 ||
        size.Y <= 0) { return; }

    if (size != Size ||
        !_drawnScale.Equals(Atlas.DrawnScale)) {
      root.InvalidateTree();
      (Size, _drawnScale) = (size, Atlas.DrawnScale);
    }

    root.Measure(size.X);
    root.Arrange(new RectangleF(0, 0, size.X, size.Y));
  }

  /// <summary>Draws the elements over what the canvas already has.</summary>
  public void Draw(Canvas canvas) {
    ArgumentNullException.ThrowIfNull(canvas);
    GetRoot().Draw(canvas);
  }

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
