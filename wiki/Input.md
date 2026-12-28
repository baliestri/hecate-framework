# Input

`Sylphie.Input` describes what the player did in one frame, in two layers that can be tested without a window:

- `InputState` has the keyboard, the mouse, and the controller. [Platform](Platform.md) writes it and everything
  else reads it.
- `PlayerInput` turns them into the [actions](#actions) of a game, which the player can bind to other keys.

## Example

This complete `Program.cs` plays the role of the platform for three frames:

```csharp
using System;
using System.Numerics;
using Sylphie.Input;

var input = new InputState();

// First frame: the key goes down.
input.BeginFrame();
input.SetKey(Key.Q, true);
input.MovePointer(new Vector2(640, 180), new Vector2(1280, 720)); // Position and size of the window.
Console.WriteLine(input.WasPressed(Key.Q)); // True

// Second frame: the system repeats the key that is being held.
input.BeginFrame();
input.SetKey(Key.Q, true);
Console.WriteLine(input.WasPressed(Key.Q)); // False
Console.WriteLine(input.WasTyped(Key.Q));   // True

// Third frame: nothing new, but the key and the pointer stay as they were.
input.BeginFrame();
Console.WriteLine(input.WasTyped(Key.Q)); // False
Console.WriteLine(input.IsDown(Key.Q));   // True
Console.WriteLine(input.Pointer);         // <0.5, 0.25>
```

## Reading

| Member                        | Meaning                                                                             |
| ----------------------------- | ----------------------------------------------------------------------------------- |
| `IsDown(button)`              | The key or the button of the mouse or the controller is down now                    |
| `Modifiers`                   | Which of Ctrl, Shift, and Alt are down now                                          |
| `WasPressed(button)`          | It went down in this frame; for actions                                             |
| `WasReleased(button)`         | The player released it in this frame                                                |
| `WasTyped(key)`               | Like `WasPressed`, and again each time a held key repeats; for editing text         |
| `WasDoubleClicked(button)`    | The second press of a double click, at the speed set in the system                  |
| `Pointer`                     | From (0, 0) at the top left of the window to (1, 1) at the bottom right             |
| `PointerDelta`                | How much `Pointer` moved in this frame                                              |
| `Wheel`                       | Steps in this frame, positive when the wheel turns away from the player             |
| `Text`                        | What was typed in this frame, while [text input](Platform.md#text-input) is enabled |
| `IsGamepadConnected`          | There is a controller to use                                                        |
| `GamepadFamily`               | The [brand](#families-of-controllers) of that controller                            |
| `LeftStick`, `RightStick`     | Tilt of a stick, with X to the right, Y to the top, and a length of up to 1         |
| `LeftTrigger`, `RightTrigger` | How far a trigger is pressed, from 0 to 1                                           |

A key or button that goes down and up in the same frame was both pressed and released, so quick taps are not lost.

## Dragging

A press becomes a drag when the pointer moves 4 units of the window away from it, so that a shaky click is still a
click.

- `IsDragging(button)` is true from then until the button goes up.
- `WasDropped(button)` is true in the frame when the player releases it.
- `GetDragStart(button)` returns where the press happened, also in the frame of the drop. It is null without a drag.

## Controller

- Sticks have a round dead zone of 0.2, because they rarely rest at the exact center. The rest of the way still goes
  from 0 to 1.
- Triggers are also buttons. They go down at 0.5 and up at 0.4, so that a finger held halfway does not press twice.
- With several controllers, `InputState` follows the one used last. Changing or disconnecting it releases only what
  was down on it, without counting as a release by the player.

## Actions

A game declares what the player can do and asks about that, not about keys. This is another complete program:

```csharp
using System;
using Sylphie.Input;

var room = new ActionMap("Room");
var copy = room.Button("Copy", Key.C.With(Modifiers.Control));
var run = room.Button("Run", Key.LeftShift);
var zoom = room.Axis("Zoom", AxisBinding.Wheel, AxisBinding.Buttons(Key.PageDown, Key.PageUp, speed: 4));

var player = new PlayerInput(new InputState(), room);
player.Activate(room);

// Each frame: clear, let the platform write, and update.
player.State.BeginFrame();
player.State.SetKey(Key.LeftControl, true);
player.State.SetKey(Key.C, true);
player.State.AddWheel(1);
player.Update(0.016f);
Console.WriteLine(player.WasPressed(copy)); // True
Console.WriteLine(player.IsDown(run));      // False
Console.WriteLine(player.Read(zoom));       // 1

// The player prefers another key.
player.Bindings.Bind(copy, Key.F5);
Console.WriteLine(player.Bindings.Get(copy)[0]); // Key.F5
var choices = player.Bindings.Save();
player.Bindings.ResetAll();
player.Bindings.Load(choices);
Console.WriteLine(player.Bindings.Get(copy)[0]); // Key.F5
```

- A **button action** has `IsDown`, `WasPressed`, and `WasReleased`, like a key. `GetHeldSeconds` tells for how long it
  has been down, and still tells it in the frame of the release.
- An **axis action** has `Read`, which returns how much to change a value in this frame. A step of the wheel is worth
  1. Buttons, sticks, and triggers are worth a speed per second, so the result does not depend on the frame
     rate. When several of its bindings act together, the strongest one counts.
- A **stick action** has `Read`, which returns a direction like the one of a stick. Its bindings are a stick,
  `StickBinding.Stick(GamepadStick.Left)`, or four buttons, `StickBinding.Buttons(Key.W, Key.S, Key.A, Key.D)`.
- Names of maps and actions go to the files of the players. Changing one loses what they chose for it.

### Combinations

- `With` requires `Control`, `Shift`, or `Alt`, which must be down when the button goes down. The action then lasts
  until the button goes up.
- The combination with the most modifiers wins, so Ctrl+C does not trigger the action of `C`. A modifier that no
  action asks for is ignored: holding Shift does not disable the other keys.
- The right Alt is AltGr, which types characters, so it is not a modifier. The left Ctrl does not count while it is
  down, because Windows may report both together.

### Maps

- `Activate` puts a map over the ones already active, and `Deactivate` removes it. When two of them use the same
  button, with the same modifiers, the wheel, or the same stick, only the one on top receives it.
- Changes take effect in the next `Update`, so a whole frame sees the same maps.
- What was already down needs to go up and down again to reach another map. The `Esc` that closes a menu does not
  close the game too.
- An action also stops when its map leaves or the window loses focus. Then `WasReleased` stays false, because the
  player did not release anything.

### The current device

An action can have bindings for the keyboard and the mouse and for the controller at the same time:

```csharp
var wave = room.Button("Wave", Key.Digit1, GamepadButton.DpadUp);
```

- `Device` is the one that the player used last. A pressed button, the wheel, a stick out of its dead zone, or a
  movement of more than 4 units of the mouse in a frame changes it.
- `GetBinding(action)` returns the binding to show for that device, or null when the action has none there. One that
  mixes the two devices, such as two keys and two buttons, only counts when there is no other.
- [Commands on the screen](Screens.md#commands) draws it as keys and buttons that follow every change, and
  [`SdlWindow.GetLabel`](Platform.md#labels) turns one button into text.

### Families of controllers

`GamepadFamily` says which names and symbols are on the buttons: `Xbox`, `PlayStation`, `Nintendo`, or `Generic` for a
brand that is not known. A family is what its controllers usually have, and not what each model has.

- The bindings are positions, so a family changes none of them. `South` is the button at the bottom in all of them.
- `InputState.GamepadFamily` is the one that the platform found. A controller in the X-input mode says that it is an
  Xbox one, whatever it has on its buttons, so let the player choose: `PlayerInput.PreferredGamepadFamily` wins over it
  until it is null again.
- `PlayerInput.EffectiveGamepadFamily` is the one to show. The game saves the choice, because `Bindings.Save` has only
  the bindings.

### Changing bindings

- `StartCapture` waits for a button, and no action responds meanwhile. `Captured` then has the choice for one frame,
  with the action that already uses it, if any. `Esc` and `Start` cancel, so they can only be bound by
  code.
- Nothing changes until the game calls `Bindings.Bind`, which replaces the bindings of the action in the devices
  of the new ones and keeps the others. Other button actions of the same map lose the ones it takes. `Unbind` leaves
  an action without bindings in a device.
- `Bindings.Save` returns JSON with the button actions that differ from the defaults. The game decides where to keep
  it. Bindings of axes and sticks can be changed by code, but are not saved.
- `Bindings.Load` ignores actions and buttons that no longer exist. Invalid text throws `FormatException` and changes
  nothing.

- `Bindings.Revision` changes with every one of these changes. Who keeps something made from the bindings compares it to
  know when to make it again.

The [input showcase](prototypes/input/Home.md) has a list where the player changes the bindings.

## Writing

- `BeginFrame` clears what belongs to a single frame, such as what was pressed, the wheel, and the text. Call it before
  `SdlWindow.PumpEvents`.
- `MovePointer` receives the position and the size of the window in the same units.
- `SetGamepad` tells whether there is a controller, and of which family, and starts it with nothing pressed. `SetAxis` receives positions
  that already grow to the right and to the top.
- `ChangeLayout` tells that the player changed the layout of the keyboard, so the keys may have other names.
- `ReleaseAll` forgets every key, button, stick, and drag. The window calls it when it loses focus, because the system
  does not report what goes up while another window is active. It does not count as a release by the player, so
  switching windows triggers nothing.

## Keys and buttons

`Key` has the letters, digits, function keys, arrows, editing keys, punctuation, modifiers, and the numeric keypad.
Keys are positions of the keyboard, not letters, so `Key.Q` stays in the same place in every layout, and punctuation
is named after the US keyboard. `IntlBackslash` and `IntlRo` are the two keys that Brazilian keyboards add.

The two Enter keys are different: a game that accepts one usually accepts `NumpadEnter` too.

`PointerButton` has `Left`, `Right`, `Middle`, and the side buttons, `Back` and `Forward`.

`GamepadButton` names the four buttons of the right side by position: `South` is A on Xbox and Cross on PlayStation.
It also has the directional pad, the shoulders, the triggers, the clicks of the sticks, `Start`, `Back`, and four
paddles. Some controllers do not report the paddles as buttons of their own. The Guide button belongs to the system.
