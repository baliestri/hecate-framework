// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Hecate.Assets;

namespace Hecate.Graphics;

/// <summary>An image that is valid for the scene, whatever it came from.</summary>
internal sealed class ImageSource {
  /// <summary>Most pixels of each side, which Direct3D 12 accepts.</summary>
  internal const int GREATEST_SIDE = 16384;

  /// <summary>Bytes of each pixel.</summary>
  internal const int PIXEL_SIZE = 4;

  private readonly bool _isMultiplied;
  private readonly byte[] _pixels;

  private ImageSource(int width, int height, byte[] pixels, ImageFilter filter, bool isMultiplied, string parameter) {
    if (filter is not (ImageFilter.Linear or ImageFilter.Nearest)) {
      throw new ArgumentOutOfRangeException(parameter, filter, "There is no such filter.");
    }

    if (width is < 1 or > GREATEST_SIDE ||
        height is < 1 or > GREATEST_SIDE) {
      throw new ArgumentOutOfRangeException(parameter,
        $"The image has {width} x {height} pixels, and each side must have from 1 to {GREATEST_SIDE}.");
    }

    var size = width * height * PIXEL_SIZE; // At most 1 GB, because of the limit of each side.
    if (pixels.Length != size) {
      throw new ArgumentOutOfRangeException(parameter,
        $"An image of {width} x {height} pixels has {size} bytes, and not {pixels.Length}.");
    }

    (Width, Height, Filter, _pixels, _isMultiplied) = (width, height, filter, pixels, isMultiplied);
  }

  internal int Width { get; }
  internal int Height { get; }
  internal ImageFilter Filter { get; }

  internal ImageRows Rows => new(Width * PIXEL_SIZE, Height);

  /// <exception cref="ArgumentOutOfRangeException">The size, the number of pixels, or the filter is not valid.</exception>
  internal static ImageSource Create(ImageData image, ImageFilter filter, string parameter) {
    ArgumentNullException.ThrowIfNull(image, parameter);
    ArgumentNullException.ThrowIfNull(image.Pixels, parameter);
    return new ImageSource(image.Width, image.Height, image.Pixels, filter, true, parameter);
  }

  /// <inheritdoc cref="Create(ImageData, ImageFilter, string)" />
  internal static ImageSource Create(ModelImage image, string parameter) {
    ArgumentNullException.ThrowIfNull(image, parameter);
    ArgumentNullException.ThrowIfNull(image.Pixels, parameter);
    return new ImageSource(image.Width, image.Height, image.Pixels, image.Filter, false, parameter);
  }

  /// <summary>Writes rows as the GPU reads them, each one at a multiple of the pitch.</summary>
  /// <param name="row">First row.</param>
  /// <param name="rows">Number of rows.</param>
  /// <param name="target">Where they go. What completes each row does not change.</param>
  /// <param name="pitch">Bytes from the start of a row to the start of the next one.</param>
  internal void Write(int row, int rows, Span<byte> target, int pitch) {
    var size = Rows.RowSize;
    for (var index = 0; index < rows; index++)
      SceneImage.Encode(_pixels.AsSpan((row + index) * size, size), target.Slice(index * pitch, size), _isMultiplied);
  }
}
