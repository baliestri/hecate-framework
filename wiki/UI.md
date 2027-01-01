# UI

`Sylphie.UI` lays out text, pictures, and controls as a list of rectangles. It does not draw and does not know the
renderer, so tests can read what would be on the screen. This page has the parts that draw; [Screens](Screens.md) has
the system that places and updates them, with buttons and text fields.

## Example

This complete `Program.cs` uses the font of the prototypes, from the root of the repository:

```csharp
using System;
using System.Drawing;
using System.Numerics;
using Sylphie.Assets;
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
```

## Canvas

- `Begin` discards the previous frame and sets the size, in pixels. Everything is drawn from back to front, in the
  order of the calls.
- `Fill` draws a rectangle, in one color or in a gradient between two, with rounded corners when it receives a radius.
- `Corners` has a radius for each corner, and a number alone is the same for the four. A radius is never larger than half
  of the smallest side, where the rectangle ends in half a circle.
- `Shadow` draws a blurred rectangle, or a sharp one without a blur. It can leave out what is inside the original
  rectangle, so that nothing dark appears through a transparent one.
- `Outline` draws only the line around a rectangle, inside its edges, with a thickness.
- `Write` draws one line, whose top left is the given position. Characters fall on whole pixels to stay sharp.
- `Paint` draws a picture of the [atlas](#atlas), which can have rounded corners too. With a border, its corners keep
  their size while the rest stretches.
- `Fill`, `Shadow`, and `Outline` can also have a slant, in radians. A positive one takes the top to the right.
- `PushClip` hides what is outside an area until `PopClip`. An area inside another one adds to it. With a radius or a
  slant, it is a shape with soft edges. Of two shapes, the last has its corners, and the one outside cuts as a rectangle.
- `PushSector` hides what is outside a part of a turn around a point until `PopSector`. It starts at the top and goes
  clockwise, from 0, nothing, to 1, the whole turn. Inside another one, only the last counts.
- `PushTransform` changes the size, the place, and the opacity of what is drawn, until `PopTransform`. One inside
  another adds to it. [Transitions](Screens.md#motion) use it.
- `UiColor.FromRgb` takes a color as `0xRRGGBB` and an opacity.

To reach the screen, the image of the font goes to the renderer once and the rectangles go to each frame:

```csharp
renderer.SetOverlayImage(data.Image);
CanvasExtractor.Extract(canvas, frame); // From Sylphie.Engine.
```

## Atlas

- `Atlas` receives every font, in each size, and every PNG image. Using another one throws.
- Images of up to 256 pixels with even sides also have smaller versions in it, each with half of the size of the
  previous one. Symbols and frames use the one that fits, so their lines do not break when they are small.
- A font with a `Reach` also has an image with the distances to each character, for [outlines and
  shadows](Screens.md#text-over-a-scene) that go as far as it. They take time and space when the atlas is drawn, which
  grow with the size and the reach, so give it only to the fonts that need it.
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
