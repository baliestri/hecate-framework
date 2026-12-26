// Copyright (c) Bruno Sales <me@baliestri.dev>. All rights reserved.
// See the LICENSE file in the repository root for full license text.

using System.Text.Json;

namespace Sylphie.Input;

/// <summary>Bindings of every action of a player, with the changes that the player made.</summary>
public sealed class ActionBindings {
  private const int VERSION = 1;
  private readonly static JsonSerializerOptions _json = new(JsonSerializerDefaults.Web) { WriteIndented = true };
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

  /// <summary>Replaces the bindings of an action. <see cref="Save" /> does not include them.</summary>
  public void Bind(AxisAction action, params ReadOnlySpan<AxisBinding> bindings) {
    Verify(action);
    _axes[action] = bindings.ToArray();
  }

  /// <summary>Returns another action of the same map that uses a binding, or null.</summary>
  public InputAction? FindConflict(InputAction action, ButtonBinding binding) {
    ArgumentNullException.ThrowIfNull(action);
    return action.Map.Actions.FirstOrDefault(other => other != action && GetButtons(other).Contains(binding));
  }

  /// <summary>Gives an action its default bindings.</summary>
  public void Reset(InputAction action) {
    if (action is ButtonAction button) { _buttons.Remove(button); }
    else if (action is AxisAction axis) { _axes.Remove(axis); }
  }

  /// <summary>Gives every action its default bindings.</summary>
  public void ResetAll() {
    _buttons.Clear();
    _axes.Clear();
  }

  /// <summary>Returns, as JSON, the button actions that differ from the defaults.</summary>
  public string Save() {
    var changed = _buttons.Where(pair => !pair.Key.Defaults.SequenceEqual(pair.Value))
      .OrderBy(pair => pair.Key.ToString(), StringComparer.Ordinal).ToDictionary(pair => pair.Key.ToString(),
        SavedAction? (pair) => new SavedAction([.. pair.Value.Select(binding => binding.ToString())]),
        StringComparer.Ordinal);
    return JsonSerializer.Serialize(new SavedBindings(VERSION, changed), _json);
  }

  /// <summary>Replaces every change by the ones of a text from <see cref="Save" />.</summary>
  /// <remarks>Ignores actions and buttons that no longer exist.</remarks>
  /// <exception cref="FormatException">The text is not valid. The current bindings stay as they were.</exception>
  public void Load(string text) {
    var saved = Read(text);
    ResetAll();
    foreach (var action in _maps.SelectMany(map => map.Actions).OfType<ButtonAction>()) {
      if (saved.GetValueOrDefault(action.ToString())?.Keyboard is not { } names) { continue; }

      ButtonBinding[] known = [
        .. names.Select(name
            => name is not null && ButtonBinding.TryParse(name, out var binding) ? binding : (ButtonBinding?)null)
          .OfType<ButtonBinding>()
      ];
      // An empty list is a choice, but one where nothing is known is not.
      if (known.Length > 0 ||
          names.Count == 0) { _buttons[action] = known; }
    }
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

  private static IReadOnlyDictionary<string, SavedAction?> Read(string text) {
    ArgumentNullException.ThrowIfNull(text);
    try {
      return JsonSerializer.Deserialize<SavedBindings>(text, _json) is { Version: VERSION, Bindings: { } bindings }
        ? bindings
        : throw new FormatException($"The bindings are not in version {VERSION} of the format.");
    }
    catch (JsonException error) { throw new FormatException($"The bindings are not valid: {error.Message}", error); }
  }

  private sealed record SavedBindings(int Version, IReadOnlyDictionary<string, SavedAction?>? Bindings);

  private sealed record SavedAction(IReadOnlyList<string?>? Keyboard);
}
