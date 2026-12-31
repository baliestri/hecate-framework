# Liquids showcase

`Prototype.Liquids` shows [liquids](../../Graphics.md#liquids): a pond that gets deeper to its middle, and surfaces that
meet in every way that they can. It has no file of its own. The ground, the shapes, and the images are made in code.

![A pond with a pier, birds, and reeds, and with a wall and a crate that are transparent](pond.png)

| Preset    | Shows                                              | Look at                                                                                              |
| --------- | -------------------------------------------------- | ---------------------------------------------------------------------------------------------------- |
| `pond`    | Water over sand, with things that stand in it      | The posts and the legs of the birds, which vanish with the depth, and the bottom close to the shore  |
| `overlap` | Water of two colors, and mud, in four ways to meet | The surfaces in the same plane, where the blue one stays over the green one from every side and zoom |

![Surfaces that cross, that are in the same plane, that share an edge, and one over the other](overlap.png)

## What to try

- **`L`** takes the liquids away, and shows what is under them.
- **`O` and `P`** make the wall and the crates vanish. The water stays the same behind them. The part of a crate that is
  under the surface [is not seen](../../Graphics.md#liquids) as soon as it is transparent, and the one at the bottom is
  only under it.
- **`F`** turns on the air, the depth of field, and both, which the water also has.
- **`Q`, `E`, and the wheel** move the edges of what is in front of the water, which have no light line around them.

## Where each thing is

| To learn how to                                              | Read                                          |
| ------------------------------------------------------------ | --------------------------------------------- |
| Describe water and mud                                       | `_water` and `_mud` in `LiquidStage.cs`       |
| Put a surface over a ground                                  | `AddPond` in `LiquidStage.cs`                 |
| Make a ground with a place for the water                     | `GetHeight` and `CreateGround` in `Shapes.cs` |
| Make a surface                                               | `CreateSurface` in `Shapes.cs`                |
| Prepare the liquids for each effect that the player turns on | `Program.cs`, before the loop                 |
| Draw an image in code                                        | `CreateBird` in `Shapes.cs`                   |

## Modules

| Module                        | Used for                                          |
| ----------------------------- | ------------------------------------------------- |
| [Graphics](../../Graphics.md) | The liquids, the images, the effects, and capture |
| [Engine](../../Engine.md)     | Both cameras                                      |
| [Assets](../../Assets.md)     | The meshes and the images that are made in code   |
| [Core](../../Core.md)         | Linear colors                                     |
| [Platform](../../Platform.md) | The window                                        |
| [Input](../../Input.md)       | The keys below                                    |

## Running

The showcase is a Windows program. From WSL, this publishes and opens it:

```bash
./eng/run-showcase.sh liquids --preset overlap
```

| Key      | Does                                                  |
| -------- | ----------------------------------------------------- |
| `1`, `2` | Pond, overlap                                         |
| `L`      | With or without the liquids                           |
| `F`      | Without effects, the air, the depth of field, or both |
| `C`      | With or without dark corners                          |
| `O`, `P` | Less or more opacity                                  |
| `Q`, `E` | Turn the camera                                       |
| Wheel    | Zoom                                                  |
| `K`      | Change the camera                                     |
| `Space`  | Stop and resume the time                              |
| `Escape` | Close                                                 |

## Options

Every option is a name followed by a value. An unknown option or an invalid value shows what was expected and ends the
program with exit code 1.

| Option                 | Default    | Effect                                                                              |
| ---------------------- | ---------- | ----------------------------------------------------------------------------------- |
| `--preset overlap`     | `pond`     | What to start with, from the first table                                            |
| `--liquids off`        | `on`       | `on` or `off`                                                                       |
| `--clarity 1.5`        |            | [Clarity](../../Graphics.md#liquids) of every water, up to 100, and never of mud    |
| `--effects all`        | `none`     | `none`, `air`, `focus`, or `all`                                                    |
| `--occlusion off`      | `on`       | `on` or `off`                                                                       |
| `--opacity 0.5`        | `1`        | Opacity of the wall and of the crates, from 0 to 1                                  |
| `--resolution 0.5`     | `1`        | Part of the window, from 0.1 to 1, at which the scene is drawn                      |
| `--camera perspective` | `orbit`    | `orbit` or `perspective`                                                            |
| `--turns 1`            | `0`        | How many 90° turns the camera starts with                                           |
| `--zoom -3`            | `2`        | Meters that the camera starts zoomed in, or out when negative                       |
| `--size 1920x1080`     | `1600x900` | Size of the window or of the capture                                                |
| `--capture file.png`   |            | Saves one frame and exits                                                           |
| `--time 700`           | `0`        | Milliseconds since the start that the capture shows                                 |
| `--benchmark 15`       |            | Measures the time between frames, and the memory of each one, for that many seconds |

### Capture

The same options always give the same image, so it is possible to compare the renderer before and after a change. The
path must be a Windows one:

```bash
artifacts/prototype-liquids/Prototype.Liquids.exe --preset overlap --capture "$(wslpath -w .)\\overlap.png"
```

### Benchmark

`--benchmark` turns VSync off, ignores the first 2 seconds, and then measures. With `--zoom 6`, the water of `pond` covers
half of the screen. What it costs is in the [page of the module](../../Graphics.md#what-liquids-cost).
