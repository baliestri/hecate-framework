# Assets

`Sylphie.Assets` reads files into plain data: models and animations from binary glTF, fonts from TrueType, images
from PNG, sounds from WAV, and music from OGG. It does not know the GPU or the sound card, so the same files can be
checked by tests.

## Example

This complete `Program.cs` loads the shapes of the [scene showcase](prototypes/scene/Home.md) and the font of the
prototypes, from the root of the repository:

```csharp
using System;
using System.Linq;
using Sylphie.Assets;

var model = ModelLoader.Load("src/prototype/Prototype.Scene/Assets/shapes.glb");
var tower = model.Nodes.Single(node => node.Name == "Tower");
var mesh = model.Meshes[tower.Mesh!.Value];
Console.WriteLine(model.Nodes.Count);        // 5
Console.WriteLine(mesh.Indices.Length % 3);  // 0

var font = FontLoader.Load("src/prototype/Fonts/VarelaRound-Regular.ttf", 22);
Console.WriteLine(font.Image.Width);               // 512
Console.WriteLine(font.Glyphs.ContainsKey('ç'));   // True
Console.WriteLine(font.Image.Pixels.Length == font.Image.Width * font.Image.Height * 4); // True

try { ModelLoader.Load("missing.glb"); }
catch (AssetException) { Console.WriteLine("missing model"); } // missing model
```

## Reading from memory

Every loader also has a `Read`, which takes the whole content of a file and a name for the message of an error. `Load`
only reads the file and calls it. Use `Read` for what does not come from the disk, such as a download. It does not
change the content that it receives.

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

- `FontLoader.Load` draws the characters once, in white, at the given line size in pixels. Another size needs another
  load.
- It includes the Latin letters with their accents, digits, punctuation, dashes, curved quotes, the bullet, the
  ellipsis, and the euro sign, as long as the font has them.
- The image is 512 pixels wide, as tall as needed, and has a solid block at its corner, which lets
  [UI](UI.md) draw plain shapes with the same image.

## Images

`ImageLoader.Load` returns an `ImageData`, with the red, green, blue, and alpha of each pixel. The colors are already
multiplied by the alpha, so an image has no dark outline when it is stretched. Fonts use the same format.

## Sounds

`SoundLoader.Load` returns a `SoundData`, with samples from -1 to 1, in mono or stereo.

- A WAV file can have 16 or 24 bits, or 32 bits in floating point.
- It must have 48000 samples per second, the only rate that Sylphie uses. The error says which one the file has.

Many sounds come with 44100. This converts one, with [FFmpeg](https://ffmpeg.org):

```bash
ffmpeg -i original.wav -ar 48000 -c:a pcm_s16le converted.wav
```

## Music

`MusicLoader.Load` returns a `MusicData`, which stays compressed in memory: three minutes would take 69 MB as samples,
and take about 3 MB like this. `Open` returns a `MusicReader`, which decodes a block at a time, always in stereo. The
[mixer](Audio.md#music) opens and disposes of its readers by itself.

- An OGG file must have Vorbis inside, in mono or stereo, with 48000 samples per second.
- The loader checks the whole file, and refuses one that is damaged or not complete.

This converts any music:

```bash
ffmpeg -i original.mp3 -vn -ar 48000 -c:a libvorbis -q:a 5 converted.ogg
```

## Errors

Every failure, from a missing file to an unsupported curve, throws `AssetException` with the path in the message and
the original error inside it.

## Models from Blender

Export as glTF Binary with +Y up and modifiers applied. Name the objects, because games find them by name, and keep
the scale of animated nodes equal to 1: a [skeleton](Animation.md#skeleton) refuses anything else. The scene showcase
builds its file [with a script](prototypes/scene/Home.md#the-model).
