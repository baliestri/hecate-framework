// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Globalization;
using Sylphie.Graphics;

namespace Prototype.Effects;

/// <summary>The shapes of the blur that the showcase goes through, and the text about the one in use.</summary>
public static class ShapePanel {
  private readonly static BlurShape[] _choices = [
    BlurShape.Disc, new(3), new(4), new(5), new(6), new(8)
  ];

  /// <summary>Returns the shape after another one, or the disc after one that is not of the showcase.</summary>
  public static BlurShape GetNext(BlurShape current)
    => _choices[(Array.IndexOf(_choices, current) + 1) % _choices.Length];

  /// <summary>Returns the text about a shape, or nothing for the disc.</summary>
  public static IReadOnlyList<string> Describe(BlurShape shape) {
    if (shape.Sides is 0) { return []; }

    var degrees = float.RadiansToDegrees(shape.Rotation).ToString("0.#", CultureInfo.InvariantCulture);
    return [degrees is "0" or "-0" ? $"Blur: {shape.Sides} sides" : $"Blur: {shape.Sides} sides, turned {degrees}°"];
  }
}
