// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Sylphie.Assets;

/// <summary>Image in memory.</summary>
/// <param name="Width">Width in pixels.</param>
/// <param name="Height">Height in pixels.</param>
/// <param name="Pixels">
///   Red, green, blue, and alpha of each pixel, from the top left. The colors are already multiplied by the alpha, so
///   that a stretched image has no dark outline.
/// </param>
public sealed record ImageData(int Width, int Height, byte[] Pixels);
