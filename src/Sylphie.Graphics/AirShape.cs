// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using System.Runtime.InteropServices;

namespace Sylphie.Graphics;

/// <summary>
///   What the size of an <see cref="AirGrid" /> comes from: the projection, and the image that it was made for. A frame
///   without air can have any projection, such as the one of a loading screen, so the grid that waits for the next one
///   with it only follows the shape of the image.
/// </summary>
/// <param name="Aspect">Width of what the projection shows, for each unit of the height.</param>
/// <param name="Width">Width of the image, in pixels.</param>
/// <param name="Height">Height of the image, in pixels.</param>
[StructLayout(LayoutKind.Auto)]
internal readonly record struct AirShape(float Aspect, uint Width, uint Height) {
  internal static AirShape Create(in Matrix4x4 projection, uint width, uint height)
    => new(AirGrid.GetAspect(projection), width, height);

  /// <summary>Returns the size of the grid for an image, with a projection that changes as much as its shape.</summary>
  internal (uint Columns, uint Rows) GetSize(uint width, uint height)
    => AirGrid.GetSize((ulong)Width * height == (ulong)width * Height
      ? Aspect
      : Aspect * (width * (float)Height / (height * (float)Width)));
}
