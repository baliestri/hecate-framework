# Audio showcase

`Prototype.Audio` has a button for each sound, one that asks for more sounds than fit, and the volume of everything and
of each group.

![A panel with buttons for four sounds, one that plays 100 at once, and three volumes](audio.png)

## Where each thing is

| To learn how to | Read |
| --- | --- |
| Load sounds, separate them in groups, and play them | `SoundBoard.cs` |
| Fade a sound that is playing | `Stop` in `SoundBoard.cs` |
| Send the mix to the sound card | The end of `Program.cs` |
| Let the player change the volumes | `ComposeVolume` in `AudioStage.cs` |
| Mix without a sound card, to a file | `Recording.cs` |
| Make sounds with a script | `Assets/build_sounds.py` |
| Test sounds without a sound card | `SoundBoardTests.cs` in the tests |

## Modules

| Module | Used for |
| --- | --- |
| [Audio](../../Audio.md) | The mixer, the groups, and the volumes |
| [Assets](../../Assets.md) | Loading the sounds |
| [Platform](../../Platform.md) | The window and the output of the sound |
| [UI](../../UI.md) | The panel |
| [Input](../../Input.md) | The devices that control the panel |
| [Graphics](../../Graphics.md) | The renderer and the capture of the window |
| [Engine](../../Engine.md) | Sending the interface to the renderer |

## Running

The showcase is a Windows program. From WSL, this publishes and opens it:

```bash
./eng/run-showcase.sh audio
```

The panel works with the pointer, with the arrows and `Enter`, and with a controller. `Escape` and B quit.

- `100 at once` asks for 100 quiet bells. Only 64 [play](../../Audio.md#limit), and the click of the button takes one of
  the places.
- `Stop` fades the sounds for half a second.
- `Interface` changes only the clicks of the buttons, and `Effects` changes only the sounds.

## Options

Every option is a name followed by a value. An unknown option or an invalid value shows what was expected and ends the
program with exit code 1.

| Option | Default | Effect |
| --- | --- | --- |
| `--size 1920x1080` | `1600x900` | Size of the window or of the capture |
| `--capture file.png` | | Saves one frame and exits |
| `--capture file.wav` | | Saves 8 seconds of sound and exits |

### Capture

The sound is always the same sequence: each effect, a change of volume, 100 sounds at once, a fade, and a click. It
needs no window and no sound card, so it also works on Linux, and two captures of the same version are equal:

```bash
dotnet run --project src/prototype/Prototype.Audio -- --capture audio.wav
```

The image needs Windows, and its path must be a Windows one:

```bash
artifacts/prototype-audio/Prototype.Audio.exe --capture "$(wslpath -w .)\\audio.png"
```

## The sounds

`build_sounds.py` makes every sound with nothing but the standard library of Python, and always writes the same files:

```bash
python3 src/prototype/Prototype.Audio/Assets/build_sounds.py
```
