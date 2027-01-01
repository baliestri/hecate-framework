// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Drawing;
using System.Numerics;
using Sylphie.Input;
using Sylphie.UI.Elements;

namespace Sylphie.UI;

/// <summary>Part of a screen, made by <see cref="Compose" />. It has one place on one screen.</summary>
/// <remarks>Its methods only work before the screen opens. After that, bindings make the changes.</remarks>
public abstract class Element {
  private readonly Dictionary<ElementStates, Style> _resolved = [];
  private readonly List<Shortcut> _shortcuts = [];
  private readonly List<Slot> _slots = [];
  private Alignment? _alignment;
  private Corners? _clip;
  private bool _ignoresPointer;
  private bool _isArranged;
  private bool _isEnabled = true;
  private bool _isMeasured;
  private bool _isPlaced;
  private float? _maximumWidth;
  private float _measuredWidth;
  private ElementMotion? _motion;
  private RectangleF _place;
  private PlaceMotion? _placeMotion;
  private Style _style = UI.Style.Empty;
  private StyleMotion? _styleMotion;
  private Slot? _styleSlot;

  private protected Element() { }

  internal int Depth { get; private set; }

  /// <summary>Size wanted by the element, in pixels of the window.</summary>
  internal Vector2 DesiredSize { get; private set; }

  /// <summary>Place on the window, in whole pixels.</summary>
  internal RectangleF Area { get; private set; }

  internal float GrowWeight { get; private set; }

  /// <summary>Whether the element and the ones outside it respond to the player.</summary>
  internal bool IsEnabled { get; private set; } = true;

  /// <summary>Whether the player can press or edit this element.</summary>
  internal virtual bool IsControl => false;

  /// <summary>Whether the screen starts here.</summary>
  internal bool IsInitialFocus { get; private set; }

  /// <summary>Composes what explains the element, or null.</summary>
  internal Func<Element>? TooltipContent { get; private set; }

  /// <summary>What the player takes by dragging the element, or null.</summary>
  internal DragSource? DragSource { get; private set; }

  /// <summary>What the player may drop on the element, or null.</summary>
  internal DropTarget? DropTarget { get; private set; }

  /// <summary>Control that receives the focus when the player presses this one.</summary>
  internal virtual Element FocusTarget => this;

  /// <summary>What a click does.</summary>
  internal virtual Action? Action => null;

  /// <summary>Whether the element is only drawn, until its transitions end.</summary>
  internal bool IsLeaving { get; private set; }

  /// <summary>Whether the element has nothing to show now, so it has no place among the others.</summary>
  internal virtual bool IsAbsent => false;

  /// <summary>Time until the removal of the element that is leaving.</summary>
  internal float LeavingSeconds { get; set; }

  internal Element? Parent { get; private set; }

  internal Screen? Screen { get; private set; }

  /// <summary>Whether the player already saw this element.</summary>
  private protected bool IsDrawn { get; private set; }

  private protected Style CurrentStyle { get; private set; } = UI.Style.Empty;

  private protected float? FixedWidth { get; private set; }

  private protected float? FixedHeight { get; private set; }

  /// <summary>Where the content begins, which is what the places inside are compared with.</summary>
  private protected virtual Vector2 Origin => new(_place.X, _place.Y);

  /// <summary>Whether the pointer stops here, instead of reaching what is behind.</summary>
  private protected virtual bool IsSolid
    => IsControl || TooltipContent is not null || DragSource is not null || DropTarget is not null ||
       _shortcuts.Count > 0 || CurrentStyle.Background is not null;

  private protected float Scale => Screen!.Scale;

  /// <summary>How much the characters stretch while the fonts are not drawn for the new size of the window.</summary>
  private protected float Stretch => Scale / Screen!.Atlas.DrawnScale;

  /// <remarks>It is read in every frame, and HasFlag creates garbage where the runtime does not optimize it.</remarks>
  private protected bool IsFocused => (States & ElementStates.Focused) != ElementStates.None;

  private protected ElementStates States { get; private set; }

  /// <summary>Sets the look.</summary>
  public Element Style(Binding<Style> style) {
    ArgumentNullException.ThrowIfNull(style);
    VerifyEditable();
    if (_styleSlot is not null) { _slots.Remove(_styleSlot); }

    _styleSlot = AddSlot(style, SetStyle);
    return this;
  }

  /// <summary>Sets the width, whatever the content.</summary>
  public Element Width(float width) {
    ArgumentOutOfRangeException.ThrowIfNegative(width);
    VerifyEditable();
    FixedWidth = width;
    return this;
  }

  /// <summary>Sets the height, whatever the content.</summary>
  public Element Height(float height) {
    ArgumentOutOfRangeException.ThrowIfNegative(height);
    VerifyEditable();
    FixedHeight = height;
    return this;
  }

  /// <summary>Limits the width, which makes long text use more lines.</summary>
  public Element MaximumWidth(float width) {
    ArgumentOutOfRangeException.ThrowIfNegative(width);
    VerifyEditable();
    _maximumWidth = width;
    return this;
  }

  /// <summary>Takes the space that is left in a column or row. Several elements share it by their weights.</summary>
  public Element Grow(float weight = 1) {
    ArgumentOutOfRangeException.ThrowIfNegative(weight);
    VerifyEditable();
    GrowWeight = weight;
    return this;
  }

  /// <summary>Keeps the size of the content and sets where it stays. Without this, the element fills the space.</summary>
  public Element Align(Alignment alignment) {
    VerifyEditable();
    _alignment = alignment;
    return this;
  }

  /// <summary>Sets whether the player can use the controls here. The ones inside follow it.</summary>
  public Element Enabled(Binding<bool> isEnabled) {
    ArgumentNullException.ThrowIfNull(isEnabled);
    VerifyEditable();
    AddSlot(isEnabled, SetEnabled);
    return this;
  }

  /// <summary>Sets whether this is the current choice, which only changes its style.</summary>
  public Element Selected(Binding<bool> isSelected) {
    ArgumentNullException.ThrowIfNull(isSelected);
    VerifyEditable();
    VerifySelectable();
    AddSlot(isSelected, value => SetState(ElementStates.Selected, value));
    return this;
  }

  /// <summary>Makes the screen start at this control, instead of the first one.</summary>
  public Element InitialFocus() {
    VerifyEditable();
    IsInitialFocus = true;
    return this;
  }

  /// <summary>Lets the pointer reach what is behind this element and everything inside it.</summary>
  public Element IgnorePointer() {
    VerifyEditable();
    _ignoresPointer = true;
    return this;
  }

  /// <summary>
  ///   Shows something over the element after the player stays at it for a moment, with the pointer or with the focus.
  /// </summary>
  /// <param name="compose">Creates what to show, each time that it appears. The pointer passes through it.</param>
  public Element Tooltip(Func<Element> compose) {
    ArgumentNullException.ThrowIfNull(compose);
    VerifyEditable();
    TooltipContent = compose;
    return this;
  }

  /// <summary>
  ///   Runs something when the player presses a button of the game while at the element, with the pointer or with the
  ///   focus.
  /// </summary>
  /// <param name="action">Action whose map is active.</param>
  /// <param name="run">It may open and close screens.</param>
  public Element On(ButtonAction action, Action run) {
    ArgumentNullException.ThrowIfNull(action);
    ArgumentNullException.ThrowIfNull(run);
    VerifyEditable();
    _shortcuts.Add(new Shortcut(action, run));
    return this;
  }

  /// <summary>Lets the player drag a value from the element. Until the pointer moves, pressing is still a click.</summary>
  /// <param name="read">Returns the value when the player starts to drag, or null when there is nothing to take.</param>
  /// <param name="compose">Creates what follows the player, over every screen. The pointer passes through it.</param>
  public Element Drag<T>(Func<T?> read, Func<T, Element> compose) where T : class {
    ArgumentNullException.ThrowIfNull(read);
    ArgumentNullException.ThrowIfNull(compose);
    VerifyEditable();
    DragSource = new DragSource(read, value => compose((T)value));
    return this;
  }

  /// <summary>Lets the player drop values of a type on the element, which is then <see cref="Style.Targeted" />.</summary>
  /// <param name="accepts">Whether a value may be dropped here. It runs in every frame in which the player is here.</param>
  /// <param name="drop">Receives the value. It may open and close screens.</param>
  public Element Drop<T>(Predicate<T> accepts, Action<T> drop) where T : class {
    ArgumentNullException.ThrowIfNull(accepts);
    ArgumentNullException.ThrowIfNull(drop);
    VerifyEditable();
    DropTarget = new DropTarget(value => value is T item && accepts(item), value => drop((T)value));
    return this;
  }

  /// <summary>Makes the element enter and leave with movement, with everything inside it.</summary>
  public Element Transition(Transition transition) {
    ArgumentNullException.ThrowIfNull(transition);
    VerifyEditable();
    _motion = new ElementMotion(transition);
    return this;
  }

  /// <summary>Makes the element slide when its place inside the one around it changes, as in a list in a new order.</summary>
  /// <remarks>Appearing, a scroll, and a new size of the window do not count.</remarks>
  public Element Move(Motion motion) {
    ArgumentNullException.ThrowIfNull(motion);
    VerifyEditable();
    Slide(motion);
    return this;
  }

  /// <summary>
  ///   Hides what is inside the element where it passes its edges or its corners. There, the pointer does not reach it
  ///   either.
  /// </summary>
  /// <param name="radius">Radius of the corners, up to half of the smallest side.</param>
  public Element Clip(Corners radius = default) {
    VerifyEditable();
    _clip = radius;
    return this;
  }

  /// <summary>Shows the characters of a text one after another. The text takes its whole space from the start.</summary>
  /// <param name="speed">Characters per second.</param>
  /// <exception cref="InvalidOperationException">The element is not a text.</exception>
  public Element Reveal(float speed) {
    ArgumentOutOfRangeException.ThrowIfNegativeOrZero(speed);
    VerifyEditable();
    SetRevealSpeed(speed);
    return this;
  }

  internal void Attach(Screen screen, Element? parent) {
    if (Screen is not null) {
      throw new InvalidOperationException("An element can only be in one place. Compose another one.");
    }

    (Screen, Parent, Depth) = (screen, parent, parent is null ? 0 : parent.Depth + 1);
    (_isMeasured, _isArranged, States) = (false, false, ElementStates.None);
    (_isPlaced, IsDrawn) = (false, false);
    UpdateEnabled();
    foreach (var slot in _slots) slot.Open(screen);

    if (_motion is not null &&
        screen.IsAnimated) {
      _motion.Enter();
      screen.Clock.Move(this);
    }

    AttachChildren(screen);
  }

  internal void Detach() {
    Screen?.Clock.Forget(this);
    IsLeaving = false;
    _motion?.Stop();
    _styleMotion?.Stop();
    _placeMotion?.Stop();
    foreach (var slot in _slots) slot.Close();

    DetachChildren();
    (Screen, Parent) = (null, null);
  }

  /// <summary>
  ///   Stops following the state and the player, and stays on the screen until the transitions here and inside end.
  /// </summary>
  /// <returns>False when there is nothing to show, and the element has to be detached.</returns>
  internal bool TryLeave() {
    if (Screen is not { IsAnimated: true } screen) { return false; }

    LeavingSeconds = StartLeaving();
    if (LeavingSeconds <= 0) { return false; }

    screen.Clock.Leave(this);
    return true;
  }

  /// <summary>Returns how many seconds the transitions here and inside take.</summary>
  internal virtual float StartLeaving() {
    foreach (var slot in _slots) slot.Close();

    IsLeaving = true;
    if (_motion is null ||
        !_isPlaced) { return 0; }

    _motion.Leave();
    Screen!.Clock.Move(this);
    return _motion.Transition.Leave.Seconds;
  }

  /// <summary>Leaves the element outside, when there is one, after the transitions.</summary>
  internal void Remove() {
    (Parent as FragmentElement)?.Forget(this);
    Detach();
  }

  /// <summary>Returns whether there is still something to move. What was never placed waits.</summary>
  internal bool Advance(float seconds)
    => !_isPlaced && float.IsFinite(seconds) || AdvanceMotion(seconds);

  /// <summary>Calculates the wanted size inside a width, both in pixels of the window.</summary>
  internal Vector2 Measure(float width) {
    if (_isMeasured && width.Equals(_measuredWidth)) { return DesiredSize; }

    var padding = CurrentStyle.Padding;
    var outer = FixedWidth * Scale ?? MathF.Min(width, _maximumWidth * Scale ?? float.PositiveInfinity);
    var size = MeasureContent(MathF.Max(0, outer - padding.Horizontal * Scale)) +
               new Vector2(padding.Horizontal, padding.Vertical) * Scale;
    DesiredSize = new Vector2(FixedWidth * Scale ?? size.X, FixedHeight * Scale ?? size.Y);
    (_measuredWidth, _isMeasured, _isArranged) = (width, true, false);
    return DesiredSize;
  }

  /// <summary>Takes a place inside a space, according to the alignment. Call after <see cref="Measure" />.</summary>
  internal void Arrange(RectangleF space) {
    var size = DesiredSize;
    if (_alignment is null) {
      if (FixedWidth is null) { size.X = MathF.Min(space.Width, _maximumWidth * Scale ?? float.PositiveInfinity); }

      if (FixedHeight is null) { size.Y = space.Height; }
    }

    var (row, column) = Math.DivRem((int)(_alignment ?? Alignment.TopLeft), 3);
    var place = new RectangleF(space.X + (space.Width - size.X) * column / 2,
      space.Y + (space.Height - size.Y) * row / 2, size.X, size.Y);
    FollowPlace(new Vector2(place.X, place.Y));
    if (_isArranged && place == _place) { return; }

    // Only what is drawn is rounded, so that the errors do not add up inside other elements.
    (_place, _isArranged, _isPlaced) = (place, true, true);
    Area = Snap(place);
    var padding = CurrentStyle.Padding;
    ArrangeContent(new RectangleF(place.X + padding.Left * Scale, place.Y + padding.Top * Scale,
      MathF.Max(0, place.Width - padding.Horizontal * Scale), MathF.Max(0, place.Height - padding.Vertical * Scale)));
  }

  internal virtual void Draw(Canvas canvas) {
    var shift = _placeMotion?.Shift ?? Vector2.Zero;
    var isShifted = shift != Vector2.Zero;
    if (isShifted) { canvas.PushTransform(Vector2.Zero, 1, shift); }

    var isMoving = _motion is { Presence: not 1 };
    if (isMoving) { _motion!.Transition.Push(canvas, Area, _motion.Presence, Scale); }

    var scale = _styleMotion?.GetScale(CurrentStyle) ?? CurrentStyle.Scale;
    var isScaled = !scale.Equals(1);
    if (isScaled) {
      canvas.PushTransform(new Vector2(Area.X + Area.Width / 2, Area.Y + Area.Height / 2), scale, Vector2.Zero);
    }

    var saturation = _styleMotion?.GetSaturation(CurrentStyle) ?? CurrentStyle.Saturation;
    var isFaded = saturation < 1;
    if (isFaded) { canvas.PushSaturation(saturation); }

    var slant = CurrentStyle.Slant;
    var background = _styleMotion is null ? CurrentStyle.Background?.Look : _styleMotion.GetFill(CurrentStyle);
    if (background is { IsMask: true } mask) { background = mask.In(FindText().Color); }

    var shadow = _styleMotion is null ? CurrentStyle.Shadow?.Look : _styleMotion.GetShadow(CurrentStyle);
    shadow?.Draw(canvas, Scale, Area, background, slant);
    background?.Draw(canvas, Screen!, Area, slant);
    var outline = _styleMotion is null ? CurrentStyle.Outline?.Look : _styleMotion.GetOutline(CurrentStyle);
    outline?.Draw(canvas, Scale, Area, background?.Radius ?? default, slant);
    if (_clip is { } radius) { canvas.PushClip(Area, radius.Scale(Scale)); }

    DrawContent(canvas);
    if (_clip is not null) { canvas.PopClip(); }

    if (isFaded) { canvas.PopSaturation(); }

    if (isScaled) { canvas.PopTransform(); }

    if (isMoving) { canvas.PopTransform(); }

    if (isShifted) { canvas.PopTransform(); }

    IsDrawn = true;
  }

  /// <summary>Returns the front element that stops the pointer at a point of the window.</summary>
  internal Element? Find(Vector2 point)
    => _ignoresPointer
      ? null
      : (IsCut(point) ? null : FindInside(point)) ?? (IsSolid && Area.Contains(point.X, point.Y) ? this : null);

  /// <summary>Returns what an action that the player started in this frame does here, or null.</summary>
  internal Action? FindShortcut(PlayerInput player) {
    if (!IsEnabled) { return null; }

    foreach (var shortcut in _shortcuts)
      if (player.WasPressed(shortcut.Action)) { return shortcut.Run; }

    return null;
  }

  /// <summary>Adds the visible controls that the player can use here, in the order in which they are drawn.</summary>
  internal virtual void CollectControls(List<Element> controls) {
    if (IsControl && IsEnabled) { controls.Add(this); }
  }

  internal virtual void SetState(ElementStates state, bool isActive) {
    // Who leaves keeps the look that it had.
    if (IsLeaving) { return; }

    var states = isActive ? States | state : States & ~state;
    if (states == States) { return; }

    States = states;
    RefreshStyle();
  }

  /// <summary>Changes the look of a part, which can happen while its screen is open.</summary>
  internal void SetStyle(Style style) {
    _style = style;
    _resolved.Clear();
    RefreshStyle();
  }

  /// <summary>Sets how the element goes to another place, or null to go at once.</summary>
  internal void Slide(Motion? motion) {
    if (motion is not null ||
        _placeMotion is not null) { (_placeMotion ??= new PlaceMotion()).Motion = motion; }
  }

  /// <summary>Sets whether the player can use this element, as long as the ones outside it let them.</summary>
  internal void SetEnabled(bool isEnabled) {
    _isEnabled = isEnabled;
    UpdateEnabled();
  }

  /// <summary>Follows whether the element outside is enabled.</summary>
  internal virtual void UpdateEnabled() {
    IsEnabled = _isEnabled && Parent is not { IsEnabled: false };
    SetState(ElementStates.Disabled, !IsEnabled);
  }

  /// <summary>Makes this element, and the ones that contain it, calculate their sizes again.</summary>
  internal void InvalidateMeasure() {
    for (var element = this; element is not null; element = element.Parent)
      (element._isMeasured, element._isArranged) = (false, false);
  }

  /// <summary>Makes everything inside calculate its size again.</summary>
  internal virtual void InvalidateTree()
    => InvalidateMeasure();

  /// <summary>The number of elements between columns and rows that this one adds changed.</summary>
  internal virtual void InvalidateItems()
    => Parent?.InvalidateItems();

  /// <summary>Moves everything that belongs to this element, and returns whether there is still something to move.</summary>
  private protected virtual bool AdvanceMotion(float seconds) {
    var isChanging = _styleMotion?.Advance(seconds) ?? false;
    var isSliding = _placeMotion?.Advance(seconds) ?? false;
    return (_motion?.Advance(seconds) ?? false) || isChanging || isSliding;
  }

  private protected abstract Vector2 MeasureContent(float width);

  private protected virtual void ArrangeContent(RectangleF area) { }

  private protected virtual void DrawContent(Canvas canvas) { }

  private protected virtual Element? FindInside(Vector2 point)
    => null;

  private protected virtual void AttachChildren(Screen screen) { }

  private protected virtual void DetachChildren() { }

  private protected Slot AddSlot<T>(Binding<T> binding, Action<T> apply) {
    var slot = new BindingSlot<T>(this, binding, apply);
    _slots.Add(slot);
    return slot;
  }

  /// <summary>Makes the elements that contain this one place it again, without calculating sizes.</summary>
  private protected void InvalidateArrange() {
    for (var element = this; element is not null; element = element.Parent) element._isArranged = false;
  }

  private protected FontFace FindFont() {
    for (var element = this; element is not null; element = element.Parent)
      if (element.CurrentStyle.Font is { } font) { return font; }

    return Screen!.Atlas.DefaultFace;
  }

  /// <summary>Returns the look of the text here, which comes from the elements outside where this one has none.</summary>
  private protected TextLook FindText()
    => _styleMotion?.GetText(CurrentStyle, FindOuterText()) ?? FindOuterText().Inside(CurrentStyle);

  private protected virtual void SetRevealSpeed(float speed)
    => throw new InvalidOperationException("Only a text shows its characters one after another.");

  private protected virtual void VerifySelectable() { }

  private protected virtual void VerifyEditable() {
    if (Screen is not null) {
      throw new InvalidOperationException("The screen is already open. Use a binding for what changes.");
    }
  }

  private static RectangleF Snap(RectangleF area)
    => RectangleF.FromLTRB(MathF.Round(area.Left), MathF.Round(area.Top), MathF.Round(area.Right),
      MathF.Round(area.Bottom));

  /// <summary>Returns whether what is inside the element does not appear at a point of the window.</summary>
  private bool IsCut(Vector2 point)
    => _clip is { } radius &&
       !new ClipShape(Area, radius.Scale(Scale).Limit(MathF.Min(Area.Width, Area.Height) / 2), 0).Contains(point);

  private TextLook FindOuterText()
    => Parent?.FindText() ?? TextLook.Default;

  private void RefreshStyle() {
    var previous = CurrentStyle;
    CurrentStyle = ResolveStyle();
    MoveStyle(previous);
    if (CurrentStyle.Font != previous.Font) { InvalidateTree(); }
    else if (CurrentStyle.Padding != previous.Padding) { InvalidateMeasure(); }
  }

  /// <summary>Returns the style of the current states. A state that comes back creates no garbage.</summary>
  private Style ResolveStyle() {
    if (States == ElementStates.None) { return _style; }

    if (!_resolved.TryGetValue(States, out var style)) { _resolved.Add(States, style = _style.Resolve(States)); }

    return style;
  }

  /// <summary>Slides to a new place inside the element around, if the player already saw the previous one.</summary>
  private void FollowPlace(Vector2 place) {
    if (_placeMotion is null) { return; }

    // Groups have no place.
    var outer = Parent;
    while (outer is FragmentElement) outer = outer.Parent;

    var inside = place - (outer?.Origin ?? Vector2.Zero);
    if (!IsDrawn ||
        Screen is not { IsAnimated: true, IsResizing: false }) { _placeMotion.Set(inside); }
    else if (_placeMotion.Go(inside)) { Screen.Clock.Move(this); }
  }

  /// <summary>Goes to the current style little by little, if what the player already saw changes.</summary>
  private void MoveStyle(Style previous) {
    if (!IsDrawn ||
        Screen is not { IsAnimated: true } ||
        CurrentStyle.Motion is not { } motion) {
      _styleMotion?.Stop();
      return;
    }

    if (CurrentStyle.Background == previous.Background &&
        CurrentStyle.Outline == previous.Outline &&
        CurrentStyle.Shadow == previous.Shadow &&
        CurrentStyle.TextColor == previous.TextColor &&
        CurrentStyle.TextOutline == previous.TextOutline &&
        CurrentStyle.TextShadow == previous.TextShadow &&
        CurrentStyle.Saturation.Equals(previous.Saturation) &&
        CurrentStyle.Scale.Equals(previous.Scale)) { return; }

    _styleMotion ??= new StyleMotion();
    _styleMotion.Start(motion, previous, FindOuterText());
    Screen.Clock.Move(this);
  }
}
