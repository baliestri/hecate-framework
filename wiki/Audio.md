# Audio

`Sylphie.Audio` plays sounds and music, and mixes them into one stereo stream. It does not know who reads the mix, which
can be the [output](Platform.md#sound) of the window, a test, or a recording.

## Example

This complete `Program.cs` plays two sounds and looks at the first samples of the mix, without a sound card:

```csharp
using System;
using Sylphie.Assets;
using Sylphie.Audio;

var low = new SoundData(1, [0.25f, 0.25f, 0.25f]); // Mono.
var high = new SoundData(2, [0.5f, 0, 0.5f, 0]);   // Stereo, only on the left.

var mixer = new AudioMixer();
var effects = mixer.AddGroup();
effects.Volume = 0.5f;
var voice = mixer.Play(low, effects);
mixer.Play(high, effects, new PlayOptions { Volume = 0.5f });

var block = new float[8]; // Four frames, each with its left and its right.
mixer.Read(block);
Console.WriteLine(string.Join(" ", block)); // 0.25 0.125 0.25 0.125 0.125 0.125 0 0
Console.WriteLine(voice.IsPlaying);         // False
```

[`SoundLoader`](Assets.md#sounds) and [`MusicLoader`](Assets.md#music) read files.

## Playing

- `Play` starts a sound and returns a `Voice`, which changes its volume, stops it, and tells whether it still plays. The
  same sound can play many times at once.
- `Stop` can fade for some seconds. When the sound is already stopping, the shortest fade counts.
- With `IsLooping`, the sound starts again when it ends, without a gap, until `Stop`.
- What is asked of a voice that already ended has no effect.
- What the game asks for is heard from the next block of the mix on.

## Volumes

- The volumes of the sound, of its group, and of the mixer multiply each other. Each one goes from 0 to 1, and anything
  else throws `ArgumentOutOfRangeException`.
- A change takes up to 10 ms, and so does stopping without a fade, because a sound that changes at once clicks.
- When many sounds add up to more than 0.8, the mix bends smoothly and never passes 1. Below that, nothing changes.

## Position

A sound with a `Position` is weaker when it is far, and comes from the side where it is:

```csharp
mixer.Listener = new AudioListener(camera.Target, camera.Right);
var fire = mixer.Play(crackle, effects, new PlayOptions { Position = place, Radius = 8, IsLooping = true });
fire.Position = other;
```

- The [camera](Engine.md#camera) is always 40 meters from the scene, so the listener is the point that it looks at. Set
  `Listener` again when the camera moves or turns, because the object itself does not change.
- At the listener, the volume is full. It falls to a quarter at half of the `Radius`, which sounds like about half, and
  to zero at the `Radius`, which is 10 meters when nothing else is asked for.
- The farther a sound is to one side, the less the other side receives. The side where it is never changes.
- A stereo sound with a position plays in mono. Without a position, a sound plays the same everywhere, as in its file.
- A move takes up to 10 ms, like a change of volume.
- A loop that is too far goes on in silence, and comes back at the point where it would be.

## Music

A mixer plays one music at a time, which repeats until another one takes its place:

```csharp
mixer.Music.Volume = 0.5f;
mixer.Music.Play(MusicLoader.Load("theme.ogg"), fade: 1.5f);
mixer.Music.Stop(fade: 3);
```

- `Play` fades from one music to the other, and the strength of the sound stays almost the same on the way. Asking for
  the music that already plays changes nothing, so a game can ask for it every time that a scene opens.
- Another change can start before the end of the last one, from what is heard at that moment. A music that is still
  leaving comes back from where it is. Any other one starts from its beginning.
- `Stop` works as in a sound. `Current` is the music that was asked for last, or null after `Stop`.
- The music has a volume of its own, follows the one of the mixer, and does not count in the [limit](#limit).
- `Read` decodes the music, so its file stays compressed in [memory](Assets.md#music). `Play` prepares the decoder,
  which can take some milliseconds.

## Limit

At most 64 sounds play at the same time. Another one takes the place of the weakest, by its volume, the one of its
group, its distance, and how much of its fade is left. Among equals, the oldest leaves. When the new sound is the
weakest, it does not play.

A loop can lose its place too, and one that is too far is among the first. `IsPlaying` tells when to play it again.

While nothing reads the mix, up to 256 sounds wait for it. The ones after them do not play.

The [audio showcase](prototypes/audio/Home.md) has a button that asks for more sounds than fit.

## Rules of use

- The game uses the mixer in one thread. `Read` can run in another one, but never in two at once.
- `Read` allocates no memory, so the garbage collector has nothing to do because of it.
- Keep one mixer for the whole game. Music that still plays keeps the memory of its decoder, which is not managed.
