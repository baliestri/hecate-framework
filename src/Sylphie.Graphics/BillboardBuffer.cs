// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Runtime.CompilerServices;
using SDL;

namespace Sylphie.Graphics;

/// <summary>Holds the billboards of the current frame, in the order in which they are drawn.</summary>
internal sealed unsafe class BillboardBuffer(GpuDevice device) : IDisposable {
  private readonly StreamBuffer _buffer = new(device, Unsafe.SizeOf<BillboardData>(),
    SDL_GPUBufferUsageFlags.SDL_GPU_BUFFERUSAGE_VERTEX);

  internal SDL_GPUBuffer* Handle => _buffer.Handle;

  public void Dispose()
    => _buffer.Dispose();

  /// <param name="command">Command that sends them.</param>
  /// <param name="frame">Frame that has them.</param>
  /// <param name="list">What <see cref="DrawList.Build" /> found in the same frame.</param>
  internal void Upload(SDL_GPUCommandBuffer* command, RenderFrame frame, DrawList list) {
    if (list.BillboardCount == 0) { return; }

    var count = (uint)list.BillboardCount;
    list.CopyBillboards(frame, new Span<BillboardData>(_buffer.Map(count), list.BillboardCount));
    _buffer.Upload(command, count);
  }
}
