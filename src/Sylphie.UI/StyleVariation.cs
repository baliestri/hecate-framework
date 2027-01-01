// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Diagnostics.CodeAnalysis;

namespace Sylphie.UI;

/// <summary>What changes in a <see cref="Style" /> while an element is in some state. Null keeps the value.</summary>
public sealed record StyleVariation {
  /// <summary>What is behind the content.</summary>
  public Fill? Background { get; init; }

  /// <summary>Line around the element.</summary>
  public Outline? Outline { get; init; }

  /// <summary>Shadow or glow around the element.</summary>
  public Shadow? Shadow { get; init; }

  /// <summary>Space between the edges and the content.</summary>
  public Padding? Padding { get; init; }

  /// <summary>Font of the text.</summary>
  [SuppressMessage("ReSharper", "UnusedAutoPropertyAccessor.Global", Justification = "A game sets it in its styles.")]
  public FontFace? Font { get; init; }

  /// <summary>Color of the text, written as 0xRRGGBB.</summary>
  public uint? TextColor { get; init; }

  /// <summary>Line around the characters. A thickness of 0 removes it.</summary>
  public Outline? TextOutline { get; init; }

  /// <summary>Shadow or glow of the characters. An opacity of 0 removes it.</summary>
  public Shadow? TextShadow { get; init; }

  /// <summary>How much color is left in the element and in everything inside, from 0, gray, to 1.</summary>
  public float? Saturation {
    get;
    init => field = value is { } saturation ? Style.VerifySaturation(saturation) : null;
  }

  /// <summary>Size in relation to the normal one, which only changes what is drawn.</summary>
  public float? Scale { get; init; }
}
