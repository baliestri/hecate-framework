// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using System.Runtime.InteropServices;

namespace Sylphie.Graphics;

/// <summary>Look of the surface of a liquid, such as water, mud, or lava.</summary>
/// <param name="Color">
///   Linear color that multiplies the ones of the mesh. Its W is 1, because <see cref="Clarity" /> is what lets things be
///   seen through it.
/// </param>
[StructLayout(LayoutKind.Auto)]
public readonly record struct Liquid(Vector4 Color) {
  /// <summary>
  ///   Meters of liquid after which 37% of what is behind is still seen, or zero, which is the default, for a liquid that
  ///   hides everything.
  /// </summary>
  public float Clarity { get; init; }
}
