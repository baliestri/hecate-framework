// Copyright (c) Bruno Sales <me@baliestri.dev>. All rights reserved.
// See the LICENSE file in the repository root for full license text.

namespace Sylphie.UI;

/// <summary>Look of an element. Sizes are in pixels of a screen that is 1080 pixels tall.</summary>
public sealed record Style {
  internal static Style Empty { get; } = new();

  /// <summary>What is behind the content, or null for nothing.</summary>
  public Fill? Background { get; init; }

  /// <summary>Space between the edges and the content.</summary>
  public Padding Padding { get; init; }

  /// <summary>Font of the text, or null for the one of the element outside.</summary>
  public FontFace? Font { get; init; }

  /// <summary>Color of the text, written as 0xRRGGBB, or null for the one of the element outside.</summary>
  public uint? TextColor { get; init; }
}
