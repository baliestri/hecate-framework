# Engine

`Sylphie.Engine` joins the other modules to [Roxy DOTS](https://github.com/baliestri/roxy-dots): it has the components
that make an entity visible, the cameras, and the code that turns a World into a [frame](Graphics.md#frames).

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

There are two cameras, and a game chooses the one that suits it. Both look at `Target`. They are an `ICamera`, so a game
can also go from one to the other.

| Camera              | What is far       | Distance to the target                  |
| ------------------- | ----------------- | --------------------------------------- |
| `OrbitCamera`       | Has the same size | 40 meters, or more from a low elevation |
| `PerspectiveCamera` | Is smaller        | Changes with the zoom                   |

A game chooses where both look from when it creates them:

```csharp
var camera = new OrbitCamera { StartingYaw = 0, StartingHeight = 14, Elevation = MathF.PI / 9 };
```

| Value            | Without it | Limits              | Is                                                                                |
| ---------------- | ---------- | ------------------- | --------------------------------------------------------------------------------- |
| `StartingYaw`    | 45°        | A turn to each side | The angle around the target. With 0 the camera is at +Z, and with 90° it is at +X |
| `StartingHeight` | 13 meters  | The ones of `Zoom`  | How many meters fit from the bottom to the top of the screen                      |
| `Elevation`      | 30°        | 10° to 80°          | The angle above the ground, which never changes                                   |

Angles are in radians. Another value, or one that is not finite, throws `ArgumentOutOfRangeException`.

- `Turn` queues turns of 90° from the starting angle. Each one takes `OrbitCamera.TURN_SECONDS` (0.3 s) and plays in
  full. Turns asked for during another one wait, and opposite ones cancel out.
- `Zoom` changes `Height`, which is how many meters fit from the bottom to the top of the screen, one per step, between
  `OrbitCamera.MINIMUM_HEIGHT` (7) and `OrbitCamera.MAXIMUM_HEIGHT` (16). It moves smoothly.
- `Update` advances both. Nothing moves without it.
- `Direction` is the unit vector from the target to the camera, for effects that depend on the side being seen.
- `Right` is the unit vector that points to the right of the screen, along the ground. During a turn, it turns too.
- `Distance` is how far the camera is from the target, such as to choose where the [fog](Graphics.md#fog) starts.
- `GetDepth` is how far a point is from the camera, in the direction that it looks. It is the distance of the fog and of
  the [depth of field](Graphics.md#depth-of-field), and it is negative behind the camera.
- `Planes` has the closest and the farthest distance that appear. The ones of `OrbitCamera` are 0.1 meters and twice its
  `Distance`, which is 80 meters and leaves room for scenes of the size of a room.
- Below 14° of elevation, the `Distance` of `OrbitCamera` grows, up to 57 meters with 10°. At 40 meters, the ground at the
  bottom of the screen would be behind the camera.

To change the camera while the game runs, keep both and give them the same commands. The turn, the zoom, and what is at
the target are then the same in both, as in the [scene showcase](prototypes/scene/Home.md).

### Perspective

```csharp
var camera = new PerspectiveCamera { FieldOfView = MathF.PI / 9 };
```

![The same scene with OrbitCamera, at the left, and with PerspectiveCamera, at the right](prototypes/scene/cameras.png)

- **Field of view:** the angle from the bottom to the top of the screen, from 10° to 60°. It starts at 20°, which shows
  depth and keeps the look of an isometric game. On a flat ground, what is at the top of the screen then has 53% of the
  size of what is at the bottom, 63% with 15°, and 37% with 30°. It is chosen when the camera is created.
- **Zoom:** `Height` is measured at the target, so the zoom moves the camera and keeps the angle. With 20°, the camera is
  20 to 45 meters away. Give the fog and the depth of field the `Distance` of each frame, or the target leaves the focus.
- **Shadows** are less sharp than with `OrbitCamera`, because [their area](Graphics.md#the-area-with-shadows) has all the
  ground on the screen, and there is more of it. At the initial height, with a scene 4 meters tall, it is about 48 meters
  wide instead of 41. A lower elevation makes it larger: 73 meters with 20°, and 171 with 10°.

The [planes](#camera) follow the camera:

| Plane    | Is at                                                                                             |
| -------- | ------------------------------------------------------------------------------------------------- |
| Closest  | A tenth of `Distance`                                                                             |
| Farthest | Where the top of the screen meets a ground that is a fifth of `Distance` below the target         |
|          | 4 times `Distance` at most, which is also where it is when the top of the screen looks at the sky |

Everything on the screen above that ground appears, also tall buildings. A deeper valley, or something very close to the
camera, can be cut. For these scenes, and for a view that is almost level, a game chooses both planes:

```csharp
camera.CustomPlanes = new ClipPlanes(Near: 1, Far: 200); // Null goes back to the ones of the camera.
```

They do not follow the zoom. Planes that are not finite, or without `0 < Near < Far`, throw
`ArgumentOutOfRangeException`.

## Picking

- `GetRay` takes a point of the screen from (0, 0) to (1, 1), the same units as
  [`InputState.Pointer`](Input.md#reading), and returns a [ray](Core.md#rays).
- `Project` goes the other way. Multiply its result by the size of the window to place interface over the scene.
- Both take the proportion between the width and the height of the window, like `GetProjection`.

With `PerspectiveCamera`, and with any `ICamera`, `Project` can return null:

| The point is                       | `Project` returns           |
| ---------------------------------- | --------------------------- |
| In front of the camera, on screen  | From (0, 0) to (1, 1)       |
| In front of the camera, off screen | A point out of these limits |
| Behind the camera, or right at it  | Null                        |

The planes change nothing in it. To leave out what they cut, as the pointer should, ask
`camera.Planes.Contains(camera.GetDepth(point))`.
