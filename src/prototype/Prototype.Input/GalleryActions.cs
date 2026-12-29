// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Globalization;
using Sylphie.Input;

namespace Prototype.Input;

/// <summary>One action for each thing that can be bound. They only exist to be shown, so no player has their map.</summary>
public static class GalleryActions {
  private readonly static ActionMap _map = new("Gallery");

  /// <summary>Everything that the framework knows, in the order of the screen.</summary>
  public static IReadOnlyList<PromptGroup> Groups { get; } = [
    CreateKeys("Letters", Key.A, Key.Z, 13), CreateKeys("Digits", Key.Digit0, Key.Digit9, 10),
    CreateKeys("Functions", Key.F1, Key.F12, 12), CreateKeys("Arrows", Key.Up, Key.Right, 4),
    CreateKeys("Editing", Key.Enter, Key.PageDown, 6), CreateKeys("Punctuation", Key.Grave, Key.IntlRo, 13),
    CreateKeys("Modifiers", Key.LeftShift, Key.Menu, 5), CreateKeys("Locks", Key.CapsLock, Key.Pause, 5),
    CreateKeys("Numpad", Key.Numpad0, Key.NumpadEnter, 6),
    new("Mouse", InputDevice.KeyboardAndMouse, [
      [.. Enum.GetValues<PointerButton>().Select(button => Add(button)), _map.Axis(NextName(), AxisBinding.Wheel)]
    ]),
    new("Together", InputDevice.KeyboardAndMouse, [
      [
        Add(Key.S.With(Modifiers.Control | Modifiers.Shift | Modifiers.Alt)), Add(Key.Space, PointerButton.Left),
        _map.Stick(NextName(), StickBinding.Buttons(Key.W, Key.S, Key.A, Key.D))
      ]
    ]),
    CreateButtons("Right side", GamepadButton.South, GamepadButton.East, GamepadButton.West, GamepadButton.North),
    CreateButtons("Directional pad", GamepadButton.DpadUp, GamepadButton.DpadDown, GamepadButton.DpadLeft,
      GamepadButton.DpadRight),
    CreateButtons("Front", GamepadButton.LeftShoulder, GamepadButton.RightShoulder, GamepadButton.LeftTrigger,
      GamepadButton.RightTrigger),
    CreateButtons("Middle", GamepadButton.Back, GamepadButton.Start),
    CreateStick("Left stick", GamepadStick.Left, GamepadAxis.LeftX, GamepadAxis.LeftY, GamepadButton.LeftStick),
    CreateStick("Right stick", GamepadStick.Right, GamepadAxis.RightX, GamepadAxis.RightY, GamepadButton.RightStick),
    new("Paddles", InputDevice.Gamepad, [
      [Add(GamepadButton.LeftPaddle1), Add(GamepadButton.RightPaddle1)],
      [Add(GamepadButton.LeftPaddle2), Add(GamepadButton.RightPaddle2)]
    ]),
    new("Together", InputDevice.Gamepad, [
      [Add(GamepadButton.South, GamepadButton.RightTrigger)],
      [
        _map.Stick(NextName(),
          StickBinding.Buttons(GamepadButton.DpadUp, GamepadButton.DpadDown, GamepadButton.DpadLeft,
            GamepadButton.DpadRight), StickBinding.Stick(GamepadStick.Left))
      ]
    ])
  ];

  /// <summary>Some of each kind, to compare their sizes.</summary>
  public static IReadOnlyList<InputAction> Samples { get; } = [
    Add(Key.E, GamepadButton.South), Add(Key.LeftShift, GamepadButton.North),
    Add(Key.Space, GamepadButton.LeftShoulder),
    Add(Key.PageDown, GamepadButton.LeftTrigger), Add(Key.F12, GamepadButton.RightTrigger),
    Add(Key.Up, GamepadButton.DpadUp), Add(Key.Left, GamepadButton.DpadLeft),
    _map.Stick(NextName(), StickBinding.Stick(GamepadStick.Left)),
    _map.Axis(NextName(), AxisBinding.Wheel, AxisBinding.Gamepad(GamepadAxis.RightX, 1)),
    Add(PointerButton.Left, GamepadButton.LeftStick), Add(PointerButton.Middle, GamepadButton.LeftPaddle1),
    Add(PointerButton.Back, GamepadButton.Start), Add(Key.C.With(Modifiers.Control))
  ];

  private static PromptGroup CreateKeys(string name, Key first, Key last, int columns)
    => new(name, InputDevice.KeyboardAndMouse, [
      .. Enum.GetValues<Key>().Where(key => key >= first && key <= last).Select(key => Add(key)).Chunk(columns)
    ]);

  private static PromptGroup CreateButtons(string name, params IEnumerable<GamepadButton> buttons)
    => new(name, InputDevice.Gamepad, [[.. buttons.Select(button => Add(button))]]);

  private static PromptGroup CreateStick(string name, GamepadStick stick, GamepadAxis x, GamepadAxis y,
    GamepadButton click)
    => new(name, InputDevice.Gamepad, [
      [
        _map.Stick(NextName(), StickBinding.Stick(stick)), _map.Axis(NextName(), AxisBinding.Gamepad(x, 1)),
        _map.Axis(NextName(), AxisBinding.Gamepad(y, 1)), Add(click)
      ]
    ]);

  private static InputAction Add(params ReadOnlySpan<ButtonBinding> bindings)
    => _map.Button(NextName(), bindings);

  /// <summary>The names appear nowhere, but have to be different.</summary>
  private static string NextName()
    => _map.Actions.Count.ToString(CultureInfo.InvariantCulture);
}
