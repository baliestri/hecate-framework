# Effects showcase

`Prototype.Effects` shows the [effects of the image](../../Graphics.md#effects-of-the-image), one scene for each, with keys
to turn them on and off and to make them weaker and stronger. The shapes and the image are made in code, and the font is
the only file.
Nothing in the scenes moves, so all that changes is the effect.

![Boxes, trees, smoke, and glows that the fog covers more the farther they are](fog.png)

| Preset      | Shows                                                                                         | Look at                                                                                 |
| ----------- | --------------------------------------------------------------------------------------------- | --------------------------------------------------------------------------------------- |
| `occlusion` | Blocks with gaps in three sizes, stairs, walls, and a ball                                    | The corners and the contacts, which almost vanish without the effect                    |
| `bloom`     | A line of balls, each one brighter than the one before it                                     | The ball where the glow starts, which changes with the threshold                        |
| `fog`       | Boxes, glass, trees, smoke, and glows, in rings around an opaque box                          | What is farther, which is more covered, and how it is the same from the four sides      |
| `focus`     | One of each kind of thing, twice before the focus and twice after it, on a floor with squares | The edges of what is closer and of what is sharp, and the sparks, which open into discs |
| `grading`   | Houses with lamps, a line of grays, and a line with every hue                                 | The black, which stays black, and the lamps, which stay bright                          |

![The same scene with ambient occlusion and without it](occlusion.png)

The scene of the fog has, between the box of the center and each place of the camera, one of each thing that is
transparent: glass, a tree that is vanishing, smoke, and a glow. Each one takes the fog of its own distance, and the ones
behind appear through it.

![Balls from dark red to bright blue, with a glow that starts at the fourth](bloom.png)

![Boxes, trees, glass, smoke, and sparks that are sharp only across the center](focus.png)

The floor of the focus shows how the blur grows with the distance. The two groups at each side of the screen are as far
from the camera as the center, so they are sharp. The camera can turn, and each group then takes the place of another.

![The same street in the light of a day and in the blue of a night](grading.png)

The five squares at the top left show which effects are on. The line over them never changes, because no effect reaches
the overlay.

`R` changes the [resolution of the scene](../../Graphics.md#resolution-of-the-scene): 75% and 50% of the window, a height
of 360 with large pixels, and back to the window. A panel then shows the size of the scene, the one of the window, and what
was asked for. Its text and the squares stay sharp, because they do not belong to the scene.

![The same scene at half of the size, smooth on the left and with large pixels on the right, under sharp text](resolution.png)

## Where each thing is

| To learn how to                                             | Read                                                 |
| ----------------------------------------------------------- | ---------------------------------------------------- |
| Give the effects to a frame                                 | `Fill` in `EffectMix.cs`                             |
| Turn an effect off and on again with the values that it had | `Toggle` in `EffectMix.cs`                           |
| Start the fog at what the camera looks at                   | `mix` in `Program.cs`, which uses `Distance`         |
| Keep sharp what the camera looks at                         | `_focus` in `EffectMix.cs`, with the same `Distance` |
| Make a night of a day, little by little                     | `GetGrading` in `EffectMix.cs`                       |
| Make something bright enough to glow                        | `FillBloom` in `EffectStage.cs`                      |
| Choose a light that shows the occlusion                     | `FillOcclusion` in `EffectStage.cs`                  |
| Change the resolution, and say which one is drawn           | `ResolutionPanel.cs`                                 |
| Mix all that can be transparent                             | `AddTogether` in `EffectStage.cs`                    |
| Draw an image in code, for a mask and for smoke             | `Pictures.cs`                                        |

## Modules

| Module                        | Used for                                                |
| ----------------------------- | ------------------------------------------------------- |
| [Graphics](../../Graphics.md) | The effects, the frame, the statistics, and the capture |
| [Engine](../../Engine.md)     | The isometric camera, and its distance                  |
| [Assets](../../Assets.md)     | The meshes and the images that are made in code         |
| [UI](../../UI.md)             | The text and the squares over the scene                 |
| [Core](../../Core.md)         | Linear colors                                           |
| [Platform](../../Platform.md) | The window                                              |
| [Input](../../Input.md)       | The keys below                                          |

## Running

The showcase is a Windows program. From WSL, this publishes and opens it:

```bash
./eng/run-showcase.sh effects --preset fog
```

| Key                     | Does                                                                     |
| ----------------------- | ------------------------------------------------------------------------ |
| `1` to `5`              | Scenes of occlusion, bloom, fog, focus, and grading                      |
| `O`, `B`, `F`, `D`, `G` | Turn occlusion, bloom, fog, depth of field, and color grading on and off |
| `Z`, `X`                | Make the effect of the scene weaker and stronger                         |
| `R`                     | Go to the next resolution                                                |
| Arrows                  | Move the camera                                                          |
| `Q`, `E`                | Turn the camera                                                          |
| Wheel                   | Zoom                                                                     |
| `Escape`                | Close                                                                    |

## Options

Every option is a name followed by a value. An unknown option or an invalid value shows what was expected and ends the
program with exit code 1.

| Option                      | Default     | Effect                                                                                                                                                                |
| --------------------------- | ----------- | --------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| `--preset fog`              | `occlusion` | Scene to start with: `occlusion`, `bloom`, `fog`, `focus`, or `grading`                                                                                               |
| `--occlusion 0.6,2`         | `0.6,1.3`   | Radius and strength of the ambient occlusion, or `off`                                                                                                                |
| `--bloom 1.1,0.8`           | `1.1,0.35`  | Threshold and strength of the bloom, or `off`                                                                                                                         |
| `--fog 0.15,35`             | `off`       | Density and start of the fog, or `off`; the `fog` preset starts with `0.08,40`                                                                                        |
| `--focus 40,3,0.3`          | `off`       | Distance, range, and strength of the depth of field, or `off`; the `focus` preset starts with these                                                                   |
| `--grading 1,0,0.5`         | `off`       | Exposure, contrast, and saturation, or `off`; the `grading` preset starts with `-1,0.15,-0.2,86A8FF,0.8`, where the last two are the color and the amount of the tint |
| `--resolution 360p,nearest` | `1`         | Part of the window, such as `0.5`, or height, such as `360p`, at which the scene is drawn, with or without `,nearest` for large pixels                                |
| `--turns 1`                 | `0`         | How many 90° turns the camera starts with                                                                                                                             |
| `--zoom -3`                 | `0`         | Meters that the camera starts zoomed in, or out when negative, from the preset                                                                                        |
| `--size 1920x1080`          | `1600x900`  | Size of the window or of the capture                                                                                                                                  |
| `--capture file.png`        |             | Saves one frame and exits                                                                                                                                             |
| `--benchmark 15`            |             | Measures the time between frames for that many seconds and exits                                                                                                      |

### Benchmark

`--benchmark` turns VSync off, ignores the first 2 seconds, and then measures. The terminal shows the percentiles 50, 95,
and 99 of the time between frames, the size of the scene, and how many draws the last frame had. A large size makes the GPU, and not the CPU,
what is measured. On a GeForce RTX 3060, with `--preset fog` at 3840 × 2160, the 50th percentile was:

| Effects on        | Time    | More than without effects | Draws over the whole image |
| ----------------- | ------- | ------------------------- | -------------------------- |
| None              | 2.74 ms |                           | 1                          |
| Ambient occlusion | 5.95 ms | 3.21 ms                   | 4                          |
| Bloom             | 3.21 ms | 0.47 ms                   | 6                          |
| Fog               | 2.75 ms | 0.01 ms                   | 1                          |
| Depth of field    | 4.98 ms | 2.24 ms                   | 7                          |
| Color grading     | 2.74 ms | 0.00 ms                   | 1                          |
| All of them       | 8.99 ms | 6.26 ms                   | 15                         |

This is the time between frames, because SDL does not measure the one of the GPU. An effect that is off draws nothing. The
fog has no pass that could be skipped, and the difference that it makes is as small as the one between two runs.

#### Resolution

The same scene, in the same window of 3840 × 2160, with `--resolution`:

| Resolution     | Scene       | Without effects | With all of them |
| -------------- | ----------- | --------------- | ---------------- |
| `1`            | 3840 × 2160 | 3.05 ms         | 9.55 ms          |
| `0.75`         | 2880 × 1620 | 2.01 ms         | 5.49 ms          |
| `0.5`          | 1920 × 1080 | 1.26 ms         | 2.72 ms          |
| `360p,nearest` | 640 × 360   | 0.71 ms         | 0.88 ms          |

These were measured on another day than the table above, so only compare the lines of each one. A resolution other than
the one of the window has one more draw, which is in these times.

### Capture

The same options always give the same image. The path must be a Windows one:

```bash
artifacts/prototype-effects/Prototype.Effects.exe --preset fog --capture "$(wslpath -w .)\\fog.png"
```
