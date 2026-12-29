# Effects showcase

`Prototype.Effects` shows the [effects of the image](../../Graphics.md#effects-of-the-image), one scene for each, with keys
to turn them on and off and to make them weaker and stronger. It has no file: the shapes and the image are made in code.
Nothing in the scenes moves, so all that changes is the effect.

![Boxes, trees, smoke, and glows that the fog covers more the farther they are](fog.png)

| Preset      | Shows                                                              | Look at                                                                              |
| ----------- | ------------------------------------------------------------------ | ------------------------------------------------------------------------------------ |
| `occlusion` | Blocks with gaps in three sizes, stairs, walls, and a ball         | The corners and the contacts, which almost vanish without the effect                 |
| `bloom`     | A line of balls, each one brighter than the one before it          | The ball where the glow starts, which changes with the threshold                     |
| `fog`       | Boxes, glass, trees, smoke, and glows, in rings around an opaque box | What is farther, which is more covered, and how it is the same from the four sides |

![The same scene with ambient occlusion and without it](occlusion.png)

The scene of the fog has, between the box of the center and each place of the camera, one of each thing that is
transparent: glass, a tree that is vanishing, smoke, and a glow. Each one takes the fog of its own distance, and the ones
behind appear through it.

![Balls from dark red to bright blue, with a glow that starts at the fourth](bloom.png)

The three squares at the top left show which effects are on. The line over them never changes, because no effect reaches
the overlay.

## Where each thing is

| To learn how to                                            | Read                                                    |
| ---------------------------------------------------------- | ------------------------------------------------------- |
| Give the effects to a frame                                | `Fill` in `EffectMix.cs`                                |
| Turn an effect off and on again with the values that it had | `Toggle` in `EffectMix.cs`                             |
| Start the fog at what the camera looks at                  | `mix` in `Program.cs`, which uses `Distance`            |
| Make something bright enough to glow                       | `FillBloom` in `EffectStage.cs`                         |
| Choose a light that shows the occlusion                    | `FillOcclusion` in `EffectStage.cs`                     |
| Mix all that can be transparent                            | `AddTogether` in `EffectStage.cs`                       |
| Draw an image in code, for a mask and for smoke            | `Pictures.cs`                                           |

## Modules

| Module                        | Used for                                                       |
| ----------------------------- | -------------------------------------------------------------- |
| [Graphics](../../Graphics.md) | The effects, the frame, the statistics, and the capture        |
| [Engine](../../Engine.md)     | The isometric camera, and its distance                         |
| [Assets](../../Assets.md)     | The meshes and the images that are made in code                |
| [Core](../../Core.md)         | Linear colors                                                  |
| [Platform](../../Platform.md) | The window                                                     |
| [Input](../../Input.md)       | The keys below                                                 |

## Running

The showcase is a Windows program. From WSL, this publishes and opens it:

```bash
./eng/run-showcase.sh effects --preset fog
```

| Key           | Does                                             |
| ------------- | ------------------------------------------------ |
| `1`, `2`, `3` | Scenes of occlusion, bloom, and fog              |
| `O`, `B`, `F` | Turn occlusion, bloom, and fog on and off        |
| `Z`, `X`      | Make the effect of the scene weaker and stronger |
| Arrows        | Move the camera                                  |
| `Q`, `E`      | Turn the camera                                  |
| Wheel         | Zoom                                             |
| `Escape`      | Close                                            |

## Options

Every option is a name followed by a value. An unknown option or an invalid value shows what was expected and ends the
program with exit code 1.

| Option               | Default     | Effect                                                                            |
| -------------------- | ----------- | --------------------------------------------------------------------------------- |
| `--preset fog`       | `occlusion` | Scene to start with: `occlusion`, `bloom`, or `fog`                               |
| `--occlusion 0.6,2`  | `0.6,1.3`   | Radius and strength of the ambient occlusion, or `off`                            |
| `--bloom 1.1,0.8`    | `1.1,0.35`  | Threshold and strength of the bloom, or `off`                                     |
| `--fog 0.15,35`      | `off`       | Density and start of the fog, or `off`; the `fog` preset starts with `0.08,40`    |
| `--turns 1`          | `0`         | How many 90° turns the camera starts with                                         |
| `--zoom -3`          | `0`         | Meters that the camera starts zoomed in, or out when negative, from the preset    |
| `--size 1920x1080`   | `1600x900`  | Size of the window or of the capture                                              |
| `--capture file.png` |             | Saves one frame and exits                                                         |
| `--benchmark 15`     |             | Measures the time between frames for that many seconds and exits                  |

### Benchmark

`--benchmark` turns VSync off, ignores the first 2 seconds, and then measures. The terminal shows the percentiles 50, 95,
and 99 of the time between frames, and how many draws the last frame had. A large size makes the GPU, and not the CPU,
what is measured. On a GeForce RTX 3060, with `--preset fog` at 3840 × 2160, the 50th percentile was:

| Effects on        | Time    | More than without effects | Draws over the whole image |
| ----------------- | ------- | ------------------------- | -------------------------- |
| None              | 2.52 ms |                           | 1                          |
| Ambient occlusion | 5.69 ms | 3.17 ms                   | 4                          |
| Bloom             | 2.99 ms | 0.47 ms                   | 6                          |
| Fog               | 2.53 ms | 0.01 ms                   | 1                          |
| All of them       | 6.15 ms | 3.63 ms                   | 9                          |

This is the time between frames, because SDL does not measure the one of the GPU. An effect that is off draws nothing. The
fog has no pass that could be skipped, and the difference that it makes is as small as the one between two runs.

### Capture

The same options always give the same image. The path must be a Windows one:

```bash
artifacts/prototype-effects/Prototype.Effects.exe --preset fog --capture "$(wslpath -w .)\\fog.png"
```
