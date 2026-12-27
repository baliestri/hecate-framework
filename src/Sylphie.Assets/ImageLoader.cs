// Copyright (c) Bruno Sales <me@baliestri.dev>. All rights reserved.
// See the LICENSE file in the repository root for full license text.

using StbImageSharp;

namespace Sylphie.Assets;

/// <summary>Loads images from PNG files.</summary>
public static class ImageLoader {
  /// <summary>Loads the image of a PNG file.</summary>
  /// <exception cref="AssetException">The file cannot be read or is not an image.</exception>
  public static ImageData Load(string path) {
    ArgumentException.ThrowIfNullOrWhiteSpace(path);
    try {
      var image = ImageResult.FromMemory(File.ReadAllBytes(path), ColorComponents.RedGreenBlueAlpha);
      MultiplyByAlpha(image.Data);
      return new ImageData(image.Width, image.Height, image.Data);
    }
    // The decoder reports broken files with several types of exception.
    catch (Exception error) when (error is not OutOfMemoryException) {
      throw new AssetException($"Cannot load image '{path}': {error.Message}", error);
    }
  }

  private static void MultiplyByAlpha(Span<byte> pixels) {
    for (var index = 0; index < pixels.Length; index += 4) {
      var alpha = pixels[index + 3];
      for (var channel = index; channel < index + 3; channel++)
        pixels[channel] = (byte)((pixels[channel] * alpha + 127) / 255);
    }
  }
}
