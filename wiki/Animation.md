# Animation

`Sylphie.Animation` moves models made of rigid parts: each joint is a node of the model, and each part follows one of
them. There is no skinning, so meshes never deform. It also says which [frame of an image](#frames-of-an-image) to show.

## Example

This complete `Program.cs` builds an arm that turns, plays it, and changes to another clip:

```csharp
using System;
using System.Numerics;
using Sylphie.Animation;
using Sylphie.Assets;

var up = Matrix4x4.CreateTranslation(0, 2, 0);
var skeleton = new Skeleton([
  new ModelNode("Body", null, Matrix4x4.Identity, Matrix4x4.Identity, null),
  new ModelNode("Arm", 0, up, up, null)
]);

// The body rises by one meter in one second, and the arm goes with it.
var rise = new AnimationClip(new AnimationData("Rise", 1, [
  new AnimationTrack(0, [new Keyframe<Vector3>(0, Vector3.Zero), new Keyframe<Vector3>(1, Vector3.UnitY)], [])
]));
var rest = new AnimationClip(new AnimationData("Rest", 1, []));

var animator = new Animator(skeleton, rise);
animator.Update(0.5f);
Console.WriteLine(animator.Matrices[1].Translation.Y); // 2.5

// Clips repeat: 1.25 s is a quarter of the second round.
animator.Update(0.75f);
Console.WriteLine(animator.Matrices[1].Translation.Y); // 2.25

// Halfway through the fade, the pose is halfway between the two clips.
animator.Play(rest);
animator.Update(Animator.FADE_SECONDS / 2);
Console.WriteLine(animator.Matrices[1].Translation.Y); // 2.125
animator.Update(Animator.FADE_SECONDS / 2);
Console.WriteLine(animator.Matrices[1].Translation.Y); // 2
```

## Skeleton

- A skeleton takes every node of a model, and the index of a joint is the index of its node.
- `Rest` has the poses of the file. A `JointPose` is a translation and a rotation relative to the parent.
- A node with a scale other than 1 throws `AssetException`.
- `GetModelMatrices` turns poses into matrices relative to the model. Parents may come after their children in the file.

## Clips

- `Sample(seconds, poses)` overwrites only what the clip moves; everything else keeps the pose it received.
- Time beyond the end starts over. To loop without a jump, a clip ends in the pose it started with.
- A clip has no state, so any number of animators can share it.

## Animator

- An animator is the state of one character: which clip, at what time, and how much of the fade is left.
- `Play` starts a clip from its beginning and fades from the pose on screen for `FADE_SECONDS` (0.15 s), even in the
  middle of another fade. Playing the clip that is already playing does nothing.
- `Matrices` changes only in `Update`. To draw a part, multiply the matrix of its joint by the place of the character:
  `animator.Matrices[joint] * world`.

## Frames of an image

A character drawn as an image moves by showing one part of it after another. `ImageGrid` gives the parts, and `FrameClip`
says which one belongs to a moment:

```csharp
var grid = new ImageGrid(4, 2); // Columns and rows.
var walk = new FrameClip([
  new ImageFrame(grid.GetSource(0, 0), 0.16f), new ImageFrame(grid.GetSource(1, 0), 0.14f),
  new ImageFrame(grid.GetSource(2, 0), 0.16f), new ImageFrame(grid.GetSource(3, 0), 0.14f)
]);
RectangleF source = walk.Sample(seconds);
```

- The result goes in the `Source` of a [billboard](Graphics.md#billboards). A part that is not in a grid is any
  `RectangleF`, from (0, 0) at the top left to (1, 1) at the bottom right.
- Each frame has its own time, in seconds.
- `PlaybackMode.Loop`, the default, starts over, and exactly at the end it shows the first frame. `PlaybackMode.Once`
  stays in the last one.
- A clip has no time of its own: the game keeps the seconds of each character, and zero starts again. Any number of them
  can share a clip.
- Draw the frames with the same size and the feet in the same place, because the pivot of the billboard is one for all of
  them.

| Invalid value                                                                | Exception                     |
| ---------------------------------------------------------------------------- | ----------------------------- |
| A clip without frames                                                        | `ArgumentException`           |
| A frame, or a sum of all of them, that is zero, negative, infinite, or `NaN` | `ArgumentOutOfRangeException` |
| A time that is negative, infinite, or `NaN`                                  | `ArgumentOutOfRangeException` |
| A grid with less than one column or row, or a part outside it                | `ArgumentOutOfRangeException` |

The [images showcase](prototypes/images/Home.md) plays several of these clips.

The [animation showcase](prototypes/animation/Home.md) puts an animator beside a sampled clip.
