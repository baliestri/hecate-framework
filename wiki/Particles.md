# Particles

`Sylphie.Particles` moves many small things that live for a short time, such as smoke, sparks, and rain. An effect is
only data, and the module calculates where each particle is. It draws nothing and depends on no other module, so it also
runs without a window.

## Example

This complete `Program.cs` throws ten sparks and follows them until the last one is gone:

```csharp
using System;
using System.Numerics;
using Sylphie.Particles;

var sparks = new ParticleEffect {
  Capacity = 10,
  Burst = 10,
  Lifetime = new FloatRange(0.5f, 1),
  Shape = EmitterShape.Cone(angle: 0.6f),
  Speed = new FloatRange(3, 5),
  Acceleration = new Vector3(0, -9.8f, 0),
  Size = new FloatRange(0.1f),
  Opacity = new Curve((0, 1), (0.7f, 1), (1, 0))
};

var emitter = new ParticleEmitter(sparks, seed: 1);
emitter.Play();
emitter.Update(0.25f);
Console.WriteLine(emitter.AliveCount); // 10
Console.WriteLine(emitter.Particles[0].Position.Y > 0); // True

emitter.Update(0.75f);
Console.WriteLine(emitter.IsAlive); // False
```

To show them, [`ParticleExtractor`](Engine.md#extraction) copies the particles to a frame, as
[billboards](Graphics.md#billboards).

## Effects

A `ParticleEffect` never changes, so one can be shared by any number of emitters, and `with` makes a variation of it.

| Property                           | Default   | Meaning                                                                              |
| ---------------------------------- | --------- | ------------------------------------------------------------------------------------ |
| `Capacity`                         | Required  | Most particles alive at the same time                                                |
| `Lifetime`                         | Required  | Seconds that each one lives                                                          |
| `Burst`                            | 0         | Particles born together at the start                                                 |
| `Rate`                             | 0         | Particles born in each second, one by one                                            |
| `Duration`                         | Null      | Seconds that `Rate` lasts, or null to go on until `Stop`                             |
| `Shape`                            | A point   | Where they are born, and to where they go                                            |
| `IsLocal`                          | False     | Whether they [follow the emitter](#world-and-local)                                  |
| `Speed`, `SpeedOverLife`           | 0, 1      | Meters per second in the direction that each one is born with                        |
| `Acceleration`                     | None      | Meters per second squared, always along the axes of the world                        |
| `Size`, `SizeOverLife`             | 1, 1      | Height in meters                                                                     |
| `Aspect`                           | 1         | Width divided by the height                                                          |
| `Rotation`, `Spin`, `SpinOverLife` | 0, 0, 1   | Radians at birth and radians per second, on the screen                               |
| `Color`, `Opacity`                 | White, 1  | Linear color and opacity, as they age                                                |
| `Emission`                         | 0         | Light of their own, which is added to the one that they receive; above 1, they glow  |
| `Lighting`                         | `Unlit`   | `Ambient` takes the ambient light of the scene, so smoke gets darker at night        |
| `IsAdditive`                       | False     | Whether they add to what is behind them, such as fire, or cover it, such as smoke    |
| `Source`                           | All of it | Part of the image to show, from (0, 0) at the top left to (1, 1) at the bottom right |

- A `FloatRange` has a minimum and a maximum, and each particle takes one value between them when it is born.
- `EmitterShape.Point` sends them to any side. `EmitterShape.Cone` sends them along the Y axis of the emitter, open by an
  angle, from a disc with a radius. With an angle of 0 they are all parallel, and turning the emitter by π makes them
  fall, which is what rain is.
- A value that makes no sense, or that is infinite or not a number, throws when the effect is created. Nothing is left to
  fail while the game runs.

### Curves

A `Curve` says how a value changes with age, which goes from 0 at birth to 1 at death, whatever the lifetime is. A
`ColorCurve` does the same with a color.

```csharp
var steady = new Curve(1);
var fade = new Curve((0, 0), (0.2f, 1), (1, 0)); // Straight lines between the points.
var blink = new Curve((0, 1), (0.5f, 1), (0.5f, 0)); // Two points at the same age make a jump.
```

- Before the first point and after the last one, the value stays the same.
- At the exact age of a jump, the value is the one of the last point.
- The points must be in order of age, and there must be at least one.

## Emitters

A `ParticleEmitter` starts stopped. It allocates all of its memory when it is created, and nothing after that.

| Member              | Does                                                                                           |
| ------------------- | ---------------------------------------------------------------------------------------------- |
| `Play`              | Starts, with the burst and the duration from the beginning; does nothing while it emits        |
| `Stop`              | Emits nothing else; the particles alive go on to the end                                       |
| `Reset`             | Removes the particles and goes back to when it was created, without moving it                  |
| `Update`            | Advances the time                                                                              |
| `Place`, `Teleport` | [Move](#world-and-local) it                                                                    |
| `IsEmitting`        | Whether more particles will be born                                                            |
| `IsAlive`           | Whether there are particles, or there will be; when it is false, a game can forget the emitter |
| `Particles`         | The ones alive at the end of the last `Update`, from the oldest to the newest                  |

- An effect that has only a burst stops emitting by itself, and so does one with a `Duration`. `Play` can start it again,
  even while the old particles are alive.
- When the emitter is full, the new particles are not born, and the ones alive are never cut short. The capacity of an
  effect that goes on is at least its `Rate` multiplied by its longest `Lifetime`.
- `Update(0)` makes nothing older, but shows the burst of a new start and a change of `Place`.

### Time

The place of a particle is calculated from its age, and not from its place in the last frame. Speeds that change with
age are integrated exactly.

- Particles are born and die at their own moments inside an `Update`. At 20 frames per second, a trail has no steps.
- The same `seed` with the same calls gives the same particles, on any computer with the same instructions. Two emitters
  with the same seed are equal, so give each one its own.
- Dividing the same time into other updates gives the same particles, except for rounding, while the emitter stays in
  the same place.
- A very long `Update`, such as after a pause, gives the same as many small ones, and costs one step for each particle
  born in it. Limit the time that goes in, as the showcases do.

### World and local

`Place` is a matrix, like the one of a [`Transform`](Engine.md#components).

| `IsLocal` | The particles                                                      | Suits                      |
| --------- | ------------------------------------------------------------------ | -------------------------- |
| False     | Stay in the world after they are born, and the emitter leaves them | Smoke, sparks, and trails  |
| True      | Move, turn, and grow with the emitter                              | An aura around a character |

- In the world, particles are born along the straight line between the last two places, so a fast emitter leaves no
  holes. `Teleport` moves it without leaving any on the way.
- The scale of the matrix changes where particles are born and how far they go, but not their size.
- `Acceleration` ignores the matrix: what falls keeps falling down when the emitter is turned.

## Limits

- Particles are images that face the camera, and do not touch anything. They go through the ground and the walls.
- Where one crosses a surface, the line can be seen. Small or soft particles hide it.
- The CPU does the work. With 10 000 particles on a Ryzen 5 5600G, `Update`
  [takes](Graphics.md#how-the-times-were-measured) 0.2 ms, the extraction less than 0.1 ms, and drawing them 0.9 ms of
  the CPU, most of it to put them in order.
