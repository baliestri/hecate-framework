// Copyright (c) Bruno Sales <me@baliestri.dev>. All rights reserved.
// See the LICENSE file in the repository root for full license text.

using SDL;
using Sylphie.Input;

namespace Sylphie.Platform;

/// <summary>Opens every controller and reports the one that the player used last.</summary>
internal sealed unsafe class GamepadSet : IDisposable {
  /// <summary>How far an axis goes before its controller counts as used. A stick at rest may drift.</summary>
  private const float USE = 0.5f;

  private readonly Dictionary<SDL_JoystickID, nint> _open = [];
  private SDL_JoystickID? _current;

  private SDL_Gamepad* Current => _current is { } id ? (SDL_Gamepad*)_open[id] : null;

  /// <inheritdoc />
  public void Dispose() {
    foreach (var gamepad in _open.Values) SDL3.SDL_CloseGamepad((SDL_Gamepad*)gamepad);

    _open.Clear();
    _current = null;
  }

  internal void Add(SDL_JoystickID id, InputState input) {
    if (_open.ContainsKey(id)) { return; }

    // One that cannot be opened is left out. It may have been turned off already.
    var gamepad = SDL3.SDL_OpenGamepad(id);
    if (gamepad is null) { return; }

    _open[id] = (nint)gamepad;
    if (_current is null) { Use(id, input); }
  }

  internal void Remove(SDL_JoystickID id, InputState input) {
    if (!_open.Remove(id, out var gamepad)) { return; }

    SDL3.SDL_CloseGamepad((SDL_Gamepad*)gamepad);
    if (_current != id) { return; }

    _current = null;
    if (_open.Count > 0) { Use(_open.Keys.First(), input); }
    else { input.SetGamepad(false); }
  }

  internal void SetButton(SDL_JoystickID id, SDL_GamepadButton source, bool isDown, InputState input) {
    if (!_open.ContainsKey(id) ||
        !GamepadMap.Buttons.TryGetValue(source, out var button)) { return; }

    if (isDown && _current != id) { Use(id, input); }

    if (_current == id) { input.SetButton(button, isDown); }
  }

  internal void SetAxis(SDL_JoystickID id, SDL_GamepadAxis source, short value, InputState input) {
    if (!_open.ContainsKey(id) ||
        !GamepadMap.Axes.TryGetValue(source, out var axis)) { return; }

    var position = GamepadMap.GetValue(axis, value);
    if (_current == id) { input.SetAxis(axis, position); }
    else if (MathF.Abs(position) >= USE) { Use(id, input); }
  }

  internal void Rumble(ushort strong, ushort weak, uint milliseconds) {
    // A controller that does not vibrate returns false, which is not a problem.
    if (_current is not null) { SDL3.SDL_RumbleGamepad(Current, strong, weak, milliseconds); }
  }

  internal string GetLabel(GamepadButton button) {
    var source = GamepadMap.Buttons.Where(pair => pair.Value == button).Select(pair => pair.Key)
      .FirstOrDefault(SDL_GamepadButton.SDL_GAMEPAD_BUTTON_INVALID);
    return _current is null
      ? GamepadLabels.Get(button, default, default)
      : GamepadLabels.Get(button, SDL3.SDL_GetGamepadButtonLabel(Current, source), SDL3.SDL_GetGamepadType(Current));
  }

  private void Use(SDL_JoystickID id, InputState input) {
    _current = id;
    input.SetGamepad(true);
    // SDL only reports changes, and the other axes may already be away from the center.
    foreach (var (source, axis) in GamepadMap.Axes)
      input.SetAxis(axis, GamepadMap.GetValue(axis, SDL3.SDL_GetGamepadAxis(Current, source)));
  }
}
