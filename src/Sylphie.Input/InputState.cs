// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Diagnostics.CodeAnalysis;
using System.Numerics;

namespace Sylphie.Input;

/// <summary>Input of one frame. The platform writes it; everything else only reads.</summary>
public sealed class InputState {
  /// <summary>How far the pointer moves with a button down before it is a drag, in units of the window.</summary>
  [SuppressMessage("ReSharper", "MemberCanBePrivate.Global",
    Justification = "Public for the game, which can tell a drag by the same distance.")]
  public const float DRAG_DISTANCE = 4;

  private const float DEAD_ZONE = 0.2f;
  private const float TRIGGER_PRESS = 0.5f;
  private const float TRIGGER_RELEASE = 0.4f;

  private readonly float[] _axes = new float[Enum.GetValues<GamepadAxis>().Length];
  private readonly HashSet<PointerButton> _doubleClicked = [];
  private readonly Dictionary<PointerButton, Drag> _drags = [];
  private readonly HashSet<PointerButton> _dropped = [];
  private readonly ButtonSet<GamepadButton> _gamepadButtons = new();
  private readonly ButtonSet<Key> _keys = new();
  private readonly ButtonSet<PointerButton> _pointerButtons = new();
  private readonly HashSet<Key> _typed = [];
  private Vector2 _movement;
  private Vector2? _position;

  /// <summary>Pointer position, from (0, 0) at the top left of the window to (1, 1) at the bottom right.</summary>
  public Vector2 Pointer { get; private set; }

  /// <summary>How much <see cref="Pointer" /> moved in this frame.</summary>
  public Vector2 PointerDelta { get; private set; }

  /// <summary>Steps of the wheel in this frame, positive when it turns away from the player.</summary>
  public float Wheel { get; private set; }

  /// <summary>Text typed in this frame, while the platform has text input enabled.</summary>
  public string Text { get; private set; } = "";

  /// <summary>Whether there is a controller to use.</summary>
  public bool IsGamepadConnected { get; private set; }

  /// <summary>Brand of the controller, or <see cref="GamepadFamily.Generic" /> without one.</summary>
  public GamepadFamily GamepadFamily { get; private set; }

  /// <summary>Changes when the layout of the keyboard does, so that the names of the keys are read again.</summary>
  public int LayoutRevision { get; private set; }

  /// <summary>Tilt of the left stick, with X to the right, Y to the top, and a length of up to 1.</summary>
  public Vector2 LeftStick => GetStick(GamepadAxis.LeftX, GamepadAxis.LeftY);

  /// <summary>Tilt of the right stick, with X to the right, Y to the top, and a length of up to 1.</summary>
  public Vector2 RightStick => GetStick(GamepadAxis.RightX, GamepadAxis.RightY);

  /// <summary>How far the left trigger is pressed, from 0 to 1.</summary>
  public float LeftTrigger => _axes[(int)GamepadAxis.LeftTrigger];

  /// <summary>How far the right trigger is pressed, from 0 to 1.</summary>
  public float RightTrigger => _axes[(int)GamepadAxis.RightTrigger];

  /// <summary>Modifiers that are down now.</summary>
  public Modifiers Modifiers
    => (IsDown(Key.LeftControl) && !IsAltGrDown || IsDown(Key.RightControl) ? Modifiers.Control : Modifiers.None) |
       (IsDown(Key.LeftShift) || IsDown(Key.RightShift) ? Modifiers.Shift : Modifiers.None) |
       (IsDown(Key.LeftAlt) ? Modifiers.Alt : Modifiers.None);

  /// <summary>Windows may report AltGr as the left Ctrl together with the right Alt.</summary>
  private bool IsAltGrDown => IsDown(Key.RightAlt) || WasPressed(Key.RightAlt);

  internal bool WasGamepadUsed
    => _gamepadButtons.Pressed.Count > 0 || LeftStick != Vector2.Zero || RightStick != Vector2.Zero;

  internal bool WereKeyboardOrMouseUsed
    => _keys.Pressed.Count > 0 || _pointerButtons.Pressed.Count > 0 || Wheel != 0 ||
       _movement.Length() > DRAG_DISTANCE;

  /// <summary>Whether a key is down now.</summary>
  public bool IsDown(Key key)
    => _keys.IsDown(key);

  /// <summary>Whether a button of the pointer is down now.</summary>
  public bool IsDown(PointerButton button)
    => _pointerButtons.IsDown(button);

  /// <summary>Whether a button of the controller is down now.</summary>
  public bool IsDown(GamepadButton button)
    => _gamepadButtons.IsDown(button);

  /// <summary>Whether a key went down in this frame.</summary>
  public bool WasPressed(Key key)
    => _keys.WasPressed(key);

  /// <summary>Whether a button of the pointer went down in this frame.</summary>
  public bool WasPressed(PointerButton button)
    => _pointerButtons.WasPressed(button);

  /// <summary>Whether a button of the controller went down in this frame.</summary>
  public bool WasPressed(GamepadButton button)
    => _gamepadButtons.WasPressed(button);

  /// <summary>Whether the player released a key in this frame.</summary>
  public bool WasReleased(Key key)
    => _keys.WasReleased(key);

  /// <summary>Whether the player released a button of the pointer in this frame.</summary>
  public bool WasReleased(PointerButton button)
    => _pointerButtons.WasReleased(button);

  /// <summary>Whether the player released a button of the controller in this frame.</summary>
  public bool WasReleased(GamepadButton button)
    => _gamepadButtons.WasReleased(button);

  /// <summary>Like <see cref="WasPressed(Key)" />, but also true each time a key that is being held repeats.</summary>
  public bool WasTyped(Key key)
    => _typed.Contains(key);

  /// <summary>Whether the second press of a double click happened in this frame.</summary>
  public bool WasDoubleClicked(PointerButton button)
    => _doubleClicked.Contains(button);

  /// <summary>Whether the pointer is moving something with a button, beyond <see cref="DRAG_DISTANCE" />.</summary>
  public bool IsDragging(PointerButton button)
    => IsDown(button) && _drags.TryGetValue(button, out var drag) && drag.HasMoved;

  /// <summary>Whether the player ended a drag in this frame by releasing the button.</summary>
  public bool WasDropped(PointerButton button)
    => _dropped.Contains(button);

  /// <summary>Returns where a drag began, in the units of <see cref="Pointer" />, until the frame of the drop.</summary>
  public Vector2? GetDragStart(PointerButton button)
    => (IsDragging(button) || WasDropped(button)) && _drags.TryGetValue(button, out var drag) ? drag.Start : null;

  internal bool IsDown(ButtonBinding button)
    => button.Key is { } key ? IsDown(key)
      : button.PointerButton is { } pointer ? IsDown(pointer) : button.GamepadButton is { } gamepad && IsDown(gamepad);

  internal bool WasPressed(ButtonBinding button)
    => button.Key is { } key ? WasPressed(key)
      : button.PointerButton is { } pointer ? WasPressed(pointer)
      : button.GamepadButton is { } gamepad && WasPressed(gamepad);

  internal bool WasReleased(ButtonBinding button)
    => button.Key is { } key ? WasReleased(key)
      : button.PointerButton is { } pointer ? WasReleased(pointer)
      : button.GamepadButton is { } gamepad && WasReleased(gamepad);

  /// <summary>Returns everything that went down in this frame.</summary>
  internal IEnumerable<ButtonBinding> GetPressed()
    => _keys.Pressed.Where(key => key != Key.LeftControl || !IsAltGrDown).Select(key => new ButtonBinding(key))
      .Concat(_pointerButtons.Pressed.Select(button => new ButtonBinding(button)))
      .Concat(_gamepadButtons.Pressed.Select(button => new ButtonBinding(button)));

  /// <summary>Returns the position of an axis, without the dead zone of the sticks.</summary>
  internal float Read(GamepadAxis axis)
    => axis switch {
      GamepadAxis.LeftX => LeftStick.X,
      GamepadAxis.LeftY => LeftStick.Y,
      GamepadAxis.RightX => RightStick.X,
      GamepadAxis.RightY => RightStick.Y,
      var _ => _axes[(int)axis]
    };

  /// <summary>Clears what belongs to a single frame. Call before reading platform events.</summary>
  public void BeginFrame() {
    _keys.BeginFrame();
    _pointerButtons.BeginFrame();
    _gamepadButtons.BeginFrame();
    _typed.Clear();
    _doubleClicked.Clear();
    _dropped.Clear();
    PointerDelta = _movement = Vector2.Zero;
    Wheel = 0;
    Text = "";
  }

  /// <summary>Records that a key went down or up. Going down again without going up is a repetition.</summary>
  public void SetKey(Key key, bool isDown) {
    _keys.Set(key, isDown);
    if (isDown) { _typed.Add(key); }
  }

  /// <summary>Records that a button of the pointer went down or up, where the pointer is now.</summary>
  /// <param name="button">Button that changed.</param>
  /// <param name="isDown">Whether it went down.</param>
  /// <param name="clicks">How many quick presses in a row this one completes.</param>
  public void SetButton(PointerButton button, bool isDown, int clicks = 1) {
    if (isDown) {
      _drags[button] = new Drag(_position ?? Vector2.Zero, Pointer);
      if (clicks == 2) { _doubleClicked.Add(button); }
    }
    else if (IsDragging(button)) { _dropped.Add(button); }

    _pointerButtons.Set(button, isDown);
  }

  /// <summary>Records the position of the pointer.</summary>
  /// <param name="position">Position from the top left of the window, in its units.</param>
  /// <param name="size">Size of the window, in the same units.</param>
  public void MovePointer(Vector2 position, Vector2 size) {
    var pointer = position / size;
    // The first position is not a movement.
    if (_position is { } previous) {
      PointerDelta += pointer - Pointer;
      _movement += position - previous;
    }

    (_position, Pointer) = (position, pointer);
    foreach (var (button, drag) in _drags)
      if (IsDown(button)) { drag.HasMoved |= Vector2.Distance(position, drag.Origin) >= DRAG_DISTANCE; }
  }

  /// <summary>Records that there is another controller to use, or none. It starts with nothing pressed.</summary>
  /// <param name="isConnected">Whether there is a controller.</param>
  /// <param name="family">Brand of the controller, which only matters to show its buttons.</param>
  public void SetGamepad(bool isConnected, GamepadFamily family = GamepadFamily.Generic) {
    IsGamepadConnected = isConnected;
    GamepadFamily = isConnected ? family : GamepadFamily.Generic;
    ReleaseGamepad();
  }

  /// <summary>Records that a button of the controller went down or up. The triggers follow their axes instead.</summary>
  public void SetButton(GamepadButton button, bool isDown)
    => _gamepadButtons.Set(button, isDown);

  /// <summary>Records the position of an axis, in the units of <see cref="GamepadAxis" />.</summary>
  public void SetAxis(GamepadAxis axis, float value) {
    _axes[(int)axis] = value;
    if (axis is not (GamepadAxis.LeftTrigger or GamepadAxis.RightTrigger)) { return; }

    // The distance between the two values keeps a trigger held halfway from pressing again and again.
    var button = axis == GamepadAxis.LeftTrigger ? GamepadButton.LeftTrigger : GamepadButton.RightTrigger;
    if (value >= TRIGGER_PRESS) { SetButton(button, true); }
    else if (value <= TRIGGER_RELEASE) { SetButton(button, false); }
  }

  /// <summary>Records that the keys may have other names, because the player changed the layout of the keyboard.</summary>
  public void ChangeLayout()
    => LayoutRevision++;

  /// <summary>Records typed text, after the text already typed in this frame.</summary>
  public void AddText(string text)
    => Text += text;

  /// <summary>Records steps of the wheel.</summary>
  public void AddWheel(float steps)
    => Wheel += steps;

  /// <summary>Forgets everything that is down, without reporting it as released. Call when the window loses focus.</summary>
  public void ReleaseAll() {
    _keys.ReleaseAll();
    _pointerButtons.ReleaseAll();
    _drags.Clear();
    _dropped.Clear();
    ReleaseGamepad();
  }

  private void ReleaseGamepad() {
    _gamepadButtons.ReleaseAll();
    Array.Clear(_axes);
  }

  /// <summary>Sticks rarely rest at zero. What is left of the way to the edge still goes from 0 to 1.</summary>
  private Vector2 GetStick(GamepadAxis x, GamepadAxis y) {
    var tilt = new Vector2(_axes[(int)x], _axes[(int)y]);
    var length = tilt.Length();
    return length <= DEAD_ZONE
      ? Vector2.Zero
      : tilt / length * MathF.Min((length - DEAD_ZONE) / (1 - DEAD_ZONE), 1);
  }

  /// <summary>Press that may become a drag. Origin is in units of the window and Start in the ones of the pointer.</summary>
  private sealed class Drag(Vector2 origin, Vector2 start) {
    internal Vector2 Origin { get; } = origin;
    internal Vector2 Start { get; } = start;
    internal bool HasMoved { get; set; }
  }
}
