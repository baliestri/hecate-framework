// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Sylphie.Assets;

namespace Sylphie.UI;

/// <summary>Makes smaller versions of an image, because one drawn at less than half of its size loses thin lines.</summary>
internal static class ImageReducer {
  /// <summary>Larger images are pictures, whose versions would take too much of the atlas.</summary>
  private const int MAXIMUM = 256;

  private const int MINIMUM = 8;

  /// <summary>Returns the image and its versions, each with half of the size of the previous one.</summary>
  internal static ImageData[] Reduce(ImageData image) {
    var versions = new List<ImageData> { image };
    while (image is { Width: <= MAXIMUM and >= MINIMUM * 2, Height: <= MAXIMUM and >= MINIMUM * 2 } &&
           (image.Width | image.Height) % 2 == 0)
      versions.Add(image = Halve(image));

    return [.. versions];
  }

  private static ImageData Halve(ImageData image) {
    var (width, height, row) = (image.Width / 2, image.Height / 2, image.Width * 4);
    var pixels = new byte[width * height * 4];
    for (var y = 0; y < height; y++)
      for (var x = 0; x < width * 4; x++) {
        var source = y * 2 * row + x / 4 * 8 + x % 4;
        // The colors are already multiplied by the alpha, so each channel has a plain average.
        pixels[y * width * 4 + x] = (byte)((image.Pixels[source] + image.Pixels[source + 4] +
                                            image.Pixels[source + row] + image.Pixels[source + row + 4] + 2) / 4);
      }

    return new ImageData(width, height, pixels);
  }
}
