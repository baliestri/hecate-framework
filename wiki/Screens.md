# Screens

`Sylphie.UI` builds screens from C# functions that return an `Element`. There are no classes to inherit from: composing
is calling functions, and what changes later is connected to the state of the game by bindings.

The [interface showcase](prototypes/interface/Home.md) shows most of this page working.

## Example

This complete `Program.cs` uses the font of the prototypes, from the root of the repository:

```csharp
using System;
using System.IO;
using System.Numerics;
using Sylphie.Core;
using Sylphie.Input;
using Sylphie.UI;

var body = new FontFace(Path.GetFullPath("src/prototype/Fonts/VarelaRound-Regular.ttf"), 22);
var health = new Signal<int>(100);
var isPaused = new Signal<bool>(false);
var panel = new Style { Background = Fill.Color(0x232842, radius: 12, opacity: 0.8f), Padding = 16 };

Element Hud()
  => Compose.Stack(
    Compose.Text(Bind.OneWay(() => $"Vida: {health.Value}")).Style(panel).Align(Alignment.TopLeft),
    Compose.When(() => isPaused.Value, () => Compose.Text("Pausa").Style(panel).Align(Alignment.Center)));

var atlas = new Atlas([body], []);
var canvas = new Canvas(atlas);
var player = new PlayerInput(new InputState(), InterfaceActions.Map);
var screens = new ScreenStack(atlas);
screens.Open(new Screen(Hud));

int Draw() {
  var size = new Vector2(1920, 1080);
  atlas.Update(size.Y, 0.016f); // True when the renderer needs atlas.Image.
  player.Update(0.016f);
  screens.Update(player, size, 0.016f);
  canvas.Begin(size);
  screens.Draw(canvas);
  return canvas.Quads.Count;
}

Console.WriteLine(Draw()); // 9
health.Value -= 95;
Console.WriteLine(Draw()); // 7
isPaused.Value = true;
Console.WriteLine(Draw()); // 13
```

## Drawing

In each frame, after changing the state:

```csharp
if (atlas.Update(size.Y, seconds)) { renderer.SetOverlayImage(atlas.Image); }

screens.Update(player, size, seconds); // After player.Update.
canvas.Begin(size);
screens.Draw(canvas);
CanvasExtractor.Extract(canvas, frame); // From Sylphie.Engine.
```

- The function given to `Screen` runs once, when the screen opens. `Rebuild` runs it again, or another one, and forgets
  the state of the previous elements, except which control has the focus.
- `ScreenStack` keeps the open screens of one player, from back to front. `Close` removes the elements of a screen and
  stops following the state. Until then, the signals keep it in memory.
- Nothing passes through a screen with `IsModal`: the ones below it are only drawn. It receives the focus when it opens,
  and closing it returns the focus to where it was.
- A screen that does not change creates no garbage.

## Elements

| Function        | Result                                                                     |
| --------------- | -------------------------------------------------------------------------- |
| `Column`, `Row` | Children in sequence, with optional space between them                     |
| `Grid`          | Children in a number of columns of the same width                          |
| `Stack`         | Children over each other                                                   |
| `Spacer`        | Empty space that takes what is left in a column or row                     |
| `Text`          | Text, which uses more lines when it does not fit in one                    |
| `RichText`      | Text with parts in other colors and with images between the words          |
| `Image`         | Image, which always keeps its proportion                                   |
| `Scroll`        | Part of a content that is taller than the space                            |
| `Button`        | Text, or any other content, that runs an action when the player presses it |
| `TextField`     | Single line of text that the player edits                                  |
| `Slider`        | Number that the player drags along a line                                  |
| `Stepper`       | Whole number between two buttons that change it                            |
| `Toggle`        | Choice between on and off                                                  |
| `Progress`      | Bar that shows how much there is of something, from 0 to 1                 |
| `InputPrompt`   | What to press for an [action](#commands)                                   |
| `InputHint`     | What to press for an action, with a text after it                          |
| `InputBindings` | Everything that triggers an action in one device                           |

Each part of a `RichText` is a string, an `ImageFile`, or a `TextRun`, which also has a color:

```csharp
Compose.RichText(Bind.OneWay<TextRun[]>(() => [
  "Costs ", coin, new TextRun($" {price.Value}") { Color = 0xF0C460 }, " at the market"
]))
```

- It breaks lines where a `Text` with the same content would, so a word may start in one part and end in another.
- An image counts as a letter. It is as tall as a capital one and stays on the same line as them, without the outline
  and the shadow of the text. Its `Color` multiplies the ones that it has.
- To change something, return another array. One with the same content changes nothing.

Every element follows these rules:

- An element fills the space that its parent gives. `Align` makes it as large as its content and sets where it stays.
- `Width` and `Height` set a size, `MaximumWidth` limits it, and `Grow` takes the space that is left.
- What does not fit stays visible, except in a `Scroll` and in an element with a [`Clip`](#cuts). A `Scroll` needs a `Height`, or `Grow` in a column, to be smaller than
  its content. The wheel moves it, and so does the focus, but a controller does not reach the end of a content without
  controls. With a second argument, such as `Motion.Smooth(0.15f)`, the content slides to its new place. The pointer
  uses what is on the screen, and the focus does not wait.
- Null children are ignored, so a condition that never changes fits in one line: `isOnline ? Leave() : null`.
- An element has one place. Call the function again for another copy.
- These methods work until the screen opens. After that, bindings make the changes.

## Groups

| Function  | Result                                                                                       |
| --------- | -------------------------------------------------------------------------------------------- |
| `When`    | Content that exists while a condition is true, composed again each time that it becomes true |
| `ForEach` | One element for each item of a list, identified by a key                                     |

- `When` and `ForEach` add their content to the element outside, as if it were written there. They have no place of
  their own, so set `Align` or `Width` on the content.
- Their functions are `OneWay` bindings, so they must read a signal. A [`SignalList`](Core.md#signals) is one.
- `ForEach` composes only what is new. The element of an item that moved goes with it, and an item that is not equal to
  the previous one with the same key gets another element. Two items with the same key throw.

`Compose.At` keeps the bottom center of its content over a point of the window, such as a name over a character. The
content never leaves the window, and a null point hides it. It takes no space, so it belongs in a `Stack`:

```csharp
Compose.At(Bind.EachFrame<Vector2?>(() => camera.Project(avatar.Head, size.X / size.Y) * size),
  Compose.Text(avatar.Name))
```

## Bindings

| Value            | When it is read                                                       |
| ---------------- | --------------------------------------------------------------------- |
| A plain value    | Once                                                                  |
| `Bind.OneWay`    | Again when one of the [signals](Core.md#signals) that it read changes |
| `Bind.EachFrame` | In every update, for state without signals                            |
| `Bind.TwoWay`    | Like `OneWay`, for an element that also changes the value             |

- Changes appear in the next `Update`, all together.
- A `OneWay` binding that reads no signal would never change, so opening the screen throws and suggests `EachFrame`.
- Bindings only read, and changing a signal inside one throws. The exception is the second function of `TwoWay`, which
  keeps what the player changed.
- `Bind.EachFrame` also takes that second function, for a control over state without signals, such as the
  [volumes](Audio.md#volumes) of the mixer: `Bind.EachFrame(() => mixer.Volume, volume => mixer.Volume = volume)`. It
  runs only when the player changes the value.
- An error inside a binding reaches who called `Update`.

## Styles

A `Style` has a background, an outline, a shadow, padding, and what a text uses: a font, a color, an outline, and a
shadow. What a text does not have comes from the nearest element outside that has it. In the end, it is the first font
of the [atlas](UI.md#atlas), in white, without an outline or a shadow.

- `Fill.Color` is a plain color with rounded corners.
- `Fill.Gradient` goes from one color to another, down or in another direction. Each end has its own opacity.
- A radius is one number, or a `Corners` with one for each corner, such as `new Corners(12, 12, 0, 0)`.
- `Fill.Image` stretches an image. With a border, that many pixels at each edge keep their size, which suits frames.
  Without a border, it can have rounded corners. Both together throw.
- `Fill.Mask` does the same with a white image, in the color of the text.
- `Selected`, `Hovered`, `Focused`, `Pressed`, `Disabled`, and `Targeted` change parts of the style while the element is
  in that state. When two of them change the same part, the last one in this order wins.
- `Outline` is a line inside the edges, such as `new Outline(0xF0C460, 3)`. It follows the corners of the
  background, stays below the content, and takes no space.
- `Shadow` is behind the background and follows its corners, such as `new Shadow(0x000000, 24, new Vector2(0, 10))`. It
  takes no space and receives no pointer. See [Shadows](#shadows).
- `TextOutline` and `TextShadow` are the same around each character. See [Text over a scene](#text-over-a-scene).
- `Pressed` also applies to a [value](#values) that the player is editing.
- `Slant` leans the sides of the background, the outline, and the shadow, and `Saturation` takes color from the element.
  See [Cuts](#cuts).
- `Scale` changes the size of what is drawn, around the center. The elements around stay where they are.
- `Style` also takes a binding. Only a new font or padding makes sizes be calculated again.

With a `Motion`, an element goes from one state to another little by little:

```csharp
var button = new Style {
  Background = Fill.Color(0x3A3340, 10), Motion = Motion.Smooth(0.1f),
  Hovered = new StyleVariation { Background = Fill.Color(0x6A584A, 10), Scale = 1.04f },
  Pressed = new StyleVariation { Scale = 0.96f }
};
```

- The colors, the opacity, and the corners of the background, the outline, the shadow, the color of the text with its
  outline and its shadow, the saturation, and the scale change this way. A change in the middle of another starts from what is on the screen.
- Fonts, padding, and the slant change at once. So does a background that goes from a color to an image,
  or to another image, or between gradients with different directions.

### Shadows

A `Shadow` has a color, a blur, an offset, a spread, and an opacity:

```csharp
var raised = new Shadow(0x000000, 24, new Vector2(0, 10), Opacity: 0.5f);
var glow = new Shadow(0xF0C460, 22);
var sharp = new Shadow(0x10131C, 0, new Vector2(8, 8));
```

- `Blur` is the distance from the edges at which it disappears, `Spread` makes it larger than the element, or smaller
  when negative, and `Offset` moves it. A bright color without an offset is a glow.
- Behind a color or a gradient, it does not appear inside the element, even through a transparent background. Behind an
  image, which may have invisible parts, and without a background, it does.
- It covers the siblings that were drawn before. In a row or a column, that is what comes first.
- What cuts the element also cuts its shadow, such as a [scroll](#groups) or the part of a
  [progress bar](#values) that is filled. Put the glow of a bar in its `Track`.
- A blur costs more than a color for each pixel that it covers, so avoid several large ones over each other.

### Cuts

`Clip` hides what is inside an element where it passes its edges or its corners, such as a round map:

```csharp
Compose.Stack(marks).Clip(100).Width(200).Height(200).Style(new Style {
  Background = Fill.Color(0x1B1F2B, 100), Shadow = new Shadow(0x000000, 14, new Vector2(0, 6))
});
```

- It cuts texts and images too, with soft edges, and the pointer does not reach what it hides. It does not cut the
  background, the outline, and the shadow of the element itself.
- The outline stays below the content. To have it in front of what was cut, put it in another element over this one.
- Of an element with a `Clip` inside another, the one inside has round corners, and the one outside cuts as a rectangle.
  A `Scroll` inside keeps the corners of the one outside.
- Each layer that ends at the same cut has its own soft edge, so a little of the ones behind may appear along a corner.

`Slant` is an angle in radians, less than an eighth of a turn to any side. A positive one takes the top to the right.
The content and an image in the background stay straight, and the pointer uses the rectangle of the element.

`Saturation` is how much color is left in the element and in everything inside, from 0, gray, to 1. One inside another
multiplies it. It suits what the player cannot use: `Disabled = new StyleVariation { Saturation = 0 }`.

Every rectangle that is cut, slanted, or an image without all of its color costs more for each pixel that it covers. So
does, a little, everything else in the same frame.

### Text over a scene

An outline or a shadow keeps a text readable over anything. Both need to know how far each pixel is from the
characters, which the [atlas](UI.md#atlas) calculates only for the fonts with a `Reach`:

```csharp
var title = new FontFace("Assets/Title.ttf", 34) { Reach = 6 };
var overScene = new Style {
  Font = title, TextOutline = new Outline(0x10131C, 2), TextShadow = new Shadow(0x000000, 4, new Vector2(0, 2))
};
```

- `TextOutline` is outside the characters, which keep their shape, and has at least one pixel. In `TextShadow`, the blur
  and the spread start at the edge of each character.
- The `Reach` of the font must be at least the thickness of the outline, and the blur plus the spread of the shadow.
  Going beyond it throws when the text is drawn. A shadow without a blur and a spread is a copy of the characters, and
  works with every font.
- They come from the elements outside, like the color. A thickness of 0 removes the outline, and an opacity of 0 removes
  the shadow, such as for a small text inside, whose font has no `Reach`.
- They take no space and change no line. In each line, both are behind every character. In a text field, the caret has
  none.
- An outline that is not opaque is darker where the ones of two characters meet, also in the middle of a transition.
- The corners of an outline are round, and a negative spread only makes a soft shadow weaker.

## Motion

`Transition` tells how an element is when it is not on the screen. It enters from there and leaves to there:

```csharp
var pop = new Transition { Opacity = 0, Scale = 0.92f, Motion = Motion.Bounce(0.2f), Leave = Motion.Smooth(0.1f) };
Compose.When(() => isPaused.Value, () => Compose.Text("Pausa").Style(panel).Transition(pop));
```

- It changes the opacity, the size around an `Origin`, and the place by an `Offset`. `Motion.Smooth` starts and ends
  slowly, and `Motion.Bounce` passes a little of the end and comes back.
- Elements enter when their screen opens, or when `When` or `ForEach` creates them. `Rebuild` moves nothing.
- Only what is drawn moves. Controls respond from the first frame, in their final place.
- What closes or is removed is gone at once: it takes no space, does not respond, and stops following the state. Its
  last look stays on the screen until every transition in it ends. Without any, it disappears at once.
- What is leaving disappears when the size of the window changes.
- `Reveal` shows the characters of a `Text` or a `RichText` one after another, such as `Compose.Text(speech).Reveal(80)` for 80 per
  second. The text takes its whole space from the start, and a different one starts again. An image counts as one
  character.
- `Move` makes an element slide when its place inside the one around it changes, such as the rows of a list in a new
  order: `row.Move(Motion.Bounce(0.2f))`. Appearing, a scroll, and a new size of the window do not count.
- With `ScreenStack.IsAnimated` false, everything goes at once to where it would end.

## Tooltips

`Tooltip` explains an element when the player stays at it for a moment, with the pointer or with the focus:

```csharp
Compose.Button("Sofá", TakeSofa).Tooltip(() => Compose.Text("2 × 1 ladrilhos").Style(note).Transition(fade));
```

- The function composes any content, each time that the tooltip appears. Its bindings work as in any other screen, and
  its `Transition` moves it.
- It appears after 0.4 seconds, or at once when the player comes from another one. There is one at a time, over every
  screen.
- It stays above the element, or below where there is no space, and never leaves the window.
- Pressing the element or using the wheel hides it until the player goes to another one.
- The pointer passes through it, but not through an element that has one. Plain elements and disabled controls may have
  one too.

## Drag and drop

`Drag` lets the player take a value of the game from an element, and `Drop` lets another element receive it:

```csharp
slot.Drag(() => GetItem(index), item => Compose.Image(item.Picture).Width(72))
  .Drop<Item>(item => item.Slot != index, item => Swap(item.Slot, index));
```

- Dragging starts when the pointer moves a little with the button down. Until then it is a click, and after that it is
  not one anymore. A null value means that there is nothing to take.
- The second function of `Drag` composes what follows the pointer, over every screen.
- `Drop` only receives values of its type that the first function accepts. Meanwhile the element is `Targeted`, which
  wins over the other states of its style. The second function runs with the actions of the buttons, so it may open and
  close screens.
- `ScreenStack.Dragged` is the value being dragged, and `ScreenStack.DroppedOutside` is, for one frame, the one that the
  player dropped where there is no interface. Dropping it over the rest of the interface does nothing.
- `Esc`, a new modal screen, the end of the element that gave the value, and a window that loses the focus cancel it.
- With a controller, the `PlayerInput` also needs `InterfaceActions.DragMap`. X takes the value of the control that has
  the focus, the directions carry it, X or A drop it, and B gives up without leaving the screen. Only controls can
  receive it. Changing the device in the middle cancels it.

## Controls

- A click counts when the button of the mouse goes down and up over the same control.
- The action of a button runs inside `ScreenStack.Update`, after the input was handled and before the elements are
  placed. It may open and close screens, and what it changes appears in the same frame.
- `Enabled` turns off a control, or every control inside an element. `Selected` marks the current choice.
- `On` runs something when the player presses a button of the game while the pointer or the focus is at an element, such
  as `slot.On(GameActions.Discard, Discard)`. The closest element with that action responds. The map of the action has
  to be active, and nothing runs while the player drags something.
- `ScreenStack.IsPointerOver` tells whether the pointer is over a control, over anything with a background, or stopped
  by a modal screen. Check it before using a click in the game. `IgnorePointer` lets the pointer pass through an
  element, such as a name over a character.

## Focus

One control of the screen has the focus, which is what the keyboard and the controller use. Give `InterfaceActions.Map`
to the `PlayerInput`, and the stack activates it, over the other maps, while a screen needs it:

| Action         | Keyboard          | Controller                     |
| -------------- | ----------------- | ------------------------------ |
| Move the focus | Arrows            | Directional pad and left stick |
| Confirm        | Both `Enter` keys | A                              |
| Go back        | `Esc`             | B                              |

- The focus goes to the nearest control in that direction, with preference for the ones that are aligned. Holding a
  direction repeats it.
- It starts at the first control, or at the one with `InitialFocus`. When its control is removed or disabled, it goes
  to the nearest one.
- A screen that is not modal only responds to the pointer. `ScreenStack.Focus` gives it the keyboard and the controller,
  and `Blur` gives them back to the game.
- Going back runs the `OnBack` of the screen. Without one, it closes a modal screen and takes the focus from another.
- `ScreenStack.HasFocus` tells when to deactivate the maps of the game. The interface only takes the buttons that it
  uses.
- The `Focused` style appears with the keyboard and the controller, and `Hovered` with the mouse. Moving the mouse does
  not change the focus, but a click does. After using the mouse, the first confirmation only shows the focus.

## Commands

These elements show the keys and the buttons of an [action](Input.md#actions). They change by themselves with the
device in use, the family of the controller, the bindings, and the layout of the keyboard:

```csharp
var screens = new ScreenStack(atlas) {
  Prompts = new InputPrompts(window.GetLabel) {
    Key = new Style { Background = PromptFrames.Key, Padding = new Padding(7, 3) },
    Button = new Style { Padding = new Padding(10, 3) },
    GetButtonStyle = button => new Style {
      Background = PromptFrames.GetButton(button), Padding = new Padding(7, 3)
    }
  }
};

Compose.InputHint("Sentar", GameActions.Sit); // [E] Sentar, or (A) Sentar with a controller
Compose.InputPrompt(GameActions.Walk); // [W] [A] [S] [D], or the left stick
Compose.InputBindings(GameActions.Walk, InputDevice.KeyboardAndMouse); // [W] [A] [S] [D] / [↑] [←] [↓] [→]
```

- `Prompts` belongs to the stack, and opening a screen that has these elements without it throws. The
  [atlas](UI.md#atlas) needs the images of the symbols and of the frames:
  `new Atlas(fonts, [.. PromptSymbols.Default.Images, .. PromptFrames.Images])`.
- `InputPrompt` and `InputHint` show the first binding for the device in use. `InputBindings` is for a screen of
  controls: it shows all of them in one device, separated by a slash, and those that look the same only once.
- When there is nothing to press in the device, the element leaves with its text, and takes no space.
- A combination shows each modifier, a plus sign, and the button. `GetModifierLabel` translates the names of the
  modifiers, and the function given to `InputPrompts` the other ones.
- Four buttons appear in the order up, left, down, and right, with the names that the keys have for the player. With
  `PromptLayout.Spatial`, `InputPrompt` puts the first one over the others, like on the keyboard, which suits a
  tutorial.
- `Key` is the look of keys and of the mouse, and `Button` the one of a controller, which `GetButtonStyle` replaces for
  the buttons where it does not return null. None is narrower than tall, so a round one is a circle around a letter, and
  a longer name makes it wider.
- `PromptFrames` has a shape for keys, round buttons, shoulders, triggers, and paddles. They are only lines, in the
  color of the text. A game may use any other `Fill` in their place, such as a full color.

### Colors and sizes

Names, frames, and symbols follow the `TextColor` around them, and nothing changes by itself with what is behind. Over a
light scene, use a dark color. Over a scene with many colors, lines are lost in any color, so put a background behind:

```csharp
var panel = new Style {
  Background = Fill.Color(0x10131C, 12, 0.8f), Padding = new Padding(16, 10), TextColor = 0xF2F4F8
};
Compose.InputHint("Sentar", GameActions.Sit).Style(panel);
```

The height is the one of the font plus the padding of the look:

| Pixels | For                                              |
| ------ | ------------------------------------------------ |
| 16     | Compact interfaces, for what matters less        |
| 24     | Commands with a text beside them, over a scene   |
| 32     | Lists of controls, and commands that matter more |
| 48     | Tutorials                                        |

At 16 pixels, shapes and directions are clear, but names are hard to read, and so is the letter of a stick that goes up
and down. Lines are sharp at 16, 32, and 48 pixels, and a little soft at the sizes between them.

### Symbols

A `PromptSymbols` has the drawings in the place of names. What it does not have appears by its name, so a set does not
need to be complete. `PromptSymbols.Default` has the arrows, the mouse, the directional pad, the sticks, the four shapes
of PlayStation, and the position of the four buttons for a brand that is not known. A stick that moves is a circle, with
arrows for a single axis, and one that is pressed is full.

`With` returns another set with one drawing changed, or removed when it is null:

```csharp
var symbols = PromptSymbols.Default
  .With(Key.Space, new InputSymbol(new ImageFile("Assets/space.png"), IsMask: true))
  .With(GamepadFamily.Xbox, GamepadButton.South, new InputSymbol(new ImageFile("Assets/xbox-a.png")))
  .With(GamepadFamily.Xbox, GamepadStick.Left, null);
var atlas = new Atlas(fonts, symbols.Images);
```

- With `IsMask`, the image is white and takes the color of the text. Without it, the image keeps its colors.
- A mask stays inside the look of the key or the button, as tall as a line of text. An image with its own colors is
  already a complete key or button: it has no look around it, and is as tall as the other ones. `IsWhole` changes that,
  for a mask that is complete, such as a mouse.
- Use an image of 128 pixels of height, or another power of two, to have the smaller versions of the atlas.
- A trigger has one symbol, for when it is a button and an axis. A modifier uses the one of its left key.
- `InputPrompts.Symbols` can change while the game runs, and the screens follow it. `With` gives nothing to the atlas:
  its images must be there since the start. If one is missing, `ScreenStack.Update` throws and the previous set stays on
  the screen.

`src/Sylphie.UI/Symbols/build_symbols.py` draws the ones of the framework with the standard library of Python, and
always writes the same files. They go to the output of every project that uses `Sylphie.UI`:

```bash
python3 src/Sylphie.UI/Symbols/build_symbols.py
```

## Values

```csharp
var volume = new SliderStyle {
  Track = new Style { Background = Fill.Color(0x10131C, 5) }, Fill = new Style { Background = Fill.Color(0x7F96E8, 5) },
  Thumb = new Style {
    Background = Fill.Color(0xF2F4F8, 12), Focused = new StyleVariation { Outline = new Outline(0xF0C460, 3) }
  }
};

Compose.Slider(Bind.TwoWay(master), 0, 1, 0.05f, volume, onCommit: Save)
```

`Slider`, `Stepper`, and `Toggle` change a two-way binding, and `Progress` only reads one. Each has a style of its own,
such as `SliderStyle`, with a `Style` for each part and the sizes. The states of the control reach its parts, so the
thumb above shows the focus of the slider.

- Dragging a slider, or pressing any place of it, takes the value of the closest step. The drag goes on outside the
  control. The two buttons of a stepper repeat while the pointer holds them.
- With the keyboard and the controller, each control is a single stop of the [focus](#focus). Confirming changes a
  toggle. In the others, left and right change the value, and holding them repeats it. A direction that was already down
  when the focus arrived does nothing until it goes up.
- `ValueNavigation.OnConfirm` is for a slider or a stepper that has other controls beside it. The directions only move
  the focus until the player confirms. Then the control is `Pressed`, and every direction belongs to it until the player
  confirms again or goes back. Going back keeps the value.
- A toggle that is on is `Selected`, so `Selected` of the element itself throws.

The value appears in the game while it changes, and `onCommit` runs once at the end of each change, such as to save it
or to play a sound:

| `onCommit` runs after                                                       | And does not run after                    |
| --------------------------------------------------------------------------- | ----------------------------------------- |
| Letting go of the thumb, of a button, or of the direction                   | Something that did not change the value   |
| Leaving the edit, with `OnConfirm`                                          | A push against a limit                    |
| The control losing the player in the middle, such as when its screen closes | A change made by the game, or one refused |

- Each step is calculated from the minimum, so many of them do not add up errors. When the steps do not end at the
  maximum, the last one is shorter.
- A value of the game that is outside the limits appears at the closest one, and one between two steps appears where it
  is. Neither is corrected until the player changes it. A slider shows a value that is not a number at the minimum.
- The control shows what the game kept, so a function to write may refuse a value or keep another one.
- `Progress` cuts its bar instead of stretching it, so its corners and its image keep their shape. It grows to the
  `Right`, `Left`, `Up`, or `Down`, and needs a `Height` in the last two.
- With a [`Slant`](#cuts) in the `Track`, the end of the value leans too. Give the same one to the `Fill`.
- `Clockwise` starts at the top and turns around the center. It covers the whole element, without the `Thickness`, and
  needs a `Width` and a `Height`. A `Fill` with only an `Outline` makes a ring, and a translucent one over a picture shows
  how long an action takes to be ready.

## Text fields

```csharp
Compose.TextField(Bind.TwoWay(message), 120, onSubmit: Send).Width(400)
```

- A field edits its text while it has the focus. The left and right arrows, `Home`, `End`, `Backspace`, and `Delete`
  work as usual, the other arrows move the focus, and `Enter` runs `onSubmit`.
- The limit of length counts the `char` values of the text. What does not fit is ignored, and so are control characters.
  Emoji and other characters made of two `char` values are inserted, crossed, and removed as one.
- There is no selection, copy, or paste.
- Clicking a field gives the focus to its screen, even if it is not modal.
- `ScreenStack.IsEditing` tells whether the player is writing. The window only sends typed text while it is asked to,
  and the maps of the game would still respond to the letters:

```csharp
window.SetTextInput(screens.IsEditing); // When it changes.
if (screens.IsEditing) { player.Deactivate(GameActions.Map); }
else { player.Activate(GameActions.Map); }
```

- With a function to write, the field shows what the game kept:
  `Bind.TwoWay(() => name.Value, value => name.Value = value.ToUpperInvariant())`.

### Virtual keyboard

Who writes with a controller needs keys on the screen. The game gives the characters and the look, and the
`PlayerInput` also needs `InterfaceActions.TextMap`:

```csharp
var screens = new ScreenStack(atlas) {
  Keyboard = new VirtualKeyboard {
    Pages = [new KeyboardPage("abc", "qwertyuiop", "asdfghjklç", "zxcvbnm,."), new KeyboardPage("áé", "áàâãéêíóôõú")],
    Panel = panel, Key = key,
    Help = () => Compose.Row(16, Compose.InputHint("apaga", InterfaceActions.Delete),
      Compose.InputHint("espaço", InterfaceActions.Space), Compose.InputHint("envia", InterfaceActions.Submit))
  }
};
```

- It appears when a field has the focus and the controller was the last device used, and disappears when the player
  uses the keyboard or the mouse. It shows the text being written, because it may cover the field.
- `Help` composes any content below the keys, such as its [commands](#commands) with the symbols of the controller.
- With a `Transition`, it enters and leaves like any other element.
- X deletes, Y writes a space, the shoulder buttons move the caret, and Start runs `onSubmit` and hides it. Holding X,
  Y, or a shoulder button repeats it.
- B hides it, or goes back from the screen when the field is its only control. A on the field shows it again.

## Sizes

Sizes are in pixels of a screen that is 1080 pixels tall, and follow the height of the window down to half of that.
Everything is drawn on whole pixels.
