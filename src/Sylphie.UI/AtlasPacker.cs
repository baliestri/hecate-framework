// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Drawing;
using Sylphie.Assets;

namespace Sylphie.UI;

/// <summary>Places images side by side in a larger one, each surrounded by a copy of its outer pixels.</summary>
internal static class AtlasPacker {
  /// <summary>Copied pixels, so that a stretched image never shows the one beside it.</summary>
  private const int EDGE = 1;

  /// <summary>Finds a place for each image, in rows that start with the tallest ones.</summary>
  internal static Point[] Pack(IReadOnlyList<(string Path, ImageData Image)> parts, int size, out string? missing) {
    var places = new Point[parts.Count];
    var (x, y, rowHeight) = (0, 0, 0);
    missing = null;
    foreach (var (index, part) in parts.Index().OrderByDescending(part => part.Item.Image.Height)) {
      var (width, height) = (part.Image.Width + 2 * EDGE, part.Image.Height + 2 * EDGE);
      if (x + width > size) { (x, y, rowHeight) = (0, y + rowHeight, 0); }

      if (width > size ||
          y + height > size) {
        missing = part.Path;
        break;
      }

      places[index] = new Point(x + EDGE, y + EDGE);
      x += width;
      rowHeight = Math.Max(rowHeight, height);
    }

    return places;
  }

  internal static void Copy(ImageData image, Span<byte> target, int size, Point place) {
    for (var row = -EDGE; row < image.Height + EDGE; row++) {
      var source = image.Pixels.AsSpan(Math.Clamp(row, 0, image.Height - 1) * image.Width * 4, image.Width * 4);
      var line = target.Slice(((place.Y + row) * size + place.X - EDGE) * 4, (image.Width + 2 * EDGE) * 4);
      source[..4].CopyTo(line);
      source.CopyTo(line[4..]);
      source[^4..].CopyTo(line[^4..]);
    }
  }
}
