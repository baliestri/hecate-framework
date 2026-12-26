# Input

`Sylphie.Input` describes what the player did in one frame. [Platform](Platform.md) writes it and everything else
reads it, so that rules that depend on input can be tested without a window.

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
input.MovePointer(new Vector2(0.5f, 0.25f));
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

| Member | Meaning |
| --- | --- |
| `IsDown(key)` | The key is down now |
| `WasPressed(key)` | The key went down in this frame; for actions |
| `WasTyped(key)` | Like `WasPressed`, and again each time a held key repeats; for editing text |
| `WasClicked(button)` | The left or right button went down in this frame |
| `Pointer` | From (0, 0) at the top left of the window to (1, 1) at the bottom right |
| `Wheel` | Steps in this frame, positive when the wheel turns away from the player |
| `Text` | What was typed in this frame, while [text input](Platform.md#text-input) is enabled |

## Writing

- `BeginFrame` clears what belongs to a single frame: pressed and typed keys, clicks, wheel, and text. Call it before
  `SdlWindow.PumpEvents`.
- `ReleaseAll` releases every key. The window calls it when it loses focus, because the system does not report the
  keys that go up while another window is active.

## Keys

`Key` has the letters, digits, function keys, arrows, editing keys, punctuation, modifiers, and the numeric keypad.
Keys are positions of the keyboard, not letters, so `Key.Q` stays in the same place in every layout, and punctuation
is named after the US keyboard. `IntlBackslash` and `IntlRo` are the two keys that Brazilian keyboards add.

The two Enter keys are different: a game that accepts one usually accepts `NumpadEnter` too.
