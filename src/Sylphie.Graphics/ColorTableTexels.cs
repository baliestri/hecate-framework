// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Runtime.InteropServices;
using Sylphie.Assets;

namespace Sylphie.Graphics;

/// <summary>The texels of the texture of a color table.</summary>
/// <param name="Size">Texels of each side, which can be more than the steps of the table.</param>
/// <param name="Values">Red, green, blue, and a value that nothing reads, with 16 bits each, for each texel.</param>
[StructLayout(LayoutKind.Auto)]
internal readonly record struct ColorTableTexels(int Size, ushort[] Values) {
  /// <summary>
  ///   Fewest texels of each side. The GPU only knows 256 places between two of them, so with less than this the colors
  ///   between two steps would be seen to jump.
  /// </summary>
  internal const int LEAST_SIZE = 17;

  /// <summary>Returns the texels of a table, which does not change.</summary>
  /// <remarks>What is below 0 or above 1 is cut.</remarks>
  /// <exception cref="ArgumentOutOfRangeException">
  ///   There is no such size, or the number of values is not the one of it.
  /// </exception>
  /// <exception cref="ArgumentException">A value is not finite.</exception>
  internal static ColorTableTexels Create(ColorTableData table) {
    var (size, values) = table;
    ArgumentNullException.ThrowIfNull(values, nameof(table));
    ArgumentOutOfRangeException.ThrowIfLessThan(size, ColorTableData.LEAST_SIZE, nameof(table));
    ArgumentOutOfRangeException.ThrowIfGreaterThan(size, ColorTableData.GREATEST_SIZE, nameof(table));
    ArgumentOutOfRangeException.ThrowIfNotEqual(values.Length, size * size * size * 3, nameof(table));
    var texels = new ushort[size * size * size * 4];
    for (var (read, write) = (0, 0); read < values.Length; read += 3, write += 4) {
      for (var channel = 0; channel < 3; channel++) {
        var value = values[read + channel];
        if (!float.IsFinite(value)) {
          throw new ArgumentException($"The color {read / 3} of the table has a value that is not finite.",
            nameof(table));
        }

        texels[write + channel] = (ushort)MathF.Round(Math.Clamp(value, 0, 1) * ushort.MaxValue);
      }

      texels[write + 3] = ushort.MaxValue;
    }

    return size < LEAST_SIZE ? Enlarge(texels, size) : new ColorTableTexels(size, texels);
  }

  /// <summary>
  ///   Puts the same number of texels between every two steps, with the colors that are already between them.
  /// </summary>
  private static ColorTableTexels Enlarge(ReadOnlySpan<ushort> texels, int size) {
    var parts = (LEAST_SIZE - 1 + size - 2) / (size - 1);
    var side = (size - 1) * parts + 1;
    var enlarged = new ushort[side * side * side * 4];
    for (var index = 0; index < enlarged.Length; index++) {
      var (texel, channel) = Math.DivRem(index, 4);
      var (red, redPart) = FindStep(texel % side);
      var (green, greenPart) = FindStep(texel / side % side);
      var (blue, bluePart) = FindStep(texel / (side * side));
      var total = 0L;
      for (var corner = 0; corner < 8; corner++) {
        var (right, up, back) = (corner & 1, corner >> 1 & 1, corner >> 2);
        var step = red + right + (green + up + (blue + back) * size) * size;
        total += (long)texels[step * 4 + channel] * Weigh(redPart, right) * Weigh(greenPart, up) *
                 Weigh(bluePart, back);
      }

      var whole = parts * parts * parts;
      enlarged[index] = (ushort)((total + whole / 2) / whole);
    }

    return new ColorTableTexels(side, enlarged);

    // The last texel is the end of the last pair of steps.
    (int Step, int Part) FindStep(int place) {
      var step = Math.Min(place / parts, size - 2);
      return (step, place - step * parts);
    }

    int Weigh(int part, int corner) {
      return corner == 0 ? parts - part : part;
    }
  }
}
