// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Drawing;
using Sylphie.Assets;

namespace Sylphie.UI;

/// <summary>Calculates how far each pixel is from a character, which gives it outlines and soft shadows.</summary>
internal static class DistanceField {
  /// <summary>Value of the image at the edge of the character. The ones inside are larger.</summary>
  /// <remarks>The shader of the overlay has the same value.</remarks>
  internal const float EDGE = 0.75f;

  /// <summary>Returns the distance from each pixel to the edge, in pixels. Everywhere inside it is -0.5.</summary>
  /// <param name="image">Image with the character, whose opacity tells how much of each pixel it covers.</param>
  /// <param name="source">Place of the character in the image.</param>
  /// <param name="margin">Pixels to add at each side.</param>
  internal static float[] Measure(ImageData image, Rectangle source, int margin) {
    var (width, height) = (source.Width + margin * 2, source.Height + margin * 2);
    var distances = new float[width * height];
    // The nearest pixel of the character in the same column, and then in the whole image.
    var rows = new int[width * height];
    var nearest = new Envelope(Math.Max(width, height));
    for (var x = 0; x < width; x++) {
      nearest.Clear();
      for (var y = 0; y < height; y++)
        if (Cover(x, y) is > 0 and var coverage) { nearest.Add(y, (1 - coverage) * (1 - coverage)); }

      for (var y = 0; y < height; y++)
        (rows[y * width + x], distances[y * width + x]) = nearest.Find(y);
    }

    for (var y = 0; y < height; y++) {
      var row = distances.AsSpan(y * width, width);
      nearest.Clear();
      for (var x = 0; x < width; x++)
        if (float.IsFinite(row[x])) { nearest.Add(x, row[x]); }

      for (var x = 0; x < width; x++) {
        var (column, squared) = nearest.Find(x);
        row[x] = float.IsFinite(squared) ? FindEdge(x, y, column, rows[y * width + column]) : squared;
      }
    }

    return distances;

    // Returns the distance to the edge, which may be nearer in a pixel beside the nearest one.
    float FindEdge(int x, int y, int column, int nearestRow) {
      var least = float.PositiveInfinity;
      for (var beside = 0; beside < 9; beside++) {
        var (otherX, otherY) = (column + beside % 3 - 1, nearestRow + beside / 3 - 1);
        var coverage = Cover(otherX, otherY);
        if (coverage <= 0) { continue; }

        // What the pixel covers tells where the edge is inside it, which is longer in a diagonal.
        var (right, down) = (Math.Abs(x - otherX), Math.Abs(y - otherY));
        var distance = MathF.Sqrt(right * right + down * down);
        least = MathF.Min(least, distance + (0.5f - coverage) * (distance > 0 ? (right + down) / distance : 1));
      }

      return MathF.Max(-0.5f, least);
    }

    float Cover(int x, int y) {
      (x, y) = (x - margin, y - margin);
      return x < 0 || y < 0 || x >= source.Width || y >= source.Height
        ? 0
        : image.Pixels[((source.Y + y) * image.Width + source.X + x) * 4 + 3] / 255f;
    }
  }

  /// <summary>Returns an image of the distances.</summary>
  /// <param name="image">Image with the character, whose opacity tells how much of each pixel it covers.</param>
  /// <param name="source">Place of the character in the image.</param>
  /// <param name="margin">Pixels to add at each side.</param>
  /// <param name="range">Distance between the lightest and the darkest values, in pixels.</param>
  internal static ImageData Draw(ImageData image, Rectangle source, int margin, float range) {
    var distances = Measure(image, source, margin);
    var pixels = new byte[distances.Length * 4];
    for (var index = 0; index < distances.Length; index++) {
      var value = Math.Clamp(EDGE - distances[index] / range, 0, 1);
      pixels.AsSpan(index * 4, 4).Fill((byte)MathF.Round(value * byte.MaxValue));
    }

    return new ImageData(source.Width + margin * 2, source.Height + margin * 2, pixels);
  }

  /// <summary>
  ///   Finds which of several pixels of a line is the nearest, when each one starts with some distance. From "Distance
  ///   Transforms of Sampled Functions", by Pedro Felzenszwalb and Daniel Huttenlocher.
  /// </summary>
  private sealed class Envelope(int capacity) {
    private readonly float[] _limits = new float[capacity];
    private readonly int[] _places = new int[capacity];
    private readonly float[] _starts = new float[capacity];
    private int _count;
    private int _current;

    internal void Clear()
      => (_count, _current) = (0, 0);

    /// <summary>Adds a pixel, which is after the previous ones.</summary>
    internal void Add(int place, float start) {
      var limit = float.NegativeInfinity;
      while (_count > 0) {
        // From here on, the new pixel is nearer than the last one.
        var last = _places[_count - 1];
        limit = (start + place * place - _starts[_count - 1] - last * last) / (2f * (place - last));
        if (limit > _limits[_count - 1]) { break; }

        _count--;
        limit = float.NegativeInfinity;
      }

      (_places[_count], _starts[_count], _limits[_count]) = (place, start, limit);
      _count++;
    }

    /// <summary>Returns the nearest pixel and its squared distance. The places come in order.</summary>
    internal (int Place, float Squared) Find(int place) {
      if (_count == 0) { return (0, float.PositiveInfinity); }

      while (_current + 1 < _count &&
             _limits[_current + 1] < place) _current++;

      var distance = place - _places[_current];
      return (_places[_current], distance * distance + _starts[_current]);
    }
  }
}
