# Engine

`Sylphie.Engine` joins the other modules to [Roxy DOTS](https://github.com/baliestri/roxy-dots): it has the components
that make an entity visible, the isometric camera, and the code that turns a World into a [frame](Graphics.md#frames).

## Example

This complete `Program.cs` finds the entity under the center of the screen and prepares a frame, without a GPU:

```csharp
using System;
using System.Numerics;
using Roxy.Entities;
using Sylphie.Engine;
using Sylphie.Graphics;

const float ASPECT = 16f / 9;

using var world = new RuntimeBuilder().AddModule<EngineModule>().Build().CreateWorld();
var chair = world.Create();
world.Add(chair, new Transform { World = Matrix4x4.CreateTranslation(3, 0, 2) });
world.Add(chair, new MeshRenderer { Mesh = new MeshId(0), Tint = Vector4.One });

var camera = new OrbitCamera { Target = new Vector3(3, 0, 2) };
camera.Turn(1);
camera.Update(OrbitCamera.TURN_SECONDS);

// From the screen to the ground, and back.
var ground = camera.GetRay(new Vector2(0.5f, 0.5f), ASPECT).HitPlane(0)!.Value;
Console.WriteLine($"{ground.X:0.0} {ground.Z:0.0}"); // 3.0 2.0
var point = camera.Project(ground, ASPECT);
Console.WriteLine($"{point.X:0.0} {point.Y:0.0}"); // 0.5 0.5

var frame = new RenderFrame { View = camera.View, Projection = camera.GetProjection(ASPECT) };
var extractor = new RenderExtractor(world);
extractor.Extract(frame);
Console.WriteLine(frame.GetInstances(new MeshId(0)).Length); // 1
```

## Components

| Component      | Holds                                                                                |
| -------------- | ------------------------------------------------------------------------------------ |
| `Transform`    | The matrix of the entity in the world                                                |
| `MeshRenderer` | Which mesh it shows, and a tint that multiplies its colors; `Vector4.One` keeps them |

- Add `EngineModule` to the runtime to register them.
- There is no hierarchy between entities. What follows something else has its matrix calculated by a system.
- A `MeshRenderer` without a tint does not appear, because its fields start at zero, and the W of the tint is the
  [opacity](Graphics.md#transparency).

## Extraction

- `RenderExtractor` adds one instance to the frame for each entity that has both components. It does not clear the
  frame or set the camera and the lights, which belong to the game.
- Create one extractor per World and keep it: it holds a prepared query.
- `CanvasExtractor` copies the rectangles of a [canvas](UI.md#canvas) to the overlay of the frame.
- `ParticleExtractor` adds one [billboard](Graphics.md#billboards) to the frame for each particle of an
  [emitter](Particles.md#emitters). The image is an argument, because Particles does not know the renderer. The emitters
  belong to the game, which updates them before.

## Camera

`OrbitCamera` looks at `Target` from 30° above, without perspective, and starts at 45° from the axes.

- `Turn` queues turns of 90°. Each one takes `TURN_SECONDS` (0.3 s) and plays in full. Turns asked for during another
  one wait, and opposite ones cancel out.
- `Zoom` changes how many meters fit from the bottom to the top of the screen, one per step, between
  `MINIMUM_HEIGHT` (7) and `MAXIMUM_HEIGHT` (16). It starts at 13 and moves smoothly.
- `Update` advances both. Nothing moves without it.
- `Direction` is the unit vector from the target to the camera, for effects that depend on the side being seen.
- `Right` is the unit vector that points to the right of the screen, along the ground. During a turn, it turns too.
- `Distance` is how far the camera is from the target, which is 40 meters, such as to choose where the
  [fog](Graphics.md#fog) starts. The camera sees up to twice as far, which leaves room for scenes of the size of a room.

## Picking

- `GetRay` takes a point of the screen from (0, 0) to (1, 1), the same units as
  [`InputState.Pointer`](Input.md#reading), and returns a [ray](Core.md#rays).
- `Project` goes the other way. Multiply its result by the size of the window to place interface over the scene.
- Both take the proportion between the width and the height of the window, like `GetProjection`.
