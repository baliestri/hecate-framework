// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Runtime.InteropServices;

namespace Sylphie.Graphics;

/// <summary>Sizes of the textures that blur an image.</summary>
/// <param name="Width">Width of the ones with half of the size.</param>
/// <param name="Height">Height of the ones with half of the size.</param>
/// <param name="Columns">Parts of the image from left to right, each one about as wide as the greatest radius.</param>
/// <param name="Rows">Parts of the image from top to bottom.</param>
[StructLayout(LayoutKind.Auto)]
internal readonly record struct FocusSizes(uint Width, uint Height, uint Columns, uint Rows) {
  private const uint SMALLEST_PART = 8;

  internal static FocusSizes Create(uint width, uint height) {
    // Not larger than the greatest radius, except in a very small image.
    var part = Math.Max(SMALLEST_PART, (uint)(height * DepthOfField.GREATEST_RADIUS));
    return new FocusSizes(RenderTargets.Halve(width), RenderTargets.Halve(height), (width + part - 1) / part,
      (height + part - 1) / part);
  }
}
