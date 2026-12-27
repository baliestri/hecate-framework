# UI

`Sylphie.UI` lays out text, text fields, and buttons as a list of rectangles. It does not draw and does not know the
renderer, so tests can read what would be on the screen. This page has the parts that draw; [Screens](Screens.md) has
the system that places and updates them.

## Example


```csharp
using System;
using System.Drawing;
using System.Numerics;
using Sylphie.Assets;
using Sylphie.Input;
using Sylphie.UI;

var font = new Font(FontLoader.Load("src/prototype/Fonts/VarelaRound-Regular.ttf", 22));
var canvas = new Canvas(font);

// One frame: a panel with a line of text.
canvas.Begin(new Vector2(1280, 720));
canvas.Fill(new RectangleF(16, 16, 200, 40), UiColor.FromRgb(0x232842, 0.8f), 12);
canvas.Write("Olá!", new Vector2(28, 24), UiColor.FromRgb(0xFFF6E3));
Console.WriteLine(canvas.Quads.Count); // 5

foreach (var line in font.Wrap("A lareira está ótima hoje", 140)) Console.WriteLine(line);
// A lareira está
// ótima hoje

// A field that receives what was typed in a frame.
var input = new InputState();
var field = new TextField(10);
input.AddText("Sylphi");
input.SetKey(Key.Backspace, true);
field.Update(input);
Console.WriteLine($"{field.Text} {field.Caret}"); // Sylph 5

// Buttons centered at the bottom of an area.
var bar = new ButtonBar(font, ["Chair", "Sofa"]);
bar.Arrange(new RectangleF(16, 16, 1248, 688));
Console.WriteLine(bar.Find(new Vector2(610, bar.Top + 5))); // 0
Console.WriteLine(bar.Find(new Vector2(20, 20)) is null);   // True
```

## Canvas

- `Begin` discards the previous frame and sets the size, in pixels. Everything is drawn from back to front, in the
  order of the calls.
- `Fill` draws a rectangle, with rounded corners when it receives a radius.
- `Write` draws one line, whose top left is the given position. Characters fall on whole pixels to stay sharp.
- `Paint` draws a picture of the [atlas](#atlas). With a border, its corners keep their size while the rest
  stretches.
- `PushClip` hides what is outside an area until `PopClip`. An area inside another one adds to it.
- `UiColor.FromRgb` takes a color as `0xRRGGBB` and an opacity.

To reach the screen, the image of the font goes to the renderer once and the rectangles go to each frame:

```csharp
renderer.SetOverlayImage(data.Image);
CanvasExtractor.Extract(canvas, frame); // From Sylphie.Engine.
```

## Atlas

- `Atlas` receives every font, in each size, and every PNG image. Using another one throws.
- It gathers them in an image of 2048 × 2048 pixels, or 4096 × 4096 when they do not fit. More than that throws
  `AssetException`, like files that cannot be loaded.
- Fonts are drawn again a quarter of a second after the height of the window stops changing. Until then, the previous
  ones are stretched.
- `Update` returns true when `Image` changed and must go to the renderer.

## Font

- `Measure` returns the width of a line and `LineHeight` the distance between two lines.
- `Wrap` breaks text at spaces, and inside words that do not fit in a line. It removes the spaces at the edges, and
  empty text gives no lines.
- A character that the font does not have appears as a question mark.

## Text field

- `TextField` edits a single line, with the arrows, `Home`, `End`, `Backspace`, and `Delete`. Held keys repeat.
- The limit of length counts the `char` values of the text. What does not fit is ignored, and so are control characters.
- Emoji and other characters made of two `char` values are inserted, crossed, and removed as one.
- `Draw` shows the part of the text around the caret that fits in the area.
- There is no selection, copy, or paste.

The field handles neither `Enter` nor `Esc`, which mean different things in each screen.

## Buttons

- `ButtonBar` places buttons side by side, centered at the bottom of an area, and splits them in rows when they do not
  fit. Call `Arrange` whenever the area changes.
- `Find` returns the index of the button at a point in pixels. The pointer of [Input](Input.md) goes from 0 to 1, so
  multiply it by the size first.
- The bar has no state: `Draw` receives which button is under the pointer and which one is selected.
