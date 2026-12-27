# Input showcase

`Prototype.Input` shows what the keyboard, the mouse, and the controller are doing, and moves a disc with actions
instead of keys. The names of the keys and buttons follow the device that was used last.

![Two panels, with the state of the devices and the button of each action, around a field where a disc jumps](input.png)

## Where each thing is

| To learn how to | Read |
| --- | --- |
| Declare buttons, axes, sticks, and a combination, with their defaults | `PieceActions.cs` |
| Create the input of a player and activate maps | `ShowcaseActions.cs` |
| Use actions in the rules of a game | `Update` in `Piece.cs` |
| Read the pointer, the sticks, and the triggers directly | `ComposePanels` and `DrawGauges` in `InputStage.cs` |
| Name the button of an action, for the device in use | `ActionLabels.cs` |
| Vibrate the controller | The loop in `Program.cs` |
| Test actions without a window | `TestPlayer.cs` in the tests |

## Modules

| Module | Used for |
| --- | --- |
| [Input](../../Input.md) | The devices, the actions, and the maps |
| [Platform](../../Platform.md) | The window, the controllers, and the names of the keys and buttons |
| [UI](../../UI.md) | The panels and the drawing of the field |
| [Graphics](../../Graphics.md) | The renderer and the capture |
| [Engine](../../Engine.md) | Sending the interface to the renderer |
| [Assets](../../Assets.md) | The error of a missing font |

## Running

The showcase is a Windows program. From WSL, this publishes and opens it:

```bash
./eng/run-showcase.sh input
```

| Action | Keyboard and mouse | Controller |
| --- | --- | --- |
| Move | `W`, `A`, `S`, `D` | Left stick |
| Resize | Wheel, `Page Up`, `Page Down` | Right stick |
| Run | `Shift` | Right trigger |
| Jump | `Space` | A |
| Paint | `C` | X |
| Center | `Ctrl+R` | Y |
| Quit | `Escape` | Back |

A controller can be turned on or off at any time. It vibrates a little when the disc lands.

## Options

Every option is a name followed by a value. An unknown option or an invalid value shows what was expected and ends the
program with exit code 1.

| Option | Default | Effect |
| --- | --- | --- |
| `--size 1920x1080` | `1600x900` | Size of the window or of the capture |
| `--capture file.png` | | Saves one frame and exits |
| `--device gamepad` | `keyboard` | Device that the capture pretends to use: `keyboard` or `gamepad` |

### Capture

A capture ignores the real devices and holds a few buttons for half a second, so the same options always give the same
image. The names of the keys follow the layout of the keyboard. The path must be a Windows one:

```bash
artifacts/prototype-input/Prototype.Input.exe --device gamepad --capture "$(wslpath -w .)\\input.png"
```
