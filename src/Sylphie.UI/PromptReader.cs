// Copyright (c) Bruno Sales <me@baliestri.dev>. All rights reserved.
// See the LICENSE file in the repository root for full license text.

using Sylphie.Input;

namespace Sylphie.UI;

/// <summary>Turns the bindings of an action into the parts to show.</summary>
internal static class PromptReader {
  private readonly static Modifiers[] _modifiers = [Modifiers.Control, Modifiers.Shift, Modifiers.Alt];

  /// <summary>Returns what to press for an action, or nothing.</summary>
  /// <param name="state">What the commands depend on.</param>
  /// <param name="action">Action of the player.</param>
  /// <param name="device">Device to show with all its bindings, or null for the first one of the device in use.</param>
  internal static List<PromptPiece> Read(PromptState state, InputAction action, InputDevice? device) {
    var pieces = new List<PromptPiece>();
    if (!state.TryGetPlayer(out var player)) { return pieces; }

    var bindings = device is { } fixedDevice
      ? ReadAll(state, player, action, fixedDevice)
      : [ReadFirst(state, player, action)];
    var shown = new List<PromptPiece[]>();
    foreach (var binding in bindings) {
      // Two keys may have the same name, such as the ones of Enter.
      if (binding.Length == 0 ||
          shown.Exists(other => other.AsSpan().SequenceEqual(binding))) { continue; }

      if (shown.Count > 0) { pieces.Add(new PromptPiece(null, "/")); }

      pieces.AddRange(binding);
      shown.Add(binding);
    }

    return pieces;
  }

  private static PromptPiece[] ReadFirst(PromptState state, PlayerInput player, InputAction action)
    => action switch {
      ButtonAction button when player.GetBinding(button) is { } binding => [.. ReadButton(state, binding)],
      AxisAction axis when player.GetBinding(axis) is { } binding => [.. ReadAxis(state, binding)],
      StickAction stick when player.GetBinding(stick) is { } binding => [.. ReadStick(state, binding)],
      var _ => []
    };

  private static IEnumerable<PromptPiece[]> ReadAll(PromptState state, PlayerInput player, InputAction action,
    InputDevice device)
    => action switch {
      ButtonAction button => player.Bindings.Get(button).Where(binding => binding.Device == device)
        .Select(binding => ReadButton(state, binding).ToArray()),
      AxisAction axis => player.Bindings.Get(axis).Where(binding => binding.Uses(device))
        .Select(binding => ReadAxis(state, binding).ToArray()),
      StickAction stick => player.Bindings.Get(stick).Where(binding => binding.Uses(device))
        .Select(binding => ReadStick(state, binding).ToArray()),
      var _ => []
    };

  private static IEnumerable<PromptPiece> ReadAxis(PromptState state, AxisBinding binding) {
    if (binding is { Negative: { } negative, Positive: { } positive }) {
      return ReadButton(state, negative).Concat(ReadButton(state, positive));
    }

    var settings = state.Settings!;
    if (binding.Axis is not { } axis) { return [new PromptPiece(settings.Key, "Wheel", state.Symbols.Wheel)]; }

    return PromptSymbols.GetTrigger(axis) is { } trigger
      ? ReadButton(state, trigger)
      : [
        new PromptPiece(settings.Button,
          GetName(axis is GamepadAxis.LeftX or GamepadAxis.LeftY ? GamepadStick.Left : GamepadStick.Right),
          state.Symbols.Find(axis, state.Family))
      ];
  }

  private static IEnumerable<PromptPiece> ReadStick(PromptState state, StickBinding binding)
    => binding.Source is { } stick
      ? [new PromptPiece(state.Settings!.Button, GetName(stick), state.Symbols.Find(stick, state.Family))]
      // In the order of W, A, S, and D.
      : new[] { binding.Up, binding.Left, binding.Down, binding.Right }.OfType<ButtonBinding>()
        .SelectMany(button => ReadButton(state, button));

  private static IEnumerable<PromptPiece> ReadButton(PromptState state, ButtonBinding binding) {
    var settings = state.Settings!;
    foreach (var modifier in _modifiers)
      if (binding.Modifiers.HasFlag(modifier)) {
        yield return new PromptPiece(settings.Key, settings.GetModifierLabel(modifier),
          state.Symbols.Find(GetKey(modifier), state.Family));
        yield return new PromptPiece(null, "+");
      }

    var button = binding with { Modifiers = Modifiers.None };
    yield return new PromptPiece(button.GamepadButton is null ? settings.Key : settings.Button,
      settings.GetLabel(button, state.Family), state.Symbols.Find(button, state.Family));
  }

  private static Key GetKey(Modifiers modifier)
    => modifier switch {
      Modifiers.Control => Key.LeftControl,
      Modifiers.Shift => Key.LeftShift,
      var _ => Key.LeftAlt
    };

  private static string GetName(GamepadStick stick)
    => stick == GamepadStick.Left ? "Left stick" : "Right stick";
}
