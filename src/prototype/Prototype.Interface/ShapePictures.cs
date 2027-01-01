// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Sylphie.UI;

namespace Prototype.Interface;

/// <summary>Picture of each shape.</summary>
public static class ShapePictures {
  private readonly static Dictionary<Shape, ImageFile> _files = Enum.GetValues<Shape>().ToDictionary(shape => shape,
    shape => new ImageFile(Path.Combine("Assets", "shapes", $"{shape}.png")));

  /// <summary>Picture that fills its whole frame, unlike the shapes.</summary>
  public static ImageFile Landscape { get; } = new(Path.Combine("Assets", "shapes", "Landscape.png"));

  /// <summary>Every picture, for the atlas.</summary>
  public static IEnumerable<ImageFile> All => [.. _files.Values, Landscape];

  /// <summary>Returns the picture of a shape.</summary>
  public static ImageFile Get(Shape shape)
    => _files[shape];
}
