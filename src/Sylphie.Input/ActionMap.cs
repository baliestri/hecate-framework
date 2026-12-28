// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Sylphie.Input;

/// <summary>Actions that are available at the same time, such as the ones of a screen.</summary>
public sealed class ActionMap {
  private readonly List<InputAction> _actions = [];

  /// <summary>Creates a map without actions.</summary>
  /// <param name="name">Name in the files of the players, unique in the game.</param>
  public ActionMap(string name) {
    Verify(name);
    Name = name;
  }

  /// <summary>Name in the files of the players.</summary>
  public string Name { get; }

  /// <summary>Actions in the order in which they were declared.</summary>
  public IReadOnlyList<InputAction> Actions => _actions;

  /// <summary>Declares an action that any of the given bindings triggers.</summary>
  /// <exception cref="ArgumentException">The name is not valid or is already used in this map.</exception>
  public ButtonAction Button(string name, params ReadOnlySpan<ButtonBinding> bindings)
    => Add(new ButtonAction(this, name, bindings.ToArray()));

  /// <summary>Declares an action that any of the given bindings changes.</summary>
  /// <exception cref="ArgumentException">The name is not valid or is already used in this map.</exception>
  public AxisAction Axis(string name, params ReadOnlySpan<AxisBinding> bindings)
    => Add(new AxisAction(this, name, bindings.ToArray()));

  /// <summary>Declares an action that any of the given bindings directs.</summary>
  /// <exception cref="ArgumentException">The name is not valid or is already used in this map.</exception>
  public StickAction Stick(string name, params ReadOnlySpan<StickBinding> bindings)
    => Add(new StickAction(this, name, bindings.ToArray()));

  private T Add<T>(T action) where T : InputAction {
    Verify(action.Name);
    if (_actions.Exists(other => string.Equals(other.Name, action.Name, StringComparison.Ordinal))) {
      throw new ArgumentException($"The map already has the action '{action}'.", nameof(action));
    }

    _actions.Add(action);
    return action;
  }

  private static void Verify(string name) {
    ArgumentException.ThrowIfNullOrWhiteSpace(name);
    if (name.Contains('/', StringComparison.Ordinal)) {
      throw new ArgumentException("A slash separates the map from the action.", nameof(name));
    }
  }
}
