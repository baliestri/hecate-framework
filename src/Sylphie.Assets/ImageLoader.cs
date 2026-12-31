// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using StbImageSharp;

namespace Sylphie.Assets;

/// <summary>Loads images from PNG files.</summary>
public static class ImageLoader {
  /// <summary>Loads the image of a PNG file.</summary>
  /// <exception cref="AssetException">The file cannot be read or is not an image.</exception>
  public static ImageData Load(string path)
    => Read(AssetFile.Read(path, "image"), path);

  /// <summary>Reads an image that is already in memory.</summary>
  /// <param name="content">Whole content of the file, which does not change.</param>
  /// <param name="name">Name of the file, for the message of an error.</param>
  /// <exception cref="AssetException">The content is not an image.</exception>
  public static ImageData Read(byte[] content, string name) {
    ArgumentNullException.ThrowIfNull(content);
    ArgumentException.ThrowIfNullOrWhiteSpace(name);
    try {
      var image = Decode(content);
      MultiplyByAlpha(image.Data);
      return new ImageData(image.Width, image.Height, image.Data);
    }
    // The decoder reports broken files with several types of exception.
    catch (Exception error) when (error is not OutOfMemoryException) {
      throw new AssetException($"Cannot load image '{name}': {error.Message}", error);
    }
  }

  /// <summary>Returns the pixels as they are in the file, without multiplying the colors by the alpha.</summary>
  internal static ImageResult Decode(byte[] content)
    => ImageResult.FromMemory(content, ColorComponents.RedGreenBlueAlpha);

  private static void MultiplyByAlpha(Span<byte> pixels) {
    for (var index = 0; index < pixels.Length; index += 4) {
      var alpha = pixels[index + 3];
      for (var channel = index; channel < index + 3; channel++)
        pixels[channel] = (byte)((pixels[channel] * alpha + 127) / 255);
    }
  }
}
