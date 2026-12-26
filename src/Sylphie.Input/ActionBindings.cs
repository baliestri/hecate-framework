// Copyright (c) Bruno Sales <me@baliestri.dev>. All rights reserved.
// See the LICENSE file in the repository root for full license text.

namespace Sylphie.Input;

/// <summary>Bindings of every action of a player, with the changes that the player made.</summary>
public sealed class ActionBindings {
  private readonly Dictionary<AxisAction, AxisBinding[]> _axes = [];
  private readonly Dictionary<ButtonAction, ButtonBinding[]> _buttons = [];
  private readonly ActionMap[] _maps;

  internal ActionBindings(ActionMap[] maps) {
    _maps = maps;
    if (maps.GroupBy(map => map.Name, StringComparer.Ordinal).FirstOrDefault(group => group.Count() > 1) is { } same) {
      throw new ArgumentException($"There are two maps named '{same.Key}'.", nameof(maps));
    }
  }

  /// <summary>Returns the current bindings of an action.</summary>
  public IReadOnlyList<ButtonBinding> Get(ButtonAction action) {
    ArgumentNullException.ThrowIfNull(action);
    return _buttons.GetValueOrDefault(action) ?? action.Defaults;
  }

  /// <summary>Returns the current bindings of an action.</summary>
  public IReadOnlyList<AxisBinding> Get(AxisAction action) {
    ArgumentNullException.ThrowIfNull(action);
    return _axes.GetValueOrDefault(action) ?? action.Defaults;
  }

  /// <summary>Replaces the bindings of an action. Other button actions of the same map lose the ones it takes.</summary>
  public void Bind(ButtonAction action, params ReadOnlySpan<ButtonBinding> bindings) {
    Verify(action);
    var taken = bindings.ToArray();
    foreach (var other in action.Map.Actions.OfType<ButtonAction>()) {
      if (other == action) { continue; }

      var current = Get(other);
      if (current.Any(taken.Contains)) { _buttons[other] = [.. current.Except(taken)]; }
    }

    _buttons[action] = taken;
  }

  /// <summary>Replaces the bindings of an action.</summary>
  public void Bind(AxisAction action, params ReadOnlySpan<AxisBinding> bindings) {
    Verify(action);
    _axes[action] = bindings.ToArray();
  }

  internal IEnumerable<ButtonBinding> GetButtons(InputAction action)
    => action switch {
      ButtonAction button => Get(button),
      AxisAction axis => Get(axis)
        .SelectMany(IEnumerable<ButtonBinding?> (binding) => [binding.Negative, binding.Positive])
        .OfType<ButtonBinding>(),
      var _ => []
    };

  internal bool Contains(ActionMap map)
    => _maps.Contains(map);

  private void Verify(InputAction action) {
    ArgumentNullException.ThrowIfNull(action);
    if (!Contains(action.Map)) {
      throw new ArgumentException($"The player has no map '{action.Map.Name}'.", nameof(action));
    }
  }
}
