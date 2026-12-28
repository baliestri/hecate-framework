// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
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
  private bool _isRebuilding;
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

  /// <summary>What the commands on the screen depend on.</summary>
  internal PromptState Prompts { get; private set; } = new();

  internal MotionClock Clock { get; private set; } = new() { IsAnimated = false };

  /// <summary>Whether what enters and leaves now moves.</summary>
  internal bool IsAnimated => Clock.IsAnimated && !_isRebuilding;

  /// <summary>Whether the elements are being placed in a window with another size.</summary>
  internal bool IsResizing { get; private set; }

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
    _isRebuilding = true;
    try { _root = Create(compose); }
    finally { _isRebuilding = false; }

    _compose = compose;
    previous.Detach();
    Focus.KeepPosition();
  }

  /// <summary>Composes the elements and reads their bindings.</summary>
  /// <param name="atlas">Fonts and images.</param>
  /// <param name="clock">Moves what enters and leaves. Without it, nothing moves.</param>
  /// <param name="prompts">How to show the commands of the player. Without it, the screen cannot show them.</param>
  internal void Open(Atlas atlas, MotionClock? clock = null, PromptState? prompts = null) {
    if (_root is not null) { throw new InvalidOperationException("The screen is already open."); }

    _atlas = atlas;
    if (clock is not null) { Clock = clock; }

    if (prompts is not null) { Prompts = prompts; }

    _root = Create(_compose);
  }

  /// <summary>Removes the elements, which stop following the state. The screen can open again.</summary>
  /// <returns>Elements to draw until they leave, or null.</returns>
  internal Element? Close() {
    var root = _root;
    _root = null;
    Focus.Clear();
    _scheduled.Clear();
    _eachFrame.Clear();
    if (root is null ||
        root.TryLeave()) { return root; }

    root.Detach();
    return null;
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
    IsResizing = size != Size || !_drawnScale.Equals(Atlas.DrawnScale);
    if (IsResizing) {
      root.InvalidateTree();
      (Size, _drawnScale) = (size, Atlas.DrawnScale);
    }

    root.Measure(size.X);
    root.Arrange(new RectangleF(0, 0, size.X, size.Y));
    IsResizing = false;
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
