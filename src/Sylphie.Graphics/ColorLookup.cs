// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Runtime.InteropServices;

namespace Sylphie.Graphics;

/// <summary>
///   Changes the colors of the finished scene with tables, after <see cref="ColorGrading" /> and tone mapping. With two
///   of them, it goes from one to the other.
/// </summary>
/// <param name="Table">Table with the final color for each color.</param>
/// <param name="Amount">How much of the result is used, from 0, where nothing changes, to 1.</param>
[StructLayout(LayoutKind.Auto)]
public readonly record struct ColorLookup(ColorTableId Table, float Amount = 1) {
  /// <summary>Changes nothing and takes no time. Same as the default value of the type, and the one of a new frame.</summary>
  public static ColorLookup Disabled => default;

  /// <summary>Table to mix with the first one, or null. It can have another size.</summary>
  public ColorTableId? Next { get; init; }

  /// <summary>
  ///   How much of <see cref="Next" /> takes the place of <see cref="Table" />, from 0, where only the first one is used,
  ///   to 1, where only the next one is. It is 0 without a next one.
  /// </summary>
  public float Blend { get; init; }

  internal bool IsEnabled => Amount > 0;

  /// <summary>Returns how much of the second of the tables that are seen is used.</summary>
  internal float GetSeenBlend()
    => IsEnabled && GetSeen().Second is not null ? Blend : 0;

  /// <summary>Returns the tables that are seen. The second one is null when a single table is enough.</summary>
  internal (ColorTableId First, ColorTableId? Second) GetSeen()
    => Blend < 1
      ? (Table, Blend > 0 && Next != Table ? Next : null)
      : (Next ?? Table, null);
}
