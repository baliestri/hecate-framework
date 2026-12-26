# Assets

`Sylphie.Assets` reads files into plain data: models and animations from binary glTF, and fonts from TrueType. It does
not know the GPU, so the same files can be checked by tests.

## Example


```csharp
using System;
using System.Linq;
using Sylphie.Assets;


var model = ModelLoader.Load($"{DIRECTORY}/furniture.glb");
var chair = model.Nodes.Single(node => node.Name == "Chair");
var mesh = model.Meshes[chair.Mesh!.Value];
Console.WriteLine(model.Nodes.Count);        // 8
Console.WriteLine(mesh.Indices.Length % 3);  // 0

var font = FontLoader.Load($"{DIRECTORY}/VarelaRound-Regular.ttf", 22);
Console.WriteLine(font.Width);                     // 512
Console.WriteLine(font.Glyphs.ContainsKey('ç'));   // True
Console.WriteLine(font.Pixels.Length == font.Width * font.Height); // True

try { ModelLoader.Load("missing.glb"); }
catch (AssetException) { Console.WriteLine("missing model"); } // missing model
```

## Models

- `ModelData` has the nodes, meshes, and animations of a file, in the order of the file. Nodes point to their parent
  and to their mesh by index.
- `ModelNode.Local` is relative to the parent and `World` is relative to the model.
- All the primitives of a mesh become a single list of vertices, with the color of each material written in them. There
  are no textures.
- The W of a vertex color is not transparency: it is how much the surface shines by itself, taken from the strength of
  the material's emission. Zero means that only light makes it visible.
- A mesh needs positions and normals.

## Animations

- Each `AnimationTrack` moves one node, with keys for translation, rotation, or both. Scale is ignored.
- Keys are linear. Cubic curves are refused, and stepped ones are accepted only when their value never changes, which
  is how Blender exports a channel that stands still.

[Animation](Animation.md) plays them.

## Fonts

- `FontLoader.Load` draws the characters once, at the given line size in pixels, into an image with one byte of
  coverage per pixel. Another size needs another load.
- It includes the Latin letters with their accents, digits, punctuation, dashes, curved quotes, the bullet, the
  ellipsis, and the euro sign, as long as the font has them.
- The image is 512 pixels wide, as tall as needed, and has a solid block at its corner, which lets
  [UI](UI.md) draw plain shapes with the same image.

## Errors

Every failure, from a missing file to an unsupported curve, throws `AssetException` with the path in the message and
the original error inside it.

## Models from Blender

Export as glTF Binary with +Y up and modifiers applied. Name the objects, because games find them by name, and keep
the scale of animated nodes equal to 1: a [skeleton](Animation.md#skeleton) refuses anything else. The social prototype
