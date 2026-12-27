# Screens

`Sylphie.UI` builds screens from C# functions that return an `Element`. There are no classes to inherit from: composing
is calling functions, and what changes later is connected to the state of the game by bindings.

## Example


```csharp
using System;
using System.IO;
using System.Numerics;
using Sylphie.Core;
using Sylphie.UI;

var body = new FontFace(Path.GetFullPath("src/prototype/Fonts/VarelaRound-Regular.ttf"), 22);
var health = new Signal<int>(100);
var panel = new Style { Background = Fill.Color(0x232842, radius: 12, opacity: 0.8f), Padding = 16 };

Element Hud()
  => Compose.Stack(
    Compose.Text(Bind.OneWay(() => $"Vida: {health.Value}")).Style(panel).Align(Alignment.TopLeft));

var atlas = new Atlas([body], []);
var canvas = new Canvas(atlas);
var screen = new Screen(Hud);
screen.Open(atlas);

int Draw() {
  var size = new Vector2(1920, 1080);
  atlas.Update(size.Y, 0.016f); // True when the renderer needs atlas.Image.
  screen.Update(size);
  canvas.Begin(size);
  screen.Draw(canvas);
  return canvas.Quads.Count;
}

Console.WriteLine(Draw()); // 9
health.Value -= 95;
Console.WriteLine(Draw()); // 7
```

## Drawing

In each frame, after changing the state:

```csharp
if (atlas.Update(size.Y, seconds)) { renderer.SetOverlayImage(atlas.Image); }

screen.Update(size);
canvas.Begin(size);
screen.Draw(canvas);
CanvasExtractor.Extract(canvas, frame); // From Sylphie.Engine.
```

- The function given to `Screen` runs once, when the screen opens. `Rebuild` runs it again, or another one, and forgets
  the state of the previous elements.
- `Close` removes the elements and stops following the state. Do it with every screen that will not be used anymore,
  because the signals keep it in memory until then.
- A screen that does not change creates no garbage.

## Elements

| Function | Result |
| --- | --- |
| `Column`, `Row` | Children in sequence, with optional space between them |
| `Grid` | Children in a number of columns of the same width |
| `Stack` | Children over each other |
| `Spacer` | Empty space that takes what is left in a column or row |
| `Text` | Text, which uses more lines when it does not fit in one |
| `Image` | Image, which always keeps its proportion |

- An element fills the space that its parent gives. `Align` makes it as large as its content and sets where it stays.
- `Width` and `Height` set a size, `MaximumWidth` limits it, and `Grow` takes the space that is left.
- What does not fit stays visible.
- Null children are ignored, so a condition that never changes fits in one line: `isOnline ? Leave() : null`.
- An element has one place. Call the function again for another copy.
- These methods work until the screen opens. After that, bindings make the changes.

## Bindings

| Value | When it is read |
| --- | --- |
| A plain value | Once |
| `Bind.OneWay` | Again when one of the [signals](Core.md#signals) that it read changes |
| `Bind.EachFrame` | In every update, for state without signals |

- Changes appear in the next `Update`, all together.
- A `OneWay` binding that reads no signal would never change, so opening the screen throws and suggests `EachFrame`.
- Bindings only read. Changing a signal inside one throws.
- An error inside a binding reaches who called `Update`.

## Styles

A `Style` has a background, padding, a font, and the color of the text. Text without a font or a color uses the ones of
the nearest element outside that has them; in the end, the first font of the [atlas](UI.md#atlas) and
white.

- `Fill.Color` is a plain color with rounded corners.
- `Fill.Image` stretches an image. With a border, that many pixels at each edge keep their size, which suits frames.
- `Style` also takes a binding. Only a new font or padding makes sizes be calculated again.

## Sizes

Sizes are in pixels of a screen that is 1080 pixels tall, and follow the height of the window down to half of that.
Everything is drawn on whole pixels.
