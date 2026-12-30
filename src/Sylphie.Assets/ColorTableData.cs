// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Sylphie.Assets;

/// <summary>Table that says the final color for each color of an image, both of them in sRGB.</summary>
/// <param name="Size">
///   Steps of each side, from <see cref="LEAST_SIZE" /> to <see cref="GREATEST_SIZE" />. The first is for 0, and the
///   last for 1.
/// </param>
/// <param name="Values">
///   Red, green, and blue of each color, from 0 to 1. The red of the color that is looked for changes first, then the
///   green, and then the blue.
/// </param>
public sealed record ColorTableData(int Size, float[] Values) {
  /// <summary>Fewest steps that a side can have.</summary>
  public const int LEAST_SIZE = 2;

  /// <summary>Most steps that a side can have.</summary>
  public const int GREATEST_SIZE = 65;
}
