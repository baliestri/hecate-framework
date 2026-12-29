// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Diagnostics.CodeAnalysis;
using System.Numerics;
using Sylphie.Input;
using Sylphie.UI.Elements;

namespace Sylphie.UI;

/// <summary>Open screens of a player, from back to front.</summary>
public sealed class ScreenStack {
  /// <summary>How much a step of the wheel moves, in pixels of a screen that is 1080 pixels tall.</summary>
  private const float WHEEL_STEP = 80;

  private readonly List<Action> _actions = [];
  private readonly Atlas _atlas;
  private readonly MotionClock _clock = new();
  private readonly DirectionReader _directions = new();
  private readonly DragView _drag;
  private readonly List<Screen> _focused = [];
  private readonly ValueHold _hold;
  private readonly List<LeavingScreen> _leaving = [];
  private readonly PromptState _prompts = new();
  private readonly List<Screen> _screens = [];
  private readonly TooltipView _tooltip;
  private readonly Repeater<TextCommand> _writing = new();
  private TextFieldElement? _dismissed;
  private float _drawnScale;
  private Element? _grabbed;
  private Element? _hovered;
  private KeyboardView? _keyboard;
  private Element? _pointed;
  private Element? _pressed;
  private Element? _shownFocused;
  private Element? _shownHovered;
  private Element? _shownPressed;
  private Element? _shownTargeted;
  private Vector2 _size;
  private bool _usesPointer;

  /// <summary>Creates an empty stack.</summary>
  /// <param name="atlas">Fonts and images of the screens.</param>
  public ScreenStack(Atlas atlas)
    => (_atlas, _drag, _tooltip, _hold) = (atlas, new DragView(atlas, _clock, () => _prompts),
      new TooltipView(atlas, _clock, () => _prompts), new ValueHold(_actions));

  /// <summary>Appears when a text field gets the focus while the player uses a controller.</summary>
  /// <remarks>The player needs <see cref="InterfaceActions.TextMap" />.</remarks>
  public VirtualKeyboard? Keyboard { get; init; }

  /// <summary>
  ///   How to show the commands of the player, which <see cref="Compose.InputPrompt" />,
  ///   <see cref="Compose.InputHint" />, and <see cref="Compose.InputBindings" /> need.
  /// </summary>
  public InputPrompts? Prompts {
    get => _prompts.Settings;
    init => _prompts = new PromptState { Settings = value };
  }

  /// <summary>
  ///   Whether things move, which is the default. Without it, everything goes at once to where it would end.
  /// </summary>
  [SuppressMessage("ReSharper", "UnusedMember.Global",
    Justification = "Public for the game, which reads the option that it set.")]
  public bool IsAnimated {
    get => _clock.IsAnimated;
    set => _clock.IsAnimated = value;
  }

  /// <summary>Whether the pointer is over something of the interface, so that a click is not for the game.</summary>
  public bool IsPointerOver { get; private set; }

  /// <summary>What the player is dragging, from <see cref="Element.Drag" />, or null.</summary>
  public object? Dragged => _drag.Value;

  /// <summary>What the player dropped out of the interface in this frame, or null.</summary>
  public object? DroppedOutside { get; private set; }

  /// <summary>
  ///   Whether a screen receives the keyboard and the controller. Turn off the maps of the game meanwhile.
  /// </summary>
  public bool HasFocus => FindFocused() is not null;

  /// <summary>
  ///   Whether the player is writing in a text field. Give it to the window, so that it sends the typed text, and turn
  ///   off the maps of the game meanwhile, so that the keys only write.
  /// </summary>
  public bool IsEditing => FindField() is not null;

  /// <summary>Opens a screen over the others. A modal one receives the focus.</summary>
  /// <exception cref="InvalidOperationException">
  ///   The screen is already open, an element is in two places, or a OneWay binding read no signal.
  /// </exception>
  public Screen Open(Screen screen) {
    ArgumentNullException.ThrowIfNull(screen);
    screen.Open(_atlas, _clock, _prompts);
    _screens.Add(screen);
    if (screen.IsModal) { _focused.Add(screen); }

    return screen;
  }

  /// <summary>
  ///   Closes a screen, which stops following the state of the game. The focus goes back to where it was before. Does
  ///   nothing if the screen is not open.
  /// </summary>
  public void Close(Screen screen) {
    ArgumentNullException.ThrowIfNull(screen);
    var index = _screens.IndexOf(screen);
    if (index < 0) { return; }

    _screens.RemoveAt(index);
    _focused.Remove(screen);
    var below = index > 0 ? _screens[index - 1] : null;
    // What was leaving over this screen stays over it.
    var place = _leaving.FindIndex(item => item.Below == screen);
    for (var other = 0; other < _leaving.Count; other++)
      if (_leaving[other].Below == screen) { _leaving[other] = _leaving[other] with { Below = below }; }

    if (screen.Close() is { } root) {
      _leaving.Insert(place < 0 ? _leaving.Count : place, new LeavingScreen(root, below));
    }
  }

  /// <summary>Gives the keyboard and the controller to a screen that is not modal.</summary>
  /// <remarks>Below a modal screen, it waits until that one closes.</remarks>
  /// <exception cref="ArgumentException">The screen is not open here.</exception>
  public void Focus(Screen screen) {
    ArgumentNullException.ThrowIfNull(screen);
    if (!_screens.Contains(screen)) { throw new ArgumentException("The screen is not open here.", nameof(screen)); }

    _focused.Remove(screen);
    _focused.Add(screen);
  }

  /// <summary>Gives the keyboard and the controller back to the game, unless a modal screen is open.</summary>
  public void Blur()
    => _focused.RemoveAll(static screen => !screen.IsModal);

  /// <summary>Handles the input of a frame, runs the actions of the buttons, and places the elements.</summary>
  /// <remarks>Call after the updates of the atlas and of the player.</remarks>
  /// <exception cref="InvalidOperationException">
  ///   The atlas has no image of a new symbol of the <see cref="Prompts" />. The screens keep the previous ones.
  /// </exception>
  /// <param name="player">Input of the player.</param>
  /// <param name="size">Size of the window, in pixels.</param>
  /// <param name="seconds">Time since the previous call.</param>
  public void Update(PlayerInput player, Vector2 size, float seconds) {
    ArgumentNullException.ThrowIfNull(player);
    Move(size, seconds);
    DroppedOutside = null;
    // Neither the pointer nor the focus continues what the other one started.
    if (Dragged is not null &&
        _drag.FollowsFocus != (player.Device == InputDevice.Gamepad)) { _drag.Cancel(); }

    if (IsHoldLost()) { _hold.End(); }

    // What the player answers to is what the last frame showed.
    if (player is { IsCapturing: false, Captured: null }) {
      UpdatePointer(player, size, seconds);
      UpdateCommands(player, seconds);
      UpdateShortcuts(player);
    }
    else {
      (_pressed, _grabbed) = (null, null);
      _drag.Cancel();
      _hold.End();
    }

    RunActions();
    // The actions may have changed the bindings, and what opens from now on reads the same state.
    _prompts.Update(player, _atlas);
    foreach (var screen in _screens) screen.Update(size);

    if (IsDragLost()) { _drag.Cancel(); }

    FindFocused()?.UpdateFocus();
    // The elements are changing, so what the control does after that waits for the next frame.
    if (IsHoldLost()) { _hold.End(); }

    UpdateKeyboard(player, size);
    FollowFocus(player);
    ShowStates();
    // Another state may change sizes.
    foreach (var screen in _screens) screen.Place(size);

    _keyboard?.Screen.Place(size);
    _drag.Update(_drag.FollowsFocus ? FindFocusPoint() : player.State.Pointer * size, size);
    _tooltip.Update(_usesPointer ? _pointed : FindFocusedControl(), Dragged is not null || IsActing(player), size,
      seconds);
  }

  /// <summary>Draws the screens over what the canvas already has.</summary>
  public void Draw(Canvas canvas) {
    ArgumentNullException.ThrowIfNull(canvas);
    DrawLeaving(canvas, null);
    foreach (var screen in _screens) {
      screen.Draw(canvas);
      DrawLeaving(canvas, screen);
    }

    _keyboard?.Screen.Draw(canvas);
    _drag.Draw(canvas);
    _tooltip.Draw(canvas);
  }

  private void Move(Vector2 size, float seconds) {
    // Who leaves has no place in the new size, and its characters are no longer in the image.
    if (size != _size ||
        !_drawnScale.Equals(_atlas.DrawnScale)) { _clock.DropLeaving(); }

    (_size, _drawnScale) = (size, _atlas.DrawnScale);
    _clock.Advance(seconds);
    _leaving.RemoveAll(static item => !item.Root.IsLeaving);
  }

  private void DrawLeaving(Canvas canvas, Screen? below) {
    foreach (var item in _leaving)
      if (item.Below == below) { item.Root.Draw(canvas); }
  }

  private void UpdatePointer(PlayerInput player, Vector2 size, float seconds) {
    var state = player.State;
    if (player.Device == InputDevice.Gamepad) { _usesPointer = false; }
    else if (state.PointerDelta != Vector2.Zero ||
             state.WasPressed(PointerButton.Left)) { _usesPointer = true; }

    var control = Find(state.Pointer * size);
    _pointed = control;
    if (state.Wheel != 0) { Scroll(control, -state.Wheel * WHEEL_STEP * _atlas.Scale); }

    while (control is { IsControl: false }) control = control.Parent;

    _hovered = control;
    if (state.WasPressed(PointerButton.Left)) {
      (_pressed, _grabbed) = (control, DragView.FindSource(_pointed));
      _hold.End();
      if (control?.FocusTarget is { IsEnabled: true } target) {
        target.Screen!.Focus.Set(target);
        // Writing needs the keyboard, even on a screen that did not ask for it.
        if (target is TextFieldElement) { Focus(target.Screen!); }

        // Dragging changes the value, and does not take what is around the control.
        if (target is ValueElement value) {
          _grabbed = null;
          _hold.Press(value, state.Pointer * size);
        }
      }
    }

    if (_hold.FollowsPointer) { UpdateHeld(state, size, seconds); }

    if (_grabbed is not null &&
        (state.IsDragging(PointerButton.Left) || state.WasDropped(PointerButton.Left))) {
      // From here on, letting go is not a click.
      if (_drag.TryStart(_grabbed, false)) { _pressed = null; }

      _grabbed = null;
    }

    if (Dragged is not null &&
        !_drag.FollowsFocus) { UpdateDrag(player); }

    if (state.WasReleased(PointerButton.Left) &&
        control is { IsEnabled: true } &&
        control == _pressed) { Click(control); }

    if (!state.IsDown(PointerButton.Left)) { (_pressed, _grabbed) = (null, null); }
  }

  /// <summary>Goes on with the control that the pointer holds, which it does not need to be over.</summary>
  private void UpdateHeld(InputState state, Vector2 size, float seconds) {
    IsPointerOver = true;
    var isReleased = state.WasReleased(PointerButton.Left);
    // Without any of the two, the window lost the focus.
    if (isReleased || state.IsDown(PointerButton.Left)) {
      // The time of this frame came before the press.
      _hold.Follow(state.Pointer * size, state.WasPressed(PointerButton.Left) ? 0 : seconds);
    }

    if (!state.IsDown(PointerButton.Left)) { _hold.End(); }
  }

  private void UpdateDrag(PlayerInput player) {
    var isDropped = player.State.WasReleased(PointerButton.Left);
    // Without any of the two, the window lost the focus.
    if (!isDropped &&
        !player.State.IsDown(PointerButton.Left)) {
      _drag.Cancel();
      return;
    }

    _drag.Aim(_pointed);
    if (!isDropped) { return; }

    if (!IsPointerOver) { DroppedOutside = Dragged; }

    Drop();
  }

  /// <summary>Gives the value to the target, if there is one.</summary>
  private void Drop() {
    if (_drag is { Target.DropTarget: { } target, Value: { } value }) { _actions.Add(() => target.Drop(value)); }

    _drag.Cancel();
  }

  /// <summary>
  ///   Whether the element that gave the value is gone, disabled, or below a new modal screen, or there is no focus to
  ///   follow.
  /// </summary>
  private bool IsDragLost()
    => _drag.Source is { } source &&
       (_drag.FollowsFocus && !HasFocus ||
        source is not { Screen: not null, IsLeaving: false, IsEnabled: true } ||
        _screens.IndexOf(source.Screen) < _screens.FindLastIndex(static screen => screen.IsModal));

  /// <summary>
  ///   Whether the control that is changing is gone, disabled, or below a new modal screen, or lost the focus that it
  ///   was following.
  /// </summary>
  private bool IsHoldLost()
    => _hold.Control is { } control &&
       (control is not { Screen: not null, IsLeaving: false, IsEnabled: true } ||
        _screens.IndexOf(control.Screen) < _screens.FindLastIndex(static screen => screen.IsModal) ||
        !_hold.FollowsPointer && FindFocusedControl() != control);

  /// <summary>Moves the closest scroll that still has something to show.</summary>
  private static void Scroll(Element? element, float distance) {
    var scroll = ScrollElement.FindAround(element);
    while (scroll is not null &&
           !scroll.Move(distance)) scroll = ScrollElement.FindAround(scroll.Parent);
  }

  private void UpdateCommands(PlayerInput player, float seconds) {
    if (_hold.FollowsPointer) {
      // What goes down now is not for later.
      _directions.Read(player, seconds, false);
      return;
    }

    if (Dragged is not null &&
        !_drag.FollowsFocus) {
      if (player.WasPressed(InterfaceActions.Back)) { _drag.Cancel(); }

      return;
    }

    if (FindFocused() is not { } screen) {
      _directions.AwaitStick();
      return;
    }

    var field = FindField();
    // The game may have closed its screen, and Enter has to send the text instead of pressing a key on the screen.
    if (_keyboard?.Field != field ||
        player.Device == InputDevice.KeyboardAndMouse) { HideKeyboard(); }

    field?.Edit(player.State);
    if (_keyboard is not null) { UpdateWriting(player, _keyboard.Field, seconds); }

    var target = _keyboard?.Screen ?? screen;
    if (_directions.Read(player, seconds, field is not null) is { } direction) {
      _usesPointer = false;
      if (Dragged is not null ||
          target.Focus.Current is not ValueElement { IsEnabled: true } value ||
          !_hold.TrySteer(value, direction, _directions.IsRepeating)) { target.Focus.Move(direction); }
    }

    _hold.Release(_directions.Held);
    if (Dragged is not null) {
      UpdateCarried(player, target.Focus.Current);
      return;
    }

    if (player.WasPressed(InterfaceActions.Grab) &&
        DragView.FindSource(target.Focus.Current) is { } source) {
      if (_drag.TryStart(source, true)) { _hold.End(); }
    }

    if (player.WasPressed(InterfaceActions.Confirm)) { Confirm(target); }

    if (!player.WasPressed(InterfaceActions.Back)) { return; }

    var wasEditing = _hold.IsEditing;
    // Before the screen goes away.
    _hold.End();
    if (wasEditing) { return; }

    // Where there is nothing besides the field, leaving the keyboard is leaving the screen.
    if (_keyboard is not null &&
        screen.Focus.HasOthers) { _dismissed = field; }
    else { GoBack(screen); }
  }

  /// <summary>Runs what the buttons of the game do at the closest element that uses them.</summary>
  private void UpdateShortcuts(PlayerInput player) {
    if (Dragged is not null ||
        _hold.FollowsPointer) { return; }

    for (var element = _usesPointer ? _pointed : FindFocusedControl(); element is not null; element = element.Parent)
      if (element.FindShortcut(player) is { } run) {
        _actions.Add(run);
        return;
      }
  }

  /// <summary>Takes a value along with the focus, until the player drops it on a control or gives up.</summary>
  private void UpdateCarried(PlayerInput player, Element? control) {
    _drag.Aim(control);
    if (player.WasPressed(InterfaceActions.Back)) { _drag.Cancel(); }
    else if (player.WasPressed(InterfaceActions.Grab) ||
             player.WasPressed(InterfaceActions.Confirm)) { Drop(); }
  }

  private void Confirm(Screen screen) {
    if (screen.Focus.Current is TextFieldElement field) {
      if (field == _dismissed) { _dismissed = null; }
      else { Submit(field); }
    }
    // After the mouse, the first press only shows what the next one will do.
    else if (!_usesPointer &&
             screen.Focus.Current is { IsEnabled: true } control) {
      if (control is ValueElement value) { _hold.Confirm(value); }
      else { Click(control); }
    }

    _usesPointer = false;
  }

  private void Submit(TextFieldElement field) {
    if (field.OnSubmit is { } action) { _actions.Add(action); }
  }

  /// <summary>Handles the buttons that work on every key of the virtual keyboard.</summary>
  private void UpdateWriting(PlayerInput player, TextFieldElement field, float seconds) {
    // Passing the methods of the player would create garbage in every frame.
    var pressed = Choose(player, static (player, action) => player.WasPressed(action));
    var held = Choose(player, static (player, action) => player.IsDown(action));
    if (_writing.Update(pressed, held, seconds) is { } command) { field.Edit(command); }

    if (!player.WasPressed(InterfaceActions.Submit)) { return; }

    Submit(field);
    _dismissed = field;
  }

  private static TextCommand? Choose(PlayerInput player, Func<PlayerInput, ButtonAction, bool> isActive)
    => isActive(player, InterfaceActions.Delete) ? TextCommand.Delete
      : isActive(player, InterfaceActions.Space) ? TextCommand.Space
      : isActive(player, InterfaceActions.CaretBack) ? TextCommand.Back
      : isActive(player, InterfaceActions.CaretForward) ? TextCommand.Forward : null;

  /// <summary>Shows the virtual keyboard while someone writes with a controller, until they dismiss it.</summary>
  private void UpdateKeyboard(PlayerInput player, Vector2 size) {
    var field = FindField();
    if (field != _dismissed) { _dismissed = null; }

    var wanted = player.Device == InputDevice.Gamepad && _dismissed is null ? field : null;
    if (_keyboard?.Field != wanted) { HideKeyboard(); }

    if (wanted is null ||
        Keyboard is null) { return; }

    if (_keyboard is null) {
      _keyboard = new KeyboardView(Keyboard, wanted);
      _keyboard.Screen.Open(_atlas, _clock, _prompts);
      _directions.AwaitStick();
    }

    _keyboard.Screen.Update(size);
    _keyboard.Screen.UpdateFocus();
  }

  private void HideKeyboard() {
    if (_keyboard?.Screen.Close() is { } root) {
      _leaving.Add(new LeavingScreen(root, _screens.Count > 0 ? _screens[^1] : null));
    }

    _keyboard = null;
  }

  private void GoBack(Screen screen) {
    _actions.Add(screen.OnBack ?? Leave);
    return;

    void Leave() {
      if (screen.IsModal) { Close(screen); }
      else { _focused.Remove(screen); }
    }
  }

  /// <summary>Returns the last screen that received the focus and is not below a modal one.</summary>
  private Screen? FindFocused() {
    var modal = _screens.FindLastIndex(static screen => screen.IsModal);
    for (var index = _focused.Count - 1; index >= 0; index--)
      if (_screens.IndexOf(_focused[index]) >= modal) { return _focused[index]; }

    return null;
  }

  /// <summary>Returns the control that the keyboard and the controller use, or null.</summary>
  private Element? FindFocusedControl()
    => (_keyboard?.Screen ?? FindFocused())?.Focus.Current;

  /// <summary>Returns where to show what goes with the focus: a little above the control, which stays visible.</summary>
  private Vector2 FindFocusPoint()
    => FindFocusedControl()?.Area is { } area
      ? new Vector2(area.X + area.Width / 2, area.Y + area.Height / 4)
      : Vector2.Zero;

  /// <summary>Whether the player is doing something for which a tooltip would be in the way.</summary>
  private static bool IsActing(PlayerInput player)
    => player.IsCapturing || player.State.Wheel != 0 || player.State.IsDown(PointerButton.Left) ||
       player.WasPressed(InterfaceActions.Confirm);

  /// <summary>Returns the text field that has the focus, or null.</summary>
  private TextFieldElement? FindField()
    => FindFocused()?.Focus.Current is TextFieldElement { IsEnabled: true } field ? field : null;

  /// <summary>Keeps the map over the ones of the game, whatever the order in which they were activated.</summary>
  private void FollowFocus(PlayerInput player) {
    player.Deactivate(InterfaceActions.Map);
    if (HasFocus || Dragged is not null) { player.Activate(InterfaceActions.Map); }

    player.Deactivate(InterfaceActions.DragMap);
    if (FindFocused() is { Focus.HasSources: true } &&
        player.Bindings.Contains(InterfaceActions.DragMap)) { player.Activate(InterfaceActions.DragMap); }

    if (_keyboard is not null) { player.Activate(InterfaceActions.TextMap); }
    else { player.Deactivate(InterfaceActions.TextMap); }
  }

  /// <summary>Returns what is at a point, without passing through a modal screen.</summary>
  private Element? Find(Vector2 point) {
    for (var index = _screens.Count - 1; index >= 0; index--) {
      var element = _screens[index].Find(point);
      IsPointerOver = element is not null || _screens[index].IsModal;
      if (IsPointerOver) { return element; }
    }

    IsPointerOver = false;
    return null;
  }

  private void Click(Element control) {
    if (control.Action is { } action) { _actions.Add(action); }
  }

  /// <summary>Actions may open and close screens, so they wait until the input was handled.</summary>
  private void RunActions() {
    try {
      foreach (var action in _actions) action();
    }
    finally { _actions.Clear(); }
  }

  private void ShowStates() {
    var focused = _usesPointer ? FindField() : FindFocusedControl();
    Mark(ref _shownFocused, focused, ElementStates.Focused);
    // Who drags a thumb may be anywhere.
    var hovered = _hold.FollowsPointer && _pressed is ValueElement ? _pressed : _hovered;
    Mark(ref _shownHovered,
      _usesPointer && Dragged is null && (!_hold.FollowsPointer || hovered == _pressed) ? hovered : null,
      ElementStates.Hovered);
    Mark(ref _shownPressed, _hold.IsEditing ? _hold.Control : _pressed == hovered ? _pressed : null,
      ElementStates.Pressed);
    Mark(ref _shownTargeted, _drag.Target, ElementStates.Targeted);
  }

  private static void Mark(ref Element? shown, Element? element, ElementStates state) {
    if (shown == element) { return; }

    shown?.SetState(state, false);
    shown = element;
    element?.SetState(state, true);
  }
}
