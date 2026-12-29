// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Sylphie.UI;

/// <summary>Look of a <see cref="Compose.Progress" />. Sizes are in pixels of a screen that is 1080 pixels tall.</summary>
public sealed record ProgressStyle {
  /// <summary>Whole bar.</summary>
  public required Style Track { get; init; }

  /// <summary>Part that is full. It is as large as the track, and only the part of the value appears.</summary>
  public required Style Fill { get; init; }

  /// <summary>Height of a bar that grows to a side, or width of one that grows up or down.</summary>
  public float Thickness { get; init; } = 12;
}
