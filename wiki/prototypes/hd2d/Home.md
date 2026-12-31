# HD-2D showcase

`Prototype.Hd2d` is the Lantern Village: a small place in 3D where a character in pixel art walks among houses, light,
and shadows. It is where the capabilities of the other showcases meet.

## Run it

| Option             | Does                                                                  |
| ------------------ | --------------------------------------------------------------------- |
| `--light`          | Starts by `day` or by `night`                                         |
| `--camera`         | Sees the village with `orbit` or with `perspective`                   |
| `--turns`          | Starts with this many quarter turns of the camera                     |
| `--zoom`           | Starts closer by this many meters, or farther when it is negative     |
| `--place X,Z`      | Puts the character at a point where nothing is                        |
| `--facing`         | Makes the character look to this angle, in degrees, where 0 is to `Z` |
| `--walk X,Y`       | Walks to this side of the screen during a capture                     |
| `--size WxH`       | Size of the window or of the capture                                  |
| `--capture <file>` | Saves a frame to a PNG file instead of opening a window               |
| `--time`           | Moment of the capture, in milliseconds                                |

`W`, `A`, `S`, and `D` walk, `Q` and `E` turn the camera, and the wheel zooms. `L` goes from the day to the night,
`Space` stops the time, and `Esc` closes.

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

`L` changes the sun, the lamps, the glass, and what shines on the altar. The fire is only wood and light for now.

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

| Module                          | Used for                                           |
| ------------------------------- | -------------------------------------------------- |
| [Animation](../../Animation.md) | The frames of the characters                       |
| [Assets](../../Assets.md)       | The images and the models                          |
| [Core](../../Core.md)           | Rays that find what hides the character, and fades |
| [Engine](../../Engine.md)       | The cameras                                        |
| [Graphics](../../Graphics.md)   | Everything on the screen                           |
| [Input](../../Input.md)         | Walking, and the commands of the camera            |
| [Platform](../../Platform.md)   | The window                                         |
