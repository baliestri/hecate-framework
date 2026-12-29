// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Sylphie.Graphics;

/// <summary>How the pixels of an image become the ones of the screen.</summary>
public enum ImageFilter {
  /// <summary>Mixes the closest pixels, which suits smooth images.</summary>
  Linear,

  /// <summary>Takes the closest pixel, which keeps the squares of pixel art.</summary>
  Nearest
}
