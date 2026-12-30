// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Globalization;
using System.Text;

namespace Sylphie.Assets;

/// <summary>Reads color tables from <c>.cube</c> files, which many editors of images and of videos write.</summary>
public static class ColorTableLoader {
  private const int LONGEST_WORD = 32;

  /// <summary>Loads a table of three dimensions, for colors from 0 to 1.</summary>
  /// <remarks>The file does not say for which kind of color it was made. The renderer needs one for sRGB.</remarks>
  /// <exception cref="AssetException">
  ///   The file cannot be read, is not a table, has a size that is not from <see cref="ColorTableData.LEAST_SIZE" /> to
  ///   <see cref="ColorTableData.GREATEST_SIZE" />, or is for other colors.
  /// </exception>
  public static ColorTableData Load(string path)
    => Read(AssetFile.Read(path, "color table"), path);

  /// <summary>Reads a table that is already in memory, with the same limits as <see cref="Load" />.</summary>
  /// <param name="content">Whole content of the file, which does not change.</param>
  /// <param name="name">Name of the file, for the message of an error.</param>
  /// <exception cref="AssetException">The content is not a table, or is not one that can be used.</exception>
  public static ColorTableData Read(byte[] content, string name) {
    ArgumentNullException.ThrowIfNull(content);
    ArgumentException.ThrowIfNullOrWhiteSpace(name);
    try { return Decode(Encoding.UTF8.GetString(content)); }
    catch (InvalidDataException error) {
      throw new AssetException($"Cannot load color table '{name}': {error.Message}", error);
    }
  }

  private static ColorTableData Decode(string file) {
    float[]? values = null;
    var (size, count, number) = (0, 0, 0);
    foreach (var line in file.AsSpan().TrimStart('\uFEFF').EnumerateLines()) {
      number++;
      var text = line.Trim();
      if (text.IsEmpty ||
          text[0] == '#') { continue; }

      if (!char.IsLetter(text[0])) {
        if (values is null) { throw Invalid(number, "a color comes before LUT_3D_SIZE."); }

        if (count == values.Length) {
          throw Invalid(number, $"it has more than the {values.Length / 3} colors that it needs.");
        }

        if (!TryReadNumbers(text, values.AsSpan(count, 3))) {
          throw Invalid(number, "a color is three numbers, with a point for the decimals.");
        }

        count += 3;
        continue;
      }

      var end = text.IndexOfAny(' ', '\t');
      var word = end < 0 ? text : text[..end];
      var rest = text[word.Length..];
      if (count > 0) { throw Invalid(number, $"{Shorten(word)} comes after the first color."); }

      switch (word) {
        case "TITLE":
          break;
        case "LUT_3D_SIZE" when values is not null:
          throw Invalid(number, "there is a second LUT_3D_SIZE.");
        case "LUT_3D_SIZE":
          size = ReadSize(rest, number);
          values = new float[size * size * size * 3];
          break;
        case "LUT_1D_SIZE":
          throw Invalid(number, "a table of one dimension is not supported.");
        case "DOMAIN_MIN":
          VerifyDomain(rest, [0, 0, 0], number);
          break;
        case "DOMAIN_MAX":
          VerifyDomain(rest, [1, 1, 1], number);
          break;
        case "LUT_3D_INPUT_RANGE":
          VerifyDomain(rest, [0, 1], number);
          break;
        default:
          throw Invalid(number, $"{Shorten(word)} is not known.");
      }
    }

    if (values is null) { throw new InvalidDataException("It has no LUT_3D_SIZE."); }

    return count == values.Length
      ? new ColorTableData(size, values)
      : throw new InvalidDataException(
        $"It has {count / 3} {(count == 3 ? "color" : "colors")}, and a table of {size} needs {values.Length / 3}.");
  }

  private static int ReadSize(ReadOnlySpan<char> text, int line)
    => int.TryParse(text, NumberStyles.AllowLeadingWhite, CultureInfo.InvariantCulture, out var size) &&
       size is >= ColorTableData.LEAST_SIZE and <= ColorTableData.GREATEST_SIZE
      ? size
      : throw Invalid(line,
        $"the size is a whole number from {ColorTableData.LEAST_SIZE} to {ColorTableData.GREATEST_SIZE}.");

  private static void VerifyDomain(ReadOnlySpan<char> text, ReadOnlySpan<float> expected, int line) {
    Span<float> found = stackalloc float[3];
    found = found[..expected.Length];
    if (!TryReadNumbers(text, found) ||
        !found.SequenceEqual(expected)) {
      throw Invalid(line, "only tables for colors from 0 to 1 are supported.");
    }
  }

  /// <summary>Reads as many numbers as there is place for. Returns false when there are more, fewer, or other things.</summary>
  private static bool TryReadNumbers(ReadOnlySpan<char> text, Span<float> numbers) {
    var count = 0;
    foreach (var range in text.SplitAny(' ', '\t')) {
      var part = text[range];
      if (part.IsEmpty) { continue; }

      if (count == numbers.Length ||
          !float.TryParse(part, NumberStyles.Float, CultureInfo.InvariantCulture, out var number) ||
          !float.IsFinite(number)) { return false; }

      numbers[count++] = number;
    }

    return count == numbers.Length;
  }

  /// <summary>Another kind of file can have a word of any length.</summary>
  private static string Shorten(ReadOnlySpan<char> word)
    => word.Length > LONGEST_WORD ? $"{word[..LONGEST_WORD]}..." : word.ToString();

  private static InvalidDataException Invalid(int line, string problem)
    => new(string.Create(CultureInfo.InvariantCulture, $"Line {line}: {problem}"));
}
