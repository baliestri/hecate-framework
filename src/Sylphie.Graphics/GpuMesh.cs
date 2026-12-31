// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Runtime.InteropServices;
using SDL;

namespace Sylphie.Graphics;

[StructLayout(LayoutKind.Auto)]
internal readonly unsafe struct GpuMesh {
  internal SDL_GPUBuffer* Vertices { get; init; }
  internal SDL_GPUBuffer* Indices { get; init; }
  internal uint IndexCount { get; init; }
  internal Bounds Bounds { get; init; }
  internal MeshSurface Surface { get; init; }
}
