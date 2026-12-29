// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Runtime.InteropServices;

namespace Sylphie.UI;

/// <summary>Space between the edges of an element and its content.</summary>
/// <param name="Left">Space at the left.</param>
/// <param name="Top">Space at the top.</param>
/// <param name="Right">Space at the right.</param>
/// <param name="Bottom">Space at the bottom.</param>
[StructLayout(LayoutKind.Auto)]
public readonly record struct Padding(float Left, float Top, float Right, float Bottom) {
  /// <summary>Uses one space for the left and the right, and another one for the top and the bottom.</summary>
  public Padding(float horizontal, float vertical) : this(horizontal, vertical, horizontal, vertical) { }

  internal float Horizontal => Left + Right;

  internal float Vertical => Top + Bottom;

  /// <summary>Uses the same space at every side.</summary>
  public static implicit operator Padding(float all)
    => new(all, all, all, all);
}
