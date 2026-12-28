# Scene showcase

`Prototype.Scene` loads shapes from a model file, turns them into entities of a Roxy World, and shows them with the
isometric camera. The blocks around the pointer rise, and a click paints one.

![A square of blocks on a board, risen around the one that is marked, with a tower behind them](scene.png)

## Where each thing is

| To learn how to                                                    | Read                                                              |
| ------------------------------------------------------------------ | ----------------------------------------------------------------- |
| Load a `.glb` and send its meshes to the renderer                  | The beginning of `Program.cs`                                     |
| Turn the nodes of a file into entities, with a node inside another | `Place` in `ShapeModel.cs`                                        |
| Find a shape by its name, to copy it                               | `GetMesh` in `ShapeModel.cs`                                      |
| Create many entities that share a mesh                             | `BlockField.cs`                                                   |
| Declare a component and the system that changes it                 | `Block.cs` and `BlockSystem.cs`, or `Spin.cs` and `SpinSystem.cs` |
| Give the systems what changes in each frame                        | `Touch.cs`, and `Update` in `SceneStage.cs`                       |
| Find the point of the ground under the pointer                     | `FindGround` in `SceneStage.cs`                                   |
| Find what is under the pointer when it is not on the ground        | `Find` in `BlockField.cs`                                         |
| Create and destroy an entity while the program runs                | `ShowMarker` in `SceneStage.cs`                                   |
| Change one component of one entity                                 | `Toggle` in `BlockField.cs`                                       |
| Turn a World into a frame, and draw or capture it                  | `PrepareFrame` in `Program.cs`                                    |
| Measure how long the frames take                                   | `FrameStatistics.cs`, and the loop in `Program.cs`                |
| Turn and zoom the camera                                           | The loop in `Program.cs`                                          |

## Modules

| Module                        | Used for                                                 |
| ----------------------------- | -------------------------------------------------------- |
| [Engine](../../Engine.md)     | The components, the extraction, and the isometric camera |
| [Assets](../../Assets.md)     | The model file                                           |
| [Graphics](../../Graphics.md) | The renderer and the capture                             |
| [Core](../../Core.md)         | Linear colors, easing, and the ray under the pointer     |
| [Platform](../../Platform.md) | The window                                               |
| [Input](../../Input.md)       | The pointer and the keys below                           |

It also uses [Roxy DOTS](https://github.com/baliestri/roxy-dots) directly, for the World, its entities, and the systems.

## The model

`shapes.glb` is made by `build_shapes.py`, and `shapes.blend` is there to look at the result. All of them are in
`src/prototype/Prototype.Scene/Assets`. From WSL, with Blender 5.3 for Windows, this builds them again:

```bash
assets="$(wslpath -w src/prototype/Prototype.Scene/Assets)"
"<path-to-blender>/blender.exe" --background --python-exit-code 1 --python "$assets\\build_shapes.py" -- "$assets"
```

| Shape             | Is                                                                                    |
| ----------------- | ------------------------------------------------------------------------------------- |
| `Board`, `Tower`  | Placed where the file puts them                                                       |
| `Tower_Ring`      | Inside `Tower`, so its place in the file is relative to it; the program makes it turn |
| `Block`, `Marker` | At the origin, to be copied by the program                                            |

## Running

The showcase is a Windows program. From WSL, this publishes and opens it:

```bash
./eng/run-showcase.sh scene
```

| Control  | Does                                             |
| -------- | ------------------------------------------------ |
| Pointer  | Raises the blocks around it and marks one        |
| Click    | Paints the marked block, or gives its color back |
| `Q`, `E` | Turn the camera                                  |
| Wheel    | Zoom                                             |
| `Escape` | Close                                            |

## Options

Every option is a name followed by a value. An unknown option or an invalid value shows what was expected and ends the
program with exit code 1.

| Option               | Default    | Effect                                                                                       |
| -------------------- | ---------- | -------------------------------------------------------------------------------------------- |
| `--turns 1`          | `0`        | How many 90° turns the camera starts with                                                    |
| `--size 1920x1080`   | `1600x900` | Size of the window or of the capture                                                         |
| `--capture file.png` |            | Saves one frame and exits                                                                    |
| `--time 1500`        | `0`        | Milliseconds to simulate before the capture                                                  |
| `--benchmark 15`     |            | Measures the time between frames for that many seconds and exits                             |
| `--pointer 0.5,0.45` |            | Where the pointer is in the capture, from `0,0` at the top left to `1,1` at the bottom right |

### Benchmark

`--benchmark` turns VSync off, ignores the first 2 seconds, and then measures, with a pointer that goes around in
circles by itself. The terminal shows the number of frames and the percentiles 50, 95, and 99 of the time between them.

### Capture

The same options always give the same image. The path must be a Windows one:

```bash
artifacts/prototype-scene/Prototype.Scene.exe --time 1500 --pointer 0.5,0.45 --capture "$(wslpath -w .)\\scene.png"
```
