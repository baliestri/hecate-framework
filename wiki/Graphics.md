# Graphics

`Sylphie.Graphics` draws a frame with Direct3D 12, through SDL GPU. A frame is plain data that says what to show, and
the renderer decides how, so building one needs no GPU.

## Example

This complete `Program.cs` draws one triangle lit by a lamp and saves it as a PNG file:

```csharp
using System;
using System.IO;
using System.Numerics;
using Sylphie.Assets;
using Sylphie.Core;
using Sylphie.Graphics;
using Sylphie.Platform;

using var window = new SdlWindow(640, 360, "Capture");
using var device = new GpuDevice(window);
using var renderer = new SceneRenderer(device, Path.Combine(AppContext.BaseDirectory, "Shaders"));

var white = new Vector4(1, 1, 1, 0); // W of a vertex is emission.
var triangle = renderer.AddMesh(new MeshData("Triangle", [
  new MeshVertex(new Vector3(-1, -1, 0), Vector3.UnitZ, white),
  new MeshVertex(new Vector3(1, -1, 0), Vector3.UnitZ, white),
  new MeshVertex(new Vector3(0, 1, 0), Vector3.UnitZ, white)
], [0, 1, 2]));

var frame = new RenderFrame {
  View = Matrix4x4.CreateLookAt(new Vector3(0, 0, 5), Vector3.Zero, Vector3.UnitY),
  Projection = Matrix4x4.CreateOrthographic(16f / 9 * 3, 3, 0.1f, 10)
};
frame.AddInstance(triangle, new MeshInstance(Matrix4x4.Identity, LinearColor.FromRgb(0x5FD9B4)));
frame.AddLight(new PointLight(new Vector3(0, 0, 1), 4, new Vector3(3, 2, 1)));
renderer.Capture(frame, 640, 360, "triangle.png");
Console.WriteLine(File.Exists("triangle.png")); // True
```

## Device and renderer

- `GpuDevice` belongs to one window and `SceneRenderer` to one device. See the
  [order of disposal](Platform.md#rules-of-use).
- The renderer takes the directory of the compiled shaders. They are built from HLSL by `dxc` together with the project
  and copied to `Shaders`, next to the executable.
- `SetVerticalSync(false)` draws as fast as possible, for measurements. VSync is on by default.
- A debug build of the module turns on the validation of Direct3D 12.

## Meshes

- `AddMesh` sends a mesh to the GPU at once and returns the `MeshId` used in frames. It suits a few meshes at the start
  of a program; [sending in parts](#sending-in-parts) suits the others.
- `RemoveMesh` releases a mesh, even right after a frame that uses it. The meshes that are left are released with the
  renderer.
- The number of a `MeshId` never comes back. A frame with a mesh that was removed throws `ArgumentException` in `Render`
  and in `Capture`, before anything is drawn, and so does removing it again. Destroy the entities that use a mesh before
  removing it.
- Triangles are visible from the side where their vertices run counterclockwise, as in glTF.
- A mesh without vertices or indices throws `ArgumentException`.

### Sending in parts

`BeginUpload` returns a `MeshUpload`, which sends many meshes without stopping a frame:

```csharp
using var upload = renderer.BeginUpload(model.Meshes);
while (upload.Advance()) { DrawFrame(upload.Progress); } // One part in each frame.

var meshes = upload.Complete(); // In the same order.
```

- Each call to `Advance` sends at most 4 MB, or what `bytesPerFrame` says, and divides a mesh that is larger than that.
- It also starts at most 8 buffers, which is 4 meshes, because creating one takes time whatever its size. A game that
  only shows a loading screen can call `Advance` more than once in a frame.
- `Complete` gives the meshes to the renderer. From then on, the game is who removes them.
- Disposing of an upload before `Complete` releases what it sent.

On an RTX 3060, sending a mesh with 1 million vertices takes 0.6 ms in most frames, and 3 ms in the one that creates its
buffer. A thousand small meshes take 250 calls of up to 3 ms.

The first upload of a program takes longer, because .NET prepares code when it runs for the first time. In the
[scene showcase](prototypes/scene/Home.md), the first scene has a frame of about 50 ms, and most of the others stay
below 4 ms.

## Frames

`RenderFrame` is made to be reused: `Clear` empties the instances, the lights, and the overlay, and keeps the memory,
the matrices, and the colors. It only forgets the meshes that the last frame did not draw.

| Member                        | Meaning                                                                                 |
| ----------------------------- | --------------------------------------------------------------------------------------- |
| `View`, `Projection`          | The camera; [`OrbitCamera`](Engine.md#camera) provides both                             |
| `AddInstance`                 | One copy of a mesh, with its matrix and a tint: a color and an [opacity](#transparency) |
| `AddLight`                    | A point light with a position, a radius, and a color; at most 256                       |
| `SunDirection`, `SunColor`    | The sun; the direction is a unit vector from the scene **to** the sun                   |
| `AmbientSky`, `AmbientGround` | Light that comes from above and from below, everywhere                                  |
| `AddOverlay`                  | A rectangle over the scene; [UI](UI.md) produces them                                   |

Every rectangle of the overlay shows a part of one image, which `SceneRenderer.SetOverlayImage` receives as an
[`ImageData`](Assets.md#images). Its color multiplies the one of the image, and nothing is drawn outside its clip area.

- Opaque instances of the same mesh are drawn together, whatever the order in which they were added.
- Colors of lights can go above 1.
- A light has no effect from its radius on. Only the sun casts shadows.

### Many lights

A frame accepts `RenderFrame.MAXIMUM_LIGHTS` point lights, which is 256, and one more throws
`InvalidOperationException`. What they cost depends on how many reach the same place, not on how many there are:

- The renderer divides the ground into square cells, and each part of the scene calculates only the lights whose radius
  reaches its cell. A smaller radius is what makes a light cheaper.
- A cell has 1 meter on each side while the lights are within about 30 meters. There are at most 32 × 32 cells, so they
  grow when the lights are more spread.
- The height does not count. Lights on several floors of a building, one over the other, are all calculated in each of
  the floors.

### Transparency

The W of the tint of an instance is its opacity. It makes a solid object vanish little by little, such as a wall that
hides the scene, or shows the ghost of something that is being placed:

```csharp
var ghost = LinearColor.FromRgb(0x5FD9B4) with { W = 0.4f };
frame.AddInstance(mesh, new MeshInstance(place, ghost));
```

| W                    | Result          |
| -------------------- | --------------- |
| 1 or more            | Opaque          |
| Between 0 and 1      | Transparent     |
| 0 or less, and `NaN` | Does not appear |

What is transparent is drawn after everything opaque, from the farthest to the closest:

- **Itself:** only the closest surface of the instance appears. A piece of furniture that vanishes does not show what it
  has inside, and a model made of several instances shows each one through the others.
- **Order:** the distance is the one of the center of the box around the instance, in the direction that the camera
  looks. Equal distances follow the number of the mesh, and then the order in which the instances were added.
- **Light:** it receives light and shadows as if it were opaque. Emission vanishes with the color, and the glow around
  it before that, because bloom only takes what is bright enough.
- **Shadow and ambient occlusion:** both get weaker together with the opacity, in 25 and in 16 steps. In a slow change
  the steps of a dark shadow can be noticed. Where the shadows of two transparent instances meet, they do not add up.
- **Opacity of 0:** the instance casts no shadow, but still counts for [the area with
  shadows](#the-area-with-shadows) while it is in the frame, so that the other shadows stay as they are. Do not add
  what will not come back.

The order is of whole instances, which has limits:

- Where two transparent instances cross, one can hide the other instead of showing it.
- The center of something large, or much larger than what is next to it, can be farther than the part that is seen. What
  should appear through it is hidden.

The final color is multiplied by the opacity once, in linear space, at the end of the shader, and is blended before bloom
and tone mapping.

Each transparent instance is drawn by itself, twice, while the opaque ones are drawn together for each mesh. With 2000
instances on an RTX 3060, at 1920 × 1080, a frame takes 0.5 ms of the CPU when all of them are opaque, 1.4 ms with 10%
transparent, and 3 ms when all of them are.

## Rendering

- `Render` draws and presents. It returns false when there was nothing to show, such as with the window minimized.
  Nothing waits for VSync in that case, so the loop should pause by itself.
- `Capture` draws outside the window, at any size, waits for the GPU, and writes a PNG file. The window may stay
  hidden behind others.
- Each frame goes through the shadow map of the sun, ambient occlusion, the scene with 4× MSAA, what is transparent in
  it, bloom, and tone mapping. The overlay comes last and none of them changes its colors.

### The area with shadows

The shadow map is a square of 4096 × 4096 texels seen from the sun. In every frame, the renderer places it over what the
camera sees, so a scene can have any size and be anywhere, and a game sets nothing.

- The area surrounds the part of the view between the lowest and the highest point of all the instances. With
  [`OrbitCamera`](Engine.md#camera) at its initial height and a scene 4 meters tall, that is about 40 meters, with 1 cm
  for each texel.
- It follows the zoom: the closer the camera, the sharper the shadows. Moving or turning the camera keeps the edges of
  still shadows as they are, because the area moves in whole texels.
- Something outside the screen casts its shadow into it, however far it is.
- The taller the scene, the larger the area and the softer the shadows, even when what is tall is not on the screen. A
  scene 30 meters tall has about 2 cm for each texel.
- With a perspective, the area surrounds everything up to the far plane, so keep that plane as near as the scene allows.
