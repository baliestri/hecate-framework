// Copyright (c) Bruno Sales <me@baliestri.dev>. All rights reserved.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Sylphie.Input;
using Sylphie.UI.Elements;

namespace Sylphie.UI;

/// <summary>Open screens of a player, from back to front.</summary>
/// <param name="atlas">Fonts and images of the screens.</param>
public sealed class ScreenStack(Atlas atlas) {
  /// <summary>How much a step of the wheel moves, in pixels of a screen that is 1080 pixels tall.</summary>
  private const float WHEEL_STEP = 80;

  private readonly List<Action> _actions = [];
  private readonly DirectionReader _directions = new();
  private readonly List<Screen> _focused = [];
  private readonly List<Screen> _screens = [];
  private Element? _hovered;
  private Element? _pressed;
  private Element? _shownFocused;
  private Element? _shownHovered;
  private Element? _shownPressed;
  private bool _usesPointer;

  /// <summary>Whether the pointer is over something of the interface, so that a click is not for the game.</summary>
  public bool IsPointerOver { get; private set; }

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
    screen.Open(atlas);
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
    if (!_screens.Remove(screen)) { return; }

    _focused.Remove(screen);
    screen.Close();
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
  /// <param name="player">Input of the player.</param>
  /// <param name="size">Size of the window, in pixels.</param>
  /// <param name="seconds">Time since the previous call.</param>
  public void Update(PlayerInput player, Vector2 size, float seconds) {
    ArgumentNullException.ThrowIfNull(player);
    // What the player answers to is what the last frame showed.
    if (player is { IsCapturing: false, Captured: null }) {
      UpdatePointer(player, size);
      UpdateCommands(player, seconds);
    }
    else { _pressed = null; }

    RunActions();
    foreach (var screen in _screens) screen.Update(size);

    FindFocused()?.UpdateFocus();
    FollowFocus(player);
    ShowStates();
    // Another state may change sizes.
    foreach (var screen in _screens) screen.Place(size);
  }

  /// <summary>Draws the screens over what the canvas already has.</summary>
  public void Draw(Canvas canvas) {
    ArgumentNullException.ThrowIfNull(canvas);
    foreach (var screen in _screens) screen.Draw(canvas);
  }

  private void UpdatePointer(PlayerInput player, Vector2 size) {
    var state = player.State;
    if (player.Device == InputDevice.Gamepad) { _usesPointer = false; }
    else if (state.PointerDelta != Vector2.Zero ||
             state.WasPressed(PointerButton.Left)) { _usesPointer = true; }

    var control = Find(state.Pointer * size);
    if (state.Wheel != 0) { Scroll(control, -state.Wheel * WHEEL_STEP * atlas.Scale); }

    while (control is { IsControl: false }) control = control.Parent;

    _hovered = control;
    if (state.WasPressed(PointerButton.Left)) {
      _pressed = control;
      if (control is { IsEnabled: true }) {
        control.Screen!.Focus.Set(control);
        // Writing needs the keyboard, even on a screen that did not ask for it.
        if (control is TextFieldElement) { Focus(control.Screen!); }
      }
    }

    if (state.WasReleased(PointerButton.Left) &&
        control is { IsEnabled: true } &&
        control == _pressed) { Click(control); }

    if (!state.IsDown(PointerButton.Left)) { _pressed = null; }
  }

  /// <summary>Moves the closest scroll that still has something to show.</summary>
  private static void Scroll(Element? element, float distance) {
    var scroll = ScrollElement.FindAround(element);
    while (scroll is not null &&
           !scroll.Move(distance)) scroll = ScrollElement.FindAround(scroll.Parent);
  }

  private void UpdateCommands(PlayerInput player, float seconds) {
    if (FindFocused() is not { } screen) {
      _directions.AwaitStick();
      return;
    }

    var field = FindField();
    field?.Edit(player.State);
    if (_directions.Read(player, seconds, field is not null) is { } direction) {
      _usesPointer = false;
      screen.Focus.Move(direction);
    }

    if (player.WasPressed(InterfaceActions.Confirm)) {
      if (field?.OnSubmit is { } submit) { _actions.Add(submit); }
      // The first press only shows what the next one will do.
      else if (!_usesPointer &&
               screen.Focus.Current is { IsEnabled: true } control) { Click(control); }

      _usesPointer = false;
    }

    if (player.WasPressed(InterfaceActions.Back)) { GoBack(screen); }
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

  /// <summary>Returns the text field that has the focus, or null.</summary>
  private TextFieldElement? FindField()
    => FindFocused()?.Focus.Current is TextFieldElement { IsEnabled: true } field ? field : null;

  /// <summary>Keeps the map over the ones of the game, whatever the order in which they were activated.</summary>
  private void FollowFocus(PlayerInput player) {
    player.Deactivate(InterfaceActions.Map);
    if (HasFocus) { player.Activate(InterfaceActions.Map); }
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
    var focused = _usesPointer ? FindField() : FindFocused()?.Focus.Current;
    Mark(ref _shownFocused, focused, ElementStates.Focused);
    Mark(ref _shownHovered, _usesPointer ? _hovered : null, ElementStates.Hovered);
    Mark(ref _shownPressed, _pressed == _hovered ? _pressed : null, ElementStates.Pressed);
  }

  private static void Mark(ref Element? shown, Element? element, ElementStates state) {
    if (shown == element) { return; }

    shown?.SetState(state, false);
    shown = element;
    element?.SetState(state, true);
  }
}
