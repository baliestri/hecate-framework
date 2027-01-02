// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Hecate.Graphics;

/// <summary>Gives a number to each image of the scene.</summary>
/// <typeparam name="T">What is kept for each image.</typeparam>
/// <param name="next">Number of the first one.</param>
internal sealed class ImageRegistry<T>(int next = 0) : ResourceRegistry<T>("image", next) {
  internal T this[ImageId image] => Get(image.Index);

  /// <exception cref="OverflowException">There are no more numbers.</exception>
  internal ImageId Add(T image)
    => new(AddItem(image));

  /// <summary>Gives a number to each one of several images, or to none of them when this fails.</summary>
  /// <exception cref="OverflowException">There are not enough numbers.</exception>
  internal ImageId[] Add(ReadOnlySpan<T> images) {
    var result = new ImageId[images.Length];
    Reserve(images.Length);
    for (var index = 0; index < result.Length; index++) result[index] = Add(images[index]);

    return result;
  }

  /// <summary>Forgets an image, and returns what was kept for it.</summary>
  /// <exception cref="ArgumentException">There is no such image.</exception>
  internal T Remove(ImageId image)
    => RemoveItem(image.Index);

  internal bool Contains(ImageId image)
    => HasItem(image.Index);

  /// <summary>Checks that an image can be used.</summary>
  /// <exception cref="ArgumentException">It was removed, or never existed.</exception>
  internal void Verify(ImageId image, string parameter) {
    if (!Contains(image)) {
      throw new ArgumentException($"There is no image {image.Index}: it was removed or never existed.", parameter);
    }
  }

  /// <summary>Checks that every image of a frame can be drawn.</summary>
  /// <exception cref="ArgumentException">One of them was removed, or never existed.</exception>
  internal void Verify(RenderFrame frame) {
    ImageId? last = null;
    foreach (ref readonly var billboard in frame.Billboards) {
      // Most of the neighbors share an image.
      if (billboard.Image is not { } image ||
          image == last) { continue; }

      VerifyItem(image.Index, nameof(frame));
      last = image;
    }
  }
}
