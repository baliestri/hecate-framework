// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using SDL;

namespace Sylphie.Graphics;

/// <summary>An image of the scene on the GPU.</summary>
internal readonly unsafe struct GpuImage(SDL_GPUTexture* texture) {
  internal SDL_GPUTexture* Texture { get; } = texture;
}
