// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;

namespace Sylphie.Input;

/// <summary>Turns the devices of one player into actions.</summary>
/// <remarks>Changes of maps and bindings take effect in the next <see cref="Update" />.</remarks>
public sealed class PlayerInput {
  private readonly Dictionary<AxisAction, float> _axes = [];
  private readonly Dictionary<ButtonBinding, List<ActionSlot>> _held = [];
  private readonly List<ActionMap> _requested = [];
  private readonly Dictionary<ButtonAction, ActionState> _states = [];
  private readonly Dictionary<StickAction, Vector2> _sticks = [];
  private ActionMap[] _active = [];
  private BindingCapture? _capture;
  private InputDevice _device;

  /// <summary>Starts with every map inactive.</summary>
  /// <param name="state">Devices of the player.</param>
  /// <param name="maps">Every map that the player may use, so that their bindings can be loaded.</param>
  /// <exception cref="ArgumentException">Two maps have the same name.</exception>
  public PlayerInput(InputState state, params ReadOnlySpan<ActionMap> maps) {
    ArgumentNullException.ThrowIfNull(state);
    State = state;
    Bindings = new ActionBindings(maps.ToArray());
  }

  /// <summary>Devices of the player, for what is not an action, such as the position of the pointer.</summary>
  public InputState State { get; }

  /// <summary>What triggers each action.</summary>
  public ActionBindings Bindings { get; }

  /// <summary>Device that the player used last. Without a controller, it is the keyboard and the mouse.</summary>
  public InputDevice Device => State.IsGamepadConnected ? _device : InputDevice.KeyboardAndMouse;

  /// <summary>
  ///   Brand whose names and symbols the player prefers, or null for the one of the controller. It changes no binding.
  /// </summary>
  public GamepadFamily? PreferredGamepadFamily { get; set; }

  /// <summary>Brand whose names and symbols to show.</summary>
  public GamepadFamily EffectiveGamepadFamily => PreferredGamepadFamily ?? State.GamepadFamily;

  /// <summary>Whether it is waiting for the player to choose a button. No action responds meanwhile.</summary>
  public bool IsCapturing => _capture is not null;

  /// <summary>What the player chose in this frame, or null.</summary>
  public CapturedBinding? Captured { get; private set; }

  /// <summary>Makes the actions of a map respond, over the ones already active. Does nothing if it is active.</summary>
  public void Activate(ActionMap map) {
    if (!Bindings.Contains(map)) {
      throw new ArgumentException("The player was created without this map.", nameof(map));
    }

    if (!_requested.Contains(map)) { _requested.Add(map); }
  }

  /// <summary>Makes the actions of a map stop responding.</summary>
  public void Deactivate(ActionMap map)
    => _requested.Remove(map);

  /// <summary>Calculates the actions of a frame. Call after the platform writes <see cref="State" />.</summary>
  /// <param name="seconds">Time since the previous frame.</param>
  public void Update(float seconds) {
    ArgumentOutOfRangeException.ThrowIfNegative(seconds);
    _active = [.. _requested];
    _axes.Clear();
    _sticks.Clear();
    Captured = null;
    if (State.WasGamepadUsed) { _device = InputDevice.Gamepad; }
    else if (State.WereKeyboardOrMouseUsed) { _device = InputDevice.KeyboardAndMouse; }

    foreach (var state in _states.Values) state.BeginFrame(seconds);

    if (_capture is { } capture) {
      _held.Clear();
      foreach (var state in _states.Values) state.Cancel();

      Continue(capture);
      return;
    }

    DropStale();
    foreach (var button in _held.Keys.ToArray())
      if (!State.IsDown(button) ||
          State.WasPressed(button)) { End(button); }

    foreach (var button in State.GetPressed()) Begin(button);

    UpdateValues(seconds);
  }

  /// <summary>Whether an action is happening now.</summary>
  public bool IsDown(ButtonAction action)
    => _states.TryGetValue(action, out var state) && state.IsDown;

  /// <summary>Whether an action started in this frame.</summary>
  public bool WasPressed(ButtonAction action)
    => _states.TryGetValue(action, out var state) && state.WasPressed;

  /// <summary>Whether the player ended an action in this frame.</summary>
  public bool WasReleased(ButtonAction action)
    => _states.TryGetValue(action, out var state) && state.WasReleased;

  /// <summary>Returns how long an action has been happening, until the frame in which the player ends it.</summary>
  public float GetHeldSeconds(ButtonAction action)
    => _states.TryGetValue(action, out var state) ? state.Seconds : 0;

  /// <summary>Returns how much to change a value in this frame.</summary>
  public float Read(AxisAction action)
    => _axes.GetValueOrDefault(action);

  /// <summary>Returns the direction of an action, with X to the right, Y to the top, and a length of up to 1.</summary>
  public Vector2 Read(StickAction action)
    => _sticks.GetValueOrDefault(action);

  /// <summary>Returns the binding to show to the player, for the current <see cref="Device" />, or null.</summary>
  public ButtonBinding? GetBinding(ButtonAction action) {
    foreach (var binding in Bindings.Get(action))
      if (binding.Device == Device) { return binding; }

    return null;
  }

  /// <summary>Returns the binding to show to the player, for the current <see cref="Device" />, or null.</summary>
  /// <remarks>One whose buttons are of different devices only counts when there is no other.</remarks>
  public AxisBinding? GetBinding(AxisAction action)
    => FindBinding(Bindings.Get(action), static (binding, device) => binding.Uses(device));

  /// <inheritdoc cref="GetBinding(AxisAction)" />
  public StickBinding? GetBinding(StickAction action)
    => FindBinding(Bindings.Get(action), static (binding, device) => binding.Uses(device));

  /// <summary>Waits for the next button, which appears in <see cref="Captured" />. Esc or Start cancels.</summary>
  public void StartCapture(ButtonAction action) {
    ArgumentNullException.ThrowIfNull(action);
    _capture = new BindingCapture(action);
  }

  /// <summary>Stops waiting for a button.</summary>
  public void CancelCapture()
    => _capture = null;

  private T? FindBinding<T>(IReadOnlyList<T> bindings, Func<T, InputDevice, bool> uses) where T : class {
    var (device, other) = Device == InputDevice.Gamepad
      ? (InputDevice.Gamepad, InputDevice.KeyboardAndMouse)
      : (InputDevice.KeyboardAndMouse, InputDevice.Gamepad);
    return bindings.FirstOrDefault(binding => uses(binding, device) && !uses(binding, other)) ??
           bindings.FirstOrDefault(binding => uses(binding, device));
  }

  private void Continue(BindingCapture capture) {
    if (capture.Update(State) is { } binding) {
      Captured = new CapturedBinding(capture.Action, binding, Bindings.FindConflict(capture.Action, binding));
    }

    if (capture.IsFinished) { _capture = null; }
  }

  /// <summary>Ends what no longer has an active map or lost its binding.</summary>
  private void DropStale() {
    foreach (var slots in _held.Values)
      slots.RemoveAll(slot => !_active.Contains(slot.Action.Map) ||
                              !Bindings.GetButtons(slot.Action).Contains(slot.Binding));

    foreach (var (action, state) in _states)
      if (state.IsDown &&
          !IsHeld(action)) { state.Cancel(); }
  }

  private void Begin(ButtonBinding button) {
    var slots = FindSlots(button);
    _held[button] = slots;
    foreach (var action in slots.Select(slot => slot.Action).OfType<ButtonAction>()) {
      if (!_states.TryGetValue(action, out var state)) { _states.Add(action, state = new ActionState()); }

      state.Press();
    }

    if (!State.IsDown(button)) { End(button); }
  }

  private void End(ButtonBinding button) {
    _held.Remove(button, out var slots);
    foreach (var action in slots!.Select(slot => slot.Action).OfType<ButtonAction>()) {
      if (IsHeld(action)) { continue; }

      if (State.WasReleased(button)) { _states[action].Release(); }
      else { _states[action].Cancel(); }
    }
  }

  /// <summary>Returns the slots with the most modifiers and, among them, the ones of the map on top.</summary>
  private List<ActionSlot> FindSlots(ButtonBinding button) {
    var found = new List<ActionSlot>();
    var most = -1;
    foreach (var map in _active.Reverse()) {
      var slots =
        from action in map.Actions
        from binding in Bindings.GetButtons(action)
        where binding.Button == button && State.Modifiers.HasFlag(binding.Modifiers)
        group new ActionSlot(action, binding) by BitOperations.PopCount((uint)binding.Modifiers);
      if (slots.MaxBy(group => group.Key) is not { } best ||
          best.Key <= most) { continue; }

      most = best.Key;
      found = [.. best];
    }

    return found;
  }

  private bool IsHeld(InputAction action)
    => _held.Values.Any(slots => slots.Exists(slot => slot.Action == action));

  private bool IsHeld(InputAction action, ButtonBinding? binding)
    => binding is { } value && _held.TryGetValue(value.Button, out var slots) &&
       slots.Contains(new ActionSlot(action, value));

  /// <summary>Reads axes and sticks. What a map uses does not reach the ones below it.</summary>
  private void UpdateValues(float seconds) {
    var isWheelTaken = false;
    var taken = new HashSet<GamepadAxis>();
    foreach (var map in _active.Reverse()) {
      var axes = map.Actions.OfType<AxisAction>().Select(action => (Action: action, Bindings: Bindings.Get(action)))
        .ToArray();
      var sticks = map.Actions.OfType<StickAction>().Select(action => (Action: action, Bindings: Bindings.Get(action)))
        .ToArray();
      foreach (var (action, bindings) in axes)
        _axes[action] = bindings.Select(binding => ReadAxis(action, binding, seconds)).MaxBy(MathF.Abs);

      foreach (var (action, bindings) in sticks)
        _sticks[action] = bindings.Select(binding => ReadStick(action, binding)).MaxBy(value => value.LengthSquared());

      isWheelTaken |= Array.Exists(axes, axis => axis.Bindings.Contains(AxisBinding.Wheel));
      taken.UnionWith(axes.SelectMany(axis => axis.Bindings).Select(binding => binding.Axis).OfType<GamepadAxis>());
      taken.UnionWith(sticks.SelectMany(stick => stick.Bindings).SelectMany(binding => GetAxes(binding.Source)));
    }

    float ReadAxis(AxisAction action, AxisBinding binding, float duration) {
      if (binding == AxisBinding.Wheel) { return isWheelTaken ? 0 : State.Wheel; }

      var position = binding.Axis is { } axis
        ? taken.Contains(axis) ? 0 : State.Read(axis)
        : GetDirection(action, binding.Negative, binding.Positive);
      return position * binding.Speed * duration;
    }

    Vector2 ReadStick(StickAction action, StickBinding binding) {
      if (binding.Source is { } stick) {
        return taken.Overlaps(GetAxes(stick)) ? Vector2.Zero :
          stick == GamepadStick.Left ? State.LeftStick : State.RightStick;
      }

      var direction = new Vector2(GetDirection(action, binding.Left, binding.Right),
        GetDirection(action, binding.Down, binding.Up));
      return direction == Vector2.Zero ? direction : Vector2.Normalize(direction);
    }
  }

  private int GetDirection(InputAction action, ButtonBinding? negative, ButtonBinding? positive)
    => (IsHeld(action, positive) ? 1 : 0) - (IsHeld(action, negative) ? 1 : 0);

  private static GamepadAxis[] GetAxes(GamepadStick? stick)
    => stick switch {
      GamepadStick.Left => [GamepadAxis.LeftX, GamepadAxis.LeftY],
      GamepadStick.Right => [GamepadAxis.RightX, GamepadAxis.RightY],
      var _ => []
    };
}
