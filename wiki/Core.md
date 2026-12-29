# Core

`Sylphie.Core` has the small calculations that the other modules and the games share. It depends on nothing.

## Example

```csharp
using System;
using System.Numerics;
using Sylphie.Core;

// A simulation of 20 ticks per second, fed with the time of each frame.
var clock = new FixedStepClock(20);
Console.WriteLine(clock.Advance(0.125)); // 2
Console.WriteLine(clock.Tick);           // 2
Console.WriteLine(clock.Time);           // 2.5
Console.WriteLine(clock.Advance(0.025)); // 1

Console.WriteLine(Easing.SmoothStep(0, 2, 1)); // 0.5

// A ray that points down from above reaches the ground; one that points up does not.
var down = new Ray(new Vector3(1, 10, 2), -Vector3.UnitY);
Console.WriteLine(down.HitPlane(0));                                              // <1, 0, 2>
Console.WriteLine((down with { Direction = Vector3.UnitY }).HitPlane(0) is null); // True

Console.WriteLine(LinearColor.FromRgb(0xFF0000)); // <1, 0, 0, 1>

// A function that is called again when what it read changes.
var health = new Signal<int>(100);
var isOld = false;
using var watcher = new SignalWatcher(() => isOld = true);
Console.WriteLine(watcher.Watch(() => health.Value * 2)); // 200
health.Value -= 10;
Console.WriteLine(isOld); // True
```

## Fixed-step clock

- `Advance` takes the seconds that passed and returns how many ticks were completed, which may be zero. The rest stays
  for the next call, so no time is lost.
- `Tick` is the last complete tick and `Time` adds the part of the next one that already passed, for drawing between
  two ticks.
- After `Advance`, the ticks to simulate go from `Tick - ticks + 1` to `Tick`.
- The clock sets no limit. After a long pause, `Advance` returns every tick that is due.
- Negative time throws `ArgumentOutOfRangeException`.

## Easing

- `SmoothStep(from, to, value)` is 0 up to `from`, 1 after `to`, and a curve without sudden starts between them.
- `Overshoot(value)` goes from 0 to 1 and passes a fifth of the way before the end, which looks like a small bounce.
- `Damp(current, target, rate, seconds)` moves a value toward a target that may change at any time. The result is the
  same for one step of 0.2 s or two of 0.1 s, so it does not depend on the frame rate.

## Colors

`LinearColor.FromRgb` converts a color written as `0xRRGGBB` to the linear space used for lighting, with W equal to 1.
It suits the tint of an instance and the color of a light. The interface uses [`UiColor`](UI.md#canvas) instead.

## Signals

`Signal<T>` holds a value and `SignalList<T>` a list. Both tell who reads them when they change, so a
[screen](Screens.md) follows the state of the game without asking in each frame.

- A property can hide the signal: `get => _health.Value; set => _health.Value = value;`.
- Setting an equal value is not a change. Neither is changing something inside the value.
- `SignalWatcher.Watch` calls a function and notes every signal that it reads. When one of them changes, the watcher
  calls its action once, until the next `Watch`.
- A function that is being watched cannot change signals.
- Signals have no locks. Changing one that is watched by another thread throws.
- Signals keep their watchers in memory until `Dispose`.

## Rays

`Ray.HitPlane(height)` returns where the ray crosses a horizontal plane, or null when it is parallel to the plane or
points away from it. With [`OrbitCamera.GetRay`](Engine.md#picking), it finds the place under the pointer.
