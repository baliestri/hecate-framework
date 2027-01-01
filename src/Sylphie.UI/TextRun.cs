// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Sylphie.UI;

/// <summary>Part of a <see cref="Compose.RichText" />: some text, or an image as tall as a capital letter.</summary>
/// <remarks>A text and an image become one without writing the name of this type.</remarks>
public sealed record TextRun {
  /// <summary>Shows some text.</summary>
  public TextRun(string text) {
    ArgumentNullException.ThrowIfNull(text);
    Text = text;
  }

  /// <summary>Shows an image in the line, as if it was a letter.</summary>
  public TextRun(ImageFile image) {
    ArgumentNullException.ThrowIfNull(image);
    Image = image;
  }

  /// <summary>
  ///   Color written as 0xRRGGBB, or null for the one of the text around. It multiplies the colors of an image, which
  ///   without it keeps them.
  /// </summary>
  public uint? Color { get; init; }

  internal string? Text { get; }

  internal ImageFile? Image { get; }

  /// <summary>Uses a text in the color of the ones around.</summary>
  public static implicit operator TextRun(string text)
    => new(text);

  /// <summary>Uses an image with its own colors.</summary>
  public static implicit operator TextRun(ImageFile image)
    => new(image);
}
