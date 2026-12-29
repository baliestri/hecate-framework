// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using System.Runtime.InteropServices;

namespace Sylphie.Graphics;

/// <summary>
///   Air between two heights of the world, which shows the light that crosses it and covers what is behind. A density of
///   zero turns it off.
/// </summary>
/// <param name="Color">Linear color, which is how much of each light it gives back. It can go above one.</param>
/// <param name="Density">
///   How fast it covers, for each meter, at the bottom. It gets less with the height, until nothing at the top.
/// </param>
/// <param name="Bottom">Height of the world where it starts, in meters. There is no air below it.</param>
/// <param name="Top">Height of the world where it ends, in meters.</param>
[StructLayout(LayoutKind.Sequential)]
public readonly record struct Air(Vector3 Color, float Density, float Bottom, float Top) {
  /// <summary>Shows nothing and takes no time. Same as the default value of the type, and the one of a new frame.</summary>
  public static Air Disabled => default;

  internal bool IsEnabled => Density > 0 && Top > Bottom;
}
