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

| Member | Meaning |
| --- | --- |
| `IsDown(button)` | The key or the button of the mouse is down now |
| `WasPressed(button)` | It went down in this frame; for actions |
| `WasReleased(button)` | The player released it in this frame |
| `WasTyped(key)` | Like `WasPressed`, and again each time a held key repeats; for editing text |
| `WasDoubleClicked(button)` | The second press of a double click, at the speed set in the system |
| `Pointer` | From (0, 0) at the top left of the window to (1, 1) at the bottom right |
| `PointerDelta` | How much `Pointer` moved in this frame |
| `Wheel` | Steps in this frame, positive when the wheel turns away from the player |
| `Text` | What was typed in this frame, while [text input](Platform.md#text-input) is enabled |

A key or button that goes down and up in the same frame was both pressed and released, so quick taps are not lost.

## Dragging

A press becomes a drag when the pointer moves 4 units of the window away from it, so that a shaky click is still a
click.

- `IsDragging(button)` is true from then until the button goes up.
- `WasDropped(button)` is true in the frame when the player releases it.
- `GetDragStart(button)` returns where the press happened, also in the frame of the drop. It is null without a drag.

## Writing

- `BeginFrame` clears what belongs to a single frame, such as what was pressed, the wheel, and the text. Call it before
  `SdlWindow.PumpEvents`.
- `MovePointer` receives the position and the size of the window in the same units.
- `ReleaseAll` forgets every key, button, and drag. The window calls it when it loses focus, because the system does
  not report what goes up while another window is active. It does not count as a release by the player, so switching
  windows triggers nothing.

## Keys and buttons

`Key` has the letters, digits, function keys, arrows, editing keys, punctuation, modifiers, and the numeric keypad.
Keys are positions of the keyboard, not letters, so `Key.Q` stays in the same place in every layout, and punctuation
is named after the US keyboard. `IntlBackslash` and `IntlRo` are the two keys that Brazilian keyboards add.

The two Enter keys are different: a game that accepts one usually accepts `NumpadEnter` too.

`PointerButton` has `Left`, `Right`, `Middle`, and the side buttons, `Back` and `Forward`.
