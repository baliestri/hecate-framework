# Animation showcase

`Prototype.Animation` loads a puppet with four clips from a model file and moves its blocks with a skeleton.

![A puppet of wooden blocks in the middle of a jump, with the arms and the legs open](animation.png)

## Where each thing is

| To learn how to | Read |
| --- | --- |
| Load a `.glb` and send its meshes to the renderer | The beginning of `Program.cs` |
| Make a skeleton and find clips by their names | `PuppetModel.cs` |
| Get the pose of a clip at any time | `SampledPuppet.cs` |
| Draw each block at the place of its joint | `Draw` in `PuppetModel.cs` |
| Draw or capture a frame | `PrepareFrame` in `Program.cs` |

## Modules

| Module | Used for |
| --- | --- |
| [Animation](../../Animation.md) | The skeleton and the clips |
| [Assets](../../Assets.md) | The model file |
| [Graphics](../../Graphics.md) | The renderer and the capture |
| [Engine](../../Engine.md) | The isometric camera |
| [Core](../../Core.md) | Linear colors |
| [Platform](../../Platform.md) | The window |
| [Input](../../Input.md) | The keys below |

## The model

`puppet.glb` is made by `build_puppet.py`, and `puppet.blend` is there to look at the result. All of them are in
`src/prototype/Prototype.Animation/Assets`. From WSL, with Blender 5.3 for Windows, this builds them again:

```bash
assets="$(wslpath -w src/prototype/Prototype.Animation/Assets)"
"<path-to-blender>/blender.exe" --background --python-exit-code 1 --python "$assets\\build_puppet.py" -- "$assets"
```

- Every block follows one bone, and keeps its shape: the framework has no skinning.
- The bones have the names of what they move, such as `Arm_Left`, and the blocks end in `_Block`.
- Every clip ends in the pose that it starts with, so that it repeats without a jump.

| Clip | Lasts |
| --- | --- |
| `Idle` | 2 s |
| `Walk` | 0.8 s |
| `Jump` | 1.2 s |
| `Wave` | 1 s |

## Running

The showcase is a Windows program. From WSL, this publishes and opens it:

```bash
./eng/run-showcase.sh animation
```

| Control | Does |
| --- | --- |
| `1`, `2`, `3`, `4` | Start `Idle`, `Walk`, `Jump`, or `Wave` |
| `Q`, `E` | Turn the camera |
| Wheel | Zoom |
| `Escape` | Close |

## Options

Every option is a name followed by a value. An unknown option or an invalid value shows what was expected and ends the
program with exit code 1.

| Option | Default | Effect |
| --- | --- | --- |
| `--clip jump` | `idle` | Clip to start with: `idle`, `walk`, `jump`, or `wave` |
| `--turns 1` | `0` | How many 90° turns the camera starts with |
| `--size 1920x1080` | `1600x900` | Size of the window or of the capture |
| `--capture file.png` | | Saves one frame and exits |
| `--time 300` | `0` | Moment of the clip to capture, in milliseconds |

### Capture

The same options always give the same image. The path must be a Windows one:

```bash
artifacts/prototype-animation/Prototype.Animation.exe --clip jump --time 300 --capture "$(wslpath -w .)\\jump.png"
```
