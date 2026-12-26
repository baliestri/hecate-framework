// Copyright (c) Bruno Sales <me@baliestri.dev>. All rights reserved.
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
  private ActionMap[] _active = [];
  private BindingCapture? _capture;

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
    Captured = null;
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

    UpdateAxes(seconds);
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

  /// <summary>Waits for the next button, which appears in <see cref="Captured" />. Esc cancels.</summary>
  public void StartCapture(ButtonAction action) {
    ArgumentNullException.ThrowIfNull(action);
    _capture = new BindingCapture(action);
  }

  /// <summary>Stops waiting for a button.</summary>
  public void CancelCapture()
    => _capture = null;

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

  private void UpdateAxes(float seconds) {
    var isWheelFree = true;
    foreach (var map in _active.Reverse()) {
      var usesWheel = false;
      foreach (var action in map.Actions.OfType<AxisAction>()) {
        var strongest = 0f;
        foreach (var binding in Bindings.Get(action)) {
          var isWheel = binding == AxisBinding.Wheel;
          usesWheel |= isWheel;
          var direction = (IsHeld(action, binding.Positive) ? 1 : 0) - (IsHeld(action, binding.Negative) ? 1 : 0);
          var value = !isWheel ? direction * binding.Speed * seconds : isWheelFree ? State.Wheel : 0;
          if (MathF.Abs(value) > MathF.Abs(strongest)) { strongest = value; }
        }

        _axes[action] = strongest;
      }

      isWheelFree &= !usesWheel;
    }
  }
}
