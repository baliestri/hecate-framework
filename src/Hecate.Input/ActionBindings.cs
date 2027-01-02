// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Text.Json;
using System.Text.Json.Serialization;

namespace Hecate.Input;

/// <summary>Bindings of every action of a player, with the changes that the player made.</summary>
public sealed partial class ActionBindings {
  private const int VERSION = 1;

  private readonly Dictionary<AxisAction, AxisBinding[]> _axes = [];
  private readonly Dictionary<ButtonAction, ButtonBinding[]> _buttons = [];
  private readonly ActionMap[] _maps;
  private readonly Dictionary<StickAction, StickBinding[]> _sticks = [];

  internal ActionBindings(ActionMap[] maps) {
    _maps = maps;
    if (maps.GroupBy(map => map.Name, StringComparer.Ordinal).FirstOrDefault(group => group.Count() > 1) is { } same) {
      throw new ArgumentException($"There are two maps named '{same.Key}'.", nameof(maps));
    }
  }

  /// <summary>Changes with the bindings of any action, for who shows them and needs to know when to read them again.</summary>
  public int Revision { get; private set; }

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

  /// <summary>Returns the current bindings of an action.</summary>
  public IReadOnlyList<StickBinding> Get(StickAction action) {
    ArgumentNullException.ThrowIfNull(action);
    return _sticks.GetValueOrDefault(action) ?? action.Defaults;
  }

  /// <summary>Replaces the bindings of an action in the devices of the given ones, and keeps the others.</summary>
  /// <remarks>Other button actions of the same map lose the ones it takes.</remarks>
  public void Bind(ButtonAction action, params ReadOnlySpan<ButtonBinding> bindings) {
    Verify(action);
    if (bindings.IsEmpty) {
      throw new ArgumentException("Use Unbind to leave an action without bindings.", nameof(bindings));
    }

    var taken = bindings.ToArray();
    foreach (var other in action.Map.Actions.OfType<ButtonAction>()) {
      if (other == action) { continue; }

      var current = Get(other);
      if (current.Any(taken.Contains)) { _buttons[other] = [.. current.Except(taken)]; }
    }

    _buttons[action] =
      [.. Get(action).Where(kept => !Array.Exists(taken, binding => binding.Device == kept.Device)), .. taken];
    Revision++;
  }

  /// <summary>Leaves an action without bindings in a device.</summary>
  public void Unbind(ButtonAction action, InputDevice device) {
    Verify(action);
    _buttons[action] = [.. Get(action).Where(binding => binding.Device != device)];
    Revision++;
  }

  /// <summary>Replaces the bindings of an action. <see cref="Save" /> does not include them.</summary>
  public void Bind(AxisAction action, params ReadOnlySpan<AxisBinding> bindings) {
    Verify(action);
    _axes[action] = bindings.ToArray();
    Revision++;
  }

  /// <summary>Replaces the bindings of an action. <see cref="Save" /> does not include them.</summary>
  public void Bind(StickAction action, params ReadOnlySpan<StickBinding> bindings) {
    Verify(action);
    _sticks[action] = bindings.ToArray();
    Revision++;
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
    else if (action is StickAction stick) { _sticks.Remove(stick); }

    Revision++;
  }

  /// <summary>Gives every action its default bindings.</summary>
  public void ResetAll() {
    _buttons.Clear();
    _axes.Clear();
    _sticks.Clear();
    Revision++;
  }

  /// <summary>Returns, as JSON, the button actions that differ from the defaults.</summary>
  public string Save() {
    var changed = _buttons.Keys
      .Select(action => (Name: action.ToString(),
        Saved: new SavedAction(GetChanged(action, InputDevice.KeyboardAndMouse),
          GetChanged(action, InputDevice.Gamepad))))
      .Where(pair => pair.Saved != new SavedAction(null, null)).OrderBy(pair => pair.Name, StringComparer.Ordinal)
      .ToDictionary(pair => pair.Name, SavedAction? (pair) => pair.Saved, StringComparer.Ordinal);
    return JsonSerializer.Serialize(new SavedBindings(VERSION, changed), SavedContext.Default.SavedBindings);
  }

  /// <summary>Replaces every change by the ones of a text from <see cref="Save" />.</summary>
  /// <remarks>Ignores actions and buttons that no longer exist.</remarks>
  /// <exception cref="FormatException">The text is not valid. The current bindings stay as they were.</exception>
  public void Load(string text) {
    var saved = Read(text);
    ResetAll();
    foreach (var action in _maps.SelectMany(map => map.Actions).OfType<ButtonAction>()) {
      if (saved.GetValueOrDefault(action.ToString()) is not { } choice) { continue; }

      _buttons[action] = [
        .. Choose(action, InputDevice.KeyboardAndMouse, choice.Keyboard),
        .. Choose(action, InputDevice.Gamepad, choice.Gamepad)
      ];
    }
  }

  internal IEnumerable<ButtonBinding> GetButtons(InputAction action)
    => action switch {
      ButtonAction button => Get(button),
      AxisAction axis => Get(axis)
        .SelectMany(IEnumerable<ButtonBinding?> (binding) => [binding.Negative, binding.Positive])
        .OfType<ButtonBinding>(),
      StickAction stick => Get(stick).SelectMany(IEnumerable<ButtonBinding?> (binding)
        => [binding.Up, binding.Down, binding.Left, binding.Right]).OfType<ButtonBinding>(),
      var _ => []
    };

  /// <summary>Whether the player was created with a map.</summary>
  public bool Contains(ActionMap map)
    => _maps.Contains(map);

  private void Verify(InputAction action) {
    ArgumentNullException.ThrowIfNull(action);
    if (!Contains(action.Map)) {
      throw new ArgumentException($"The player has no map '{action.Map.Name}'.", nameof(action));
    }
  }

  /// <summary>Returns the names of the bindings in a device, or null when they are the default ones.</summary>
  private string[]? GetChanged(ButtonAction action, InputDevice device) {
    var current = Get(action).Where(binding => binding.Device == device).ToArray();
    return current.SequenceEqual(action.Defaults.Where(binding => binding.Device == device))
      ? null
      : [.. current.Select(binding => binding.ToString())];
  }

  private static IEnumerable<ButtonBinding> Choose(ButtonAction action, InputDevice device,
    IReadOnlyList<string?>? names) {
    var known = (names ?? [])
      .Select(name
        => name is not null && ButtonBinding.TryParse(name, out var binding) ? binding : (ButtonBinding?)null)
      .OfType<ButtonBinding>().Where(binding => binding.Device == device).ToArray();
    // An empty list is a choice, but one where nothing is known is not.
    return known.Length > 0 || names?.Count == 0
      ? known
      : action.Defaults.Where(binding => binding.Device == device);
  }

  private static IReadOnlyDictionary<string, SavedAction?> Read(string text) {
    ArgumentNullException.ThrowIfNull(text);
    try {
      var saved = JsonSerializer.Deserialize(text, SavedContext.Default.SavedBindings);
      return saved is { Version: VERSION, Bindings: { } bindings }
        ? bindings
        : throw new FormatException($"The bindings are not in version {VERSION} of the format.");
    }
    catch (JsonException error) { throw new FormatException($"The bindings are not valid: {error.Message}", error); }
  }

  private sealed record SavedBindings(int Version, IReadOnlyDictionary<string, SavedAction?>? Bindings);

  private sealed record SavedAction(IReadOnlyList<string?>? Keyboard, IReadOnlyList<string?>? Gamepad);

  /// <summary>Has the code that reads and writes the JSON, made by the compiler because Native AOT cannot make it.</summary>
  [JsonSourceGenerationOptions(JsonSerializerDefaults.Web, WriteIndented = true,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
  [JsonSerializable(typeof(SavedBindings))]
  private sealed partial class SavedContext : JsonSerializerContext;
}
