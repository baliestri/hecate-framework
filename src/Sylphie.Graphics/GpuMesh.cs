// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Runtime.InteropServices;
using SDL;

namespace Sylphie.Graphics;

[StructLayout(LayoutKind.Auto)]
internal readonly unsafe struct GpuMesh(
  SDL_GPUBuffer* vertices,
  SDL_GPUBuffer* indices,
  uint indexCount,
  in Bounds bounds) {
  internal SDL_GPUBuffer* Vertices { get; } = vertices;
  internal SDL_GPUBuffer* Indices { get; } = indices;
  internal uint IndexCount { get; } = indexCount;
  internal Bounds Bounds { get; } = bounds;
}
