# Particles showcase

`Prototype.Particles` shows [effects](../../Particles.md) that are only data, and what the renderer does with their
[billboards](../../Graphics.md#billboards). It has no file: the shapes and the image that every effect shares are made
in code.

![A fire at night, with flames, embers, and smoke, behind a wooden post](fire.png)

| Preset   | Shows                                           | Look at                                                                                                     |
| -------- | ----------------------------------------------- | ----------------------------------------------------------------------------------------------------------- |
| `fire`   | Flames, embers, and smoke, with a light         | The flames, which keep their shape on a light ground and on a dark one, and the smoke that `L` makes darker |
| `sparks` | A burst that repeats                            | The sparks that fall, the glow while they are new, and the box that hides the ones behind it                |
| `rain`   | Three effects of drops, under a covered sky     | The house, which hides the drops behind it from the four sides                                              |
| `altar`  | Lights, rays, and signs over a circle           | The signs, which turn less as they age and go around with their emitter                                     |
| `space`  | The same effect in two emitters that move       | The one on the left takes its particles along, and the one on the right leaves them on the way              |
| `order`  | Clouds that cover and that add, with glass      | The order of the glass and the clouds, which is right from the four sides                                   |
| `many`   | 10 000 particles that stay                      | The time of a frame                                                                                         |
| `churn`  | 10 000 places, where particles die all the time | The time of a frame, with 20 000 particles born in each second                                              |

![An altar over a magic circle, with rays, lights, and signs that go up](altar.png)

### How the fire is made

A fire is six effects, because an effect has one picture and one way to mix with what is behind it:

| Effect        | Mixes by  | Gives                                              |
| ------------- | --------- | -------------------------------------------------- |
| `OuterFlames` | Covering  | The shape, from orange to red, with flat faces     |
| `InnerFlames` | Adding up | Thin flames, from yellow to orange                 |
| `Core`        | Adding up | A small light in the center                        |
| `Embers`      | Adding up | Small lights that leave the fire and spread        |
| `DenseSmoke`  | Covering  | Smoke that is still together                       |
| `ThinSmoke`   | Covering  | Threads that go higher, farther, and vanish slower |

When every flame adds up, they become a white spot at night and almost vanish by day. The outer ones cover instead, and
emit light so that the night does not make them dark. The inner ones and the core move a little toward the camera, which
only puts them in front, because the camera has no perspective.

### What the rain does not do

Particles [do not touch anything](../../Particles.md#limits). The roof hides the drops that go on falling inside of the
house, and nobody sees them because the house is closed. A house without a roof would show rain inside.

![A house with its lamps on, in the rain, under a covered sky](rain.png)

## Where each thing is

| To learn how to                                                    | Read                                                          |
| ------------------------------------------------------------------ | ------------------------------------------------------------- |
| Describe an effect                                                 | `Effects.cs`                                                  |
| Create an emitter, start it, stop it, and start it again           | The constructor, `Toggle`, and `Update` in `ParticleStage.cs` |
| Move an emitter                                                    | `Move` in `ParticleStage.cs`                                  |
| Copy the particles to a frame                                      | `FillParticles` in `ParticleStage.cs`                         |
| Make things that fall, with the emitter turned down                | `Rain` in `Effects.cs`, and `_sky` in `ParticleStage.cs`      |
| Make particles that get darker with the scene                      | `DenseSmoke` in `Effects.cs`                                  |
| Put many pictures in one image, so that effects are drawn together | `Atlas.cs`                                                    |
| Send an image to the renderer, and remove it                       | `Program.cs`                                                  |
| Measure what the renderer does in a frame                          | `Measurements.cs`, and the loop in `Program.cs`               |

![Clouds and glass in turns, between two opaque shapes](order.png)

## Modules

| Module                          | Used for                                                  |
| ------------------------------- | --------------------------------------------------------- |
| [Particles](../../Particles.md) | The effects and the emitters                              |
| [Graphics](../../Graphics.md)   | The frame, the image, the statistics, and the capture     |
| [Engine](../../Engine.md)       | The extraction of the particles, and the isometric camera |
| [Assets](../../Assets.md)       | The meshes and the image that are made in code            |
| [Core](../../Core.md)           | Linear colors                                             |
| [Platform](../../Platform.md)   | The window                                                |
| [Input](../../Input.md)         | The keys below                                            |

## Running

The showcase is a Windows program. From WSL, this publishes and opens it:

```bash
./eng/run-showcase.sh particles --preset fire
```

| Key        | Does                                                                |
| ---------- | ------------------------------------------------------------------- |
| `1` to `8` | Fire, sparks, rain, altar, space, order, many, churn                |
| `L`        | Next light: day, overcast, night                                    |
| `I`        | Show the image, or only the colors                                  |
| `Enter`    | Stop the emitters, whose particles go on to the end, or start again |
| `Q`, `E`   | Turn the camera                                                     |
| Wheel      | Zoom                                                                |
| `Space`    | Stop and resume the time                                            |
| `Escape`   | Close                                                               |

## Options

Every option is a name followed by a value. An unknown option or an invalid value shows what was expected and ends the
program with exit code 1.

| Option               | Default    | Effect                                                                                      |
| -------------------- | ---------- | ------------------------------------------------------------------------------------------- |
| `--preset rain`      | `fire`     | What to start with: `fire`, `sparks`, `rain`, `altar`, `space`, `order`, `many`, or `churn` |
| `--light night`      |            | `day`, `overcast`, or `night` in every preset, instead of the one that suits each           |
| `--image off`        | `on`       | Whether particles show the image, or only their colors                                      |
| `--count 20000`      | `10000`    | Particles of `many` and `churn`                                                             |
| `--turns 1`          | `0`        | How many 90° turns the camera starts with                                                   |
| `--zoom -3`          | `0`        | Meters that the camera starts zoomed in, or out when negative, from the zoom of the preset  |
| `--size 1920x1080`   | `1600x900` | Size of the window or of the capture                                                        |
| `--capture file.png` |            | Saves one frame and exits                                                                   |
| `--time 700`         | `3000`     | Milliseconds since the start that the capture shows                                         |
| `--benchmark 15`     |            | Measures for that many seconds and exits                                                    |

### Capture

A capture advances the time in steps of 1/60 of a second, so the same options always give the same image:

```bash
artifacts/prototype-particles/Prototype.Particles.exe --preset rain --capture "$(wslpath -w .)\\rain.png"
```

### Benchmark

`--benchmark` turns VSync off, ignores the first 2 seconds, and then measures each part of the work by itself. The
terminal also shows the draws, the changes of pipeline and of image, and the bytes sent in the last frame, and the
memory allocated per frame.

With 10 000 particles on a Ryzen 5 5600G and a GeForce RTX 3060, at 1920 × 1080, the 50th percentile was:

| Work                                   | `many`  | `churn` |
| -------------------------------------- | ------- | ------- |
| Advancing the particles                | 0.18 ms | 0.23 ms |
| Copying them to the frame              | 0.07 ms | 0.07 ms |
| Preparing the frame, with the ordering | 0.84 ms | 0.82 ms |
| Of it, the ordering                    | 0.65 ms | 0.65 ms |
| Time between frames                    | 1.6 ms  | 1.6 ms  |

All of the particles are one draw, a frame sends 640 kB to the GPU, and nothing is allocated. At 3840 × 2160, the time
between frames is 6.7 ms.
