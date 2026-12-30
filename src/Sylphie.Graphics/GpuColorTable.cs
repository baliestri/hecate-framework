// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Runtime.InteropServices;
using SDL;

namespace Sylphie.Graphics;

/// <summary>A color table on the GPU.</summary>
[StructLayout(LayoutKind.Auto)]
internal readonly unsafe struct GpuColorTable(SDL_GPUTexture* texture) {
  internal SDL_GPUTexture* Texture { get; } = texture;
}
