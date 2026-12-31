// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using SharpGLTF.Schema2;

namespace Sylphie.Assets;

/// <summary>Collects the images that the meshes of a model use, each one once for each way of using it.</summary>
internal sealed class ModelImageList(ModelRoot root) {
  private readonly List<ModelImage> _images = [];
  private readonly Dictionary<(int Image, ImageFilter Filter, bool HasMask), int> _places = [];

  internal IReadOnlyList<ModelImage> Images => _images;

  /// <summary>Returns the place of the image of a surface, and reads it the first time.</summary>
  /// <exception cref="InvalidDataException">The image cannot be read.</exception>
  internal int Add(in ModelSurface surface, Material material) {
    var key = (surface.Image, surface.Filter, surface.Cutoff is not null);
    if (_places.TryGetValue(key, out var place)) { return place; }

    place = _images.Count;
    _images.Add(Read(surface, material));
    _places.Add(key, place);
    return place;
  }

  private ModelImage Read(in ModelSurface surface, Material material) {
    try {
      var image = ImageLoader.Decode(root.LogicalImages[surface.Image].Content.Content.ToArray());
      if (surface.Cutoff is null) { HideAlpha(image.Data); }

      return new ModelImage(image.Width, image.Height, image.Data, surface.Filter);
    }
    catch (Exception error) when (error is not OutOfMemoryException) {
      throw new InvalidDataException(
        $"The image of the material '{ModelSurface.GetName(material)}' is not valid: {error.Message}", error);
    }
  }

  /// <summary>A material without a mask shows even the colors that the alpha hides.</summary>
  private static void HideAlpha(Span<byte> pixels) {
    for (var index = 3; index < pixels.Length; index += 4) pixels[index] = 255;
  }
}
