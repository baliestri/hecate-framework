// Copyright (c) Bruno Sales <me@baliestri.dev>. All rights reserved.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Sylphie.Input;

namespace Sylphie.UI;

/// <summary>Open screens of a player, from back to front.</summary>
/// <param name="atlas">Fonts and images of the screens.</param>
public sealed class ScreenStack(Atlas atlas) {
  private readonly List<Action> _actions = [];
  private readonly List<Screen> _screens = [];
  private Element? _hovered;
  private Element? _pressed;
  private Element? _shownHovered;
  private Element? _shownPressed;
  private bool _usesPointer;

  /// <summary>Whether the pointer is over something of the interface, so that a click is not for the game.</summary>
  public bool IsPointerOver { get; private set; }

  /// <summary>Opens a screen over the others.</summary>
  /// <exception cref="InvalidOperationException">
  ///   The screen is already open, an element is in two places, or a OneWay binding read no signal.
  /// </exception>
  public Screen Open(Screen screen) {
    ArgumentNullException.ThrowIfNull(screen);
    screen.Open(atlas);
    _screens.Add(screen);
    return screen;
  }

  /// <summary>Closes a screen, which stops following the state of the game. Does nothing if it is not open.</summary>
  public void Close(Screen screen) {
    ArgumentNullException.ThrowIfNull(screen);
    if (_screens.Remove(screen)) { screen.Close(); }
  }

  /// <summary>Handles the input of a frame, runs the actions of the buttons, and places the elements.</summary>
  /// <remarks>Call after the updates of the atlas and of the player.</remarks>
  /// <param name="player">Input of the player.</param>
  /// <param name="size">Size of the window, in pixels.</param>
  public void Update(PlayerInput player, Vector2 size) {
    ArgumentNullException.ThrowIfNull(player);
    // What the player answers to is what the last frame showed.
    if (!player.IsCapturing) { UpdatePointer(player, size); }

    RunActions();
    foreach (var screen in _screens) screen.Update(size);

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
    while (control is { IsControl: false }) control = control.Parent;

    _hovered = control;
    if (state.WasPressed(PointerButton.Left)) { _pressed = control; }

    if (state.WasReleased(PointerButton.Left) &&
        control is { IsEnabled: true } &&
        control == _pressed) { Click(control); }

    if (!state.IsDown(PointerButton.Left)) { _pressed = null; }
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
