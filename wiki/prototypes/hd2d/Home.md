# HD-2D showcase

`Prototype.Hd2d` is the Lantern Village: a small place in 3D where a character in pixel art walks among houses, light,
and shadows. It is where the capabilities of the other showcases meet.

## Run it

| Option             | Does                                                                  |
| ------------------ | --------------------------------------------------------------------- |
| `--light`          | Starts by `day` or by `night`                                         |
| `--rain`           | Starts with the rain `on` or `off`                                    |
| `--particles`      | How many particles are born, from 0 to 200, where 100 is normal       |
| `--panel`          | Starts with the panel `on` or `off`                                   |
| `--camera`         | Sees the village with `orbit` or with `perspective`                   |
| `--turns`          | Starts with this many quarter turns of the camera                     |
| `--zoom`           | Starts closer by this many meters, or farther when it is negative     |
| `--place X,Z`      | Puts the character at a point where nothing is                        |
| `--facing`         | Makes the character look to this angle, in degrees, where 0 is to `Z` |
| `--walk X,Y`       | Walks to this side of the screen during a capture                     |
| `--size WxH`       | Size of the window or of the capture                                  |
| `--capture <file>` | Saves a frame to a PNG file instead of opening a window               |
| `--time`           | Moment of the capture, in milliseconds                                |

`W`, `A`, `S`, and `D` walk, `Q` and `E` turn the camera, and the wheel zooms. `L` goes from the day to the night, `R`
starts and stops the rain, `Space` stops the time, `F1` shows the panel, and `Esc` closes.

With a controller, the left stick walks, the shoulders turn, the right stick zooms, and Start shows the panel.

Two captures with the same options show the same particles at the same places. A few pixels can differ by one level of a
color, because of the renderer: five captures of a night with rain differed in one pixel at most. A larger difference, or
one in more than a few pixels, is a change.

## The drawings

They are made in Aseprite, with one palette, `Assets/village.gpl`, and 20 pixels are one meter in everything.
`Assets/export_images.sh` writes each image again from its `.aseprite` file.

- **Characters:** everyone has five views, which look to the right, and the other three directions are mirrors of them.
  The lantern of the character is in the middle of the backpack, so a mirror does not change its side.
- **Walk:** the legs follow the body. They are slower along a wall, and who pushes a wall stands.
- **Plants:** they turn to the camera, so they are as wide in every view. A test keeps them away from the walls. Trees
  of other sizes are other drawings, because a scale would change the size of their pixels. Each one has a tone that
  comes from its place.
- **Ground:** the grass repeats every eight meters. The streets are one image of the whole village, with a mask, so no
  part of them is the same as another.

## The village

A fence closes a square of 24 meters, with two streets that cross in the middle. `Village` says where each thing is, and
`Garden` has what grows. The trees out of the fence are always at the same places, and the taller they are, the farther
they stay, so that none hides who walks next to the fence.

`L` changes the sun, the lamps, the glass, and what shines on the altar.

## The effects

`Effects` has what the particles are like, and `VillageEffects` has the emitters. Every particle is a part of one
drawing, `Assets/Effects/effects.aseprite`, with 20 pixels in a meter like everything else. No particle grows or turns,
because its pixels would have another size.

- **Fire:** the flame is a drawing with eight frames and a mask, and not particles, so its edges are as hard as the ones
  of the characters. The embers are particles, and the light of the fire moves a little.
- **No particles:** with 0%, no emitter has particles, so there are no embers, smoke, rain, or lights around the altar.
  The flame, its light, and the crystal stay, because they are not particles, and the sky of the rain stays too. What is
  measured with 0% is the village without emitters, and not without the fire.
- **Smoke:** each puff lives and rises at its own pace, so none is as opaque as the one next to it. It grows by going
  through three emitters, one over the other, with larger drawings. The wind takes it away from the wall, because where
  a particle crosses a surface the edge is a straight line. A test follows it.
- **Rain:** the emitters follow the camera and spread as it sees more, so the screen always has as many drops. They are
  placed closer to the camera than its target, because what is high appears over what is behind it. The light of the day
  closes in about a second.
- **Altar:** its lights add to what is behind them, so they are weaker by day.

Smoke and glass are in order from both sides, also while the house vanishes: smoke in front of a window covers the
glass, and the glass covers the smoke behind it.

The particles touch nothing. A roof only hides the rain that falls inside of the house, so some of it can be seen while
the house vanishes.

## The panel

`F1` or Start shows it, with the light, the rain, the number of particles, and what a frame costs. Another number of
particles creates every emitter again, and the new ones live their last seconds first, so the fire never starts empty.

While it is visible, it has the arrows, `Enter`, and the left stick, and the character stands still for who uses a
controller. `W`, `A`, `S`, and `D` still walk. The [stack of action maps](../../Input.md#maps) does this: the map of
the interface is over the one of the showcase, and only the one on top receives a stick that both use.

## What hides the character

The cameras look down from a distance, so a house, the wall, or the arch can be in front of the character. `Occlusion` sends
four rays from the screen to the character, and what they cross vanishes down to 25% and comes back later, a little
farther than where it vanished. Each building has volumes that say what hides and obstacles that say what stops, and the
tests compare both with the triangles of its model, in the four views and with both cameras.

- **Shadow:** it becomes weaker with the opacity, so what is behind a house comes out of its shadow little by little.
- **Light:** the lamp inside of a house has no walls to stop it, so it becomes weaker with the opacity.
- **Plants** never vanish. They are placed so that a street has nobody covered for more than a second.

## The models

`Assets/Models/build_models.py` puts the images on the models. `village.blend` is only for looking at them, because the
script writes it again. With Blender 5.3 for Windows, this builds them:

```bash
models="$(wslpath -w src/prototype/Prototype.Hd2d/Assets/Models)"
"<path-to-blender>/blender.exe" --background --python-exit-code 1 --python "$models\\build_models.py" -- "$models"
```

A house is **one mesh with one image**, so no part of it is seen through another when it vanishes. The renderer only
repeats a whole image, and the plaster, the tiles, and the wood are parts of one. The script divides each face where its
part ends, and every piece shows the part again.

The **glass** is not in the mesh. The file has an empty node at each window, and the program draws a fixed billboard
there. A mesh of glass would write its depth and hide the smoke behind it, while billboards are drawn from the back to
the front with what is transparent.

What shines is in models of their own, `LampLight` and `Crystal`, whose tint changes from the day to the night.

## Modules

| Module                          | Used for                                                    |
| ------------------------------- | ----------------------------------------------------------- |
| [Animation](../../Animation.md) | The frames of the characters                                |
| [Assets](../../Assets.md)       | The images and the models                                   |
| [Core](../../Core.md)           | Rays that find what hides the character, fades, and signals |
| [Engine](../../Engine.md)       | The cameras, and the particles of a frame                   |
| [Graphics](../../Graphics.md)   | Everything on the screen                                    |
| [Input](../../Input.md)         | Walking, the camera, and the shortcuts                      |
| [Particles](../../Particles.md) | The fire, the smoke, the rain, and the altar                |
| [Platform](../../Platform.md)   | The window                                                  |
| [UI](../../UI.md)               | The panel                                                   |
