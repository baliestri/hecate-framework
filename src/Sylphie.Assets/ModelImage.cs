// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Sylphie.Assets;

/// <summary>Image that the meshes of a model show.</summary>
/// <param name="Width">Width in pixels.</param>
/// <param name="Height">Height in pixels.</param>
/// <param name="Pixels">
///   Red, green, blue, and alpha of each pixel, from the top left. The colors are the ones of the file: unlike the ones
///   of an <see cref="ImageData" />, they are not multiplied by the alpha, which is 255 where the material ignores it.
/// </param>
/// <param name="Filter">How it is stretched.</param>
public sealed record ModelImage(int Width, int Height, byte[] Pixels, ImageFilter Filter);
