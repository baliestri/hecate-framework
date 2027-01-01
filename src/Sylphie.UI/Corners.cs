// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Runtime.InteropServices;

namespace Sylphie.UI;

/// <summary>Radius of each corner of a rectangle.</summary>
/// <param name="TopLeft">Radius of the corner at the top left.</param>
/// <param name="TopRight">Radius of the corner at the top right.</param>
/// <param name="BottomRight">Radius of the corner at the bottom right.</param>
/// <param name="BottomLeft">Radius of the corner at the bottom left.</param>
[StructLayout(LayoutKind.Auto)]
public readonly record struct Corners(float TopLeft, float TopRight, float BottomRight, float BottomLeft) {
  /// <summary>Uses the same radius at every corner.</summary>
  public static implicit operator Corners(float all)
    => new(all, all, all, all);

  /// <summary>Changes the size of every radius.</summary>
  internal Corners Scale(float scale)
    => new(TopLeft * scale, TopRight * scale, BottomRight * scale, BottomLeft * scale);

  /// <summary>Reduces the radii that are larger than a limit.</summary>
  internal Corners Limit(float limit)
    => new(MathF.Min(TopLeft, limit), MathF.Min(TopRight, limit), MathF.Min(BottomRight, limit),
      MathF.Min(BottomLeft, limit));

  internal static Corners Mix(Corners from, Corners to, float amount)
    => new(float.Lerp(from.TopLeft, to.TopLeft, amount), float.Lerp(from.TopRight, to.TopRight, amount),
      float.Lerp(from.BottomRight, to.BottomRight, amount), float.Lerp(from.BottomLeft, to.BottomLeft, amount));
}
