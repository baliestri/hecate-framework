// Copyright (c) Bruno Sales <me@baliestri.dev>. All rights reserved.
// See the LICENSE file in the repository root for full license text.

using System.Collections.Immutable;
using Sylphie.Input;

namespace Sylphie.UI;

/// <summary>Drawings that represent the keys, the mouse, and the buttons of each family of controllers.</summary>
/// <remarks>
///   It never changes: <see cref="With(Key,InputSymbol?)" /> and the others return another set. What has no symbol
///   appears by its name.
/// </remarks>
public sealed class PromptSymbols {
  private readonly ImmutableDictionary<(GamepadFamily Family, GamepadAxis Axis), InputSymbol> _axes;
  private readonly ImmutableDictionary<(GamepadFamily Family, ButtonBinding Button), InputSymbol> _buttons;
  private readonly ImmutableDictionary<(GamepadFamily Family, GamepadStick Stick), InputSymbol> _sticks;

  private PromptSymbols(ImmutableDictionary<(GamepadFamily Family, ButtonBinding Button), InputSymbol> buttons,
    ImmutableDictionary<(GamepadFamily Family, GamepadStick Stick), InputSymbol> sticks,
    ImmutableDictionary<(GamepadFamily Family, GamepadAxis Axis), InputSymbol> axes, InputSymbol? wheel) {
    (_buttons, _sticks, _axes, Wheel) = (buttons, sticks, axes, wheel);
    Images = [
      .. buttons.Values.Concat(sticks.Values).Concat(axes.Values).Append(wheel).OfType<InputSymbol>()
        .Select(symbol => symbol.Image).Distinct()
    ];
  }

  /// <summary>Set without any symbol, where everything appears by its name.</summary>
  public static PromptSymbols Empty { get; } = new(
    ImmutableDictionary<(GamepadFamily Family, ButtonBinding Button), InputSymbol>.Empty,
    ImmutableDictionary<(GamepadFamily Family, GamepadStick Stick), InputSymbol>.Empty,
    ImmutableDictionary<(GamepadFamily Family, GamepadAxis Axis), InputSymbol>.Empty, null);

  /// <summary>
  ///   Symbols of the framework, for what is not usually written on the keys and buttons. They are the usual ones of a
  ///   family, and not of each model.
  /// </summary>
  public static PromptSymbols Default { get; } = CreateDefault();

  /// <summary>Every image used, to give to the <see cref="Atlas" />.</summary>
  public IReadOnlyList<ImageFile> Images { get; }

  internal InputSymbol? Wheel { get; }

  /// <summary>Returns the set with another symbol for a key, or without one when it is null.</summary>
  public PromptSymbols With(Key key, InputSymbol? symbol)
    => With(GamepadFamily.Generic, new ButtonBinding(key), symbol);

  /// <summary>Returns the set with another symbol for a button of the mouse, or without one when it is null.</summary>
  public PromptSymbols With(PointerButton button, InputSymbol? symbol)
    => With(GamepadFamily.Generic, new ButtonBinding(button), symbol);

  /// <summary>Returns the set with another symbol for a button of a controller, or without one when it is null.</summary>
  public PromptSymbols With(GamepadFamily family, GamepadButton button, InputSymbol? symbol)
    => With(family, new ButtonBinding(button), symbol);

  /// <summary>Returns the set with another symbol for a stick in any direction, or without one when it is null.</summary>
  public PromptSymbols With(GamepadFamily family, GamepadStick stick, InputSymbol? symbol)
    => new(_buttons, Set(_sticks, (family, stick), symbol), _axes, Wheel);

  /// <summary>Returns the set with another symbol for one axis, or without one when it is null.</summary>
  /// <remarks>A trigger has the same symbol as an axis and as a button.</remarks>
  public PromptSymbols With(GamepadFamily family, GamepadAxis axis, InputSymbol? symbol)
    => GetTrigger(axis) is { } trigger
      ? With(family, trigger, symbol)
      : new PromptSymbols(_buttons, _sticks, Set(_axes, (family, axis), symbol), Wheel);

  /// <summary>Returns the set with another symbol for the wheel of the mouse, or without one when it is null.</summary>
  public PromptSymbols WithWheel(InputSymbol? symbol)
    => new(_buttons, _sticks, _axes, symbol);

  /// <summary>Returns the button that a trigger also is, or null for a stick.</summary>
  internal static GamepadButton? GetTrigger(GamepadAxis axis)
    => axis switch {
      GamepadAxis.LeftTrigger => GamepadButton.LeftTrigger,
      GamepadAxis.RightTrigger => GamepadButton.RightTrigger,
      var _ => null
    };

  /// <summary>Returns the symbol of a key or a button without modifiers, or null.</summary>
  internal InputSymbol? Find(ButtonBinding button, GamepadFamily family)
    => _buttons.GetValueOrDefault((button.GamepadButton is null ? GamepadFamily.Generic : family, button));

  internal InputSymbol? Find(GamepadStick stick, GamepadFamily family)
    => _sticks.GetValueOrDefault((family, stick));

  internal InputSymbol? Find(GamepadAxis axis, GamepadFamily family)
    => _axes.GetValueOrDefault((family, axis));

  private PromptSymbols With(GamepadFamily family, ButtonBinding button, InputSymbol? symbol)
    => new(Set(_buttons, (family, button), symbol), _sticks, _axes, Wheel);

  private static ImmutableDictionary<TKey, InputSymbol> Set<TKey>(ImmutableDictionary<TKey, InputSymbol> symbols,
    TKey key, InputSymbol? symbol) where TKey : notnull
    => symbol is null ? symbols.Remove(key) : symbols.SetItem(key, symbol);

  private static PromptSymbols CreateDefault() {
    var set = Empty.With(Key.Up, Load("ArrowUp")).With(Key.Down, Load("ArrowDown")).With(Key.Left, Load("ArrowLeft"))
      .With(Key.Right, Load("ArrowRight")).With(PointerButton.Left, Load("MouseLeft"))
      .With(PointerButton.Right, Load("MouseRight")).With(PointerButton.Middle, Load("MouseMiddle"))
      .WithWheel(Load("MouseWheel"));
    foreach (var family in Enum.GetValues<GamepadFamily>())
      set = set.With(family, GamepadButton.DpadUp, Load("DpadUp"))
        .With(family, GamepadButton.DpadDown, Load("DpadDown")).With(family, GamepadButton.DpadLeft, Load("DpadLeft"))
        .With(family, GamepadButton.DpadRight, Load("DpadRight"))
        .With(family, GamepadStick.Left, Load("LeftStick")).With(family, GamepadStick.Right, Load("RightStick"))
        .With(family, GamepadAxis.LeftX, Load("LeftStickX")).With(family, GamepadAxis.LeftY, Load("LeftStickY"))
        .With(family, GamepadAxis.RightX, Load("RightStickX")).With(family, GamepadAxis.RightY, Load("RightStickY"));

    return set.With(GamepadFamily.PlayStation, GamepadButton.South, Load("Cross"))
      .With(GamepadFamily.PlayStation, GamepadButton.East, Load("Circle"))
      .With(GamepadFamily.PlayStation, GamepadButton.West, Load("Square"))
      .With(GamepadFamily.PlayStation, GamepadButton.North, Load("Triangle"))
      .With(GamepadFamily.Generic, GamepadButton.South, Load("FaceSouth"))
      .With(GamepadFamily.Generic, GamepadButton.East, Load("FaceEast"))
      .With(GamepadFamily.Generic, GamepadButton.West, Load("FaceWest"))
      .With(GamepadFamily.Generic, GamepadButton.North, Load("FaceNorth"));
  }

  private static InputSymbol Load(string name)
    => new(new ImageFile(Path.Combine("Symbols", $"{name}.png")), true);
}
