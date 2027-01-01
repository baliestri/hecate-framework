// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Runtime.CompilerServices;
using SDL;

namespace Sylphie.Graphics;

/// <summary>Holds the liquids of the current frame, in the order in which they were added.</summary>
internal sealed unsafe class LiquidBuffer(GpuDevice device, Func<MeshId, Bounds> getBounds) : IDisposable {
  private readonly StreamBuffer _buffer = new(device, Unsafe.SizeOf<MeshInstance>(),
    SDL_GPUBufferUsageFlags.SDL_GPU_BUFFERUSAGE_VERTEX);

  internal SDL_GPUBuffer* Handle => _buffer.Handle;

  /// <summary>What the renderer needs to know about the liquids of the last frame.</summary>
  internal LiquidList List { get; } = new(getBounds);

  public void Dispose()
    => _buffer.Dispose();

  internal void Upload(SDL_GPUCommandBuffer* command, RenderFrame frame) {
    List.Build(frame);
    if (List.Count == 0) { return; }

    var count = (uint)List.Count;
    List.CopyTo(frame, new Span<MeshInstance>(_buffer.Map(count), List.Count));
    _buffer.Upload(command, count);
  }

  /// <summary>Fills the start of the buffer with zeros, which are points and instances without a size.</summary>
  internal void UploadNothing(SDL_GPUCommandBuffer* command) {
    const uint COUNT = 2; // More bytes than the three points of a triangle.
    new Span<MeshInstance>(_buffer.Map(COUNT), (int)COUNT).Clear();
    _buffer.Upload(command, COUNT);
  }
}
