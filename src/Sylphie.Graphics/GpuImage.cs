// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Runtime.InteropServices;
using SDL;
using Sylphie.Assets;

namespace Sylphie.Graphics;

/// <summary>An image of the scene on the GPU.</summary>
[StructLayout(LayoutKind.Auto)]
internal readonly unsafe struct GpuImage(SDL_GPUTexture* texture, ImageFilter filter) {
  internal SDL_GPUTexture* Texture { get; } = texture;
  internal ImageFilter Filter { get; } = filter;
}
